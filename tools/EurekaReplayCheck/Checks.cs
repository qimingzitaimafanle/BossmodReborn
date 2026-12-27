using BossMod;
using System.Reflection;

sealed class Checks : IDisposable
{
    private sealed class Stats
    {
        public int Loaded, Active, Frames, Zones, Damage, Components, Errors, MaxZones, InFateFrames;
        public float ClosestEngaged = float.PositiveInfinity;
        public readonly HashSet<uint> Casts = [];
    }

    private sealed class Instance(BossModule module, Stats stats)
    {
        public readonly BossModule Module = module;
        public readonly Stats Stats = stats;
        public bool Active;
    }

    private readonly Dictionary<ulong, Instance> _modules = [];
    private readonly Dictionary<ulong, (Actor Actor, Stats Stats)> _observed = [];
    private readonly Dictionary<BossModule, Instance> _loaded = [];
    private BossModuleManager? _manager;
    private static bool UseManager;
    private readonly AIHints _hints = new();
    private static readonly Dictionary<uint, Stats> Totals = [];
    private static readonly HashSet<uint> EligibleOids = [];
    private static readonly HashSet<uint> Require = [];
    private static readonly HashSet<uint> RequireZones = [];
    private static readonly Dictionary<string, uint> Islands = new(StringComparer.OrdinalIgnoreCase)
    { ["Anemos"] = 283, ["Pagos"] = 581, ["Pyros"] = 598, ["Hydatos"] = 639 };
    private WorldState? _ws;

    public static int Run(string[] args, string defaultPath)
    {
        if (args.Length == 0 || args.Contains("--help"))
        {
            Console.WriteLine("ReplayCheck Anemos|Pagos|Pyros|Hydatos|all [--mode registry|manager] [--input replay_dir] [--latest N] [--require 1396,1400] [--require-zones 1396,1400]");
            return 0;
        }
        var island = args[0];
        if (island != "all" && !Islands.ContainsKey(island)) throw new ArgumentException("Unknown island");
        var path = defaultPath;
        var latest = int.MaxValue;
        for (int i = 1; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length) throw new ArgumentException("Expected option value");
            switch (args[i])
            {
                case "--latest": latest = int.Parse(args[i + 1]); break;
                case "--input": path = args[i + 1]; break;
                case "--mode":
                    UseManager = args[i + 1] switch { "registry" => false, "manager" => true, _ => throw new ArgumentException("Unknown mode") };
                    break;
                case "--require": foreach (var id in args[i + 1].Split(',')) Require.Add(uint.Parse(id)); break;
                case "--require-zones": foreach (var id in args[i + 1].Split(',')) RequireZones.Add(uint.Parse(id)); break;
                default: throw new ArgumentException("Unknown option");
            }
        }
        Service.Config.Initialize();
        Require.UnionWith(RequireZones);
        var config = Service.Config.Get<BossModuleConfig>();
        var modules = BossModuleRegistry.RegisteredModules.Values
            .Where(v => v.GroupType == BossModuleInfo.GroupType.EurekaNM && (island == "all" || v.GroupID == Islands[island]))
            .Where(v => v.Maturity >= config.MinMaturity && config.IsModuleEnabled(v.PrimaryActorOID)).ToArray();
        foreach (var m in modules)
        {
            Totals.TryAdd(m.NameID, new());
            EligibleOids.Add(m.PrimaryActorOID);
        }
        var read = typeof(ReplayParserLog).GetMethod("StreamRecording", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<string, Func<WorldState, WorldState.Operation, bool>, CancellationToken>>();
        int files = 0, errors = 0;
        var recordings = Directory.EnumerateFiles(path, "*.log").Where(f => Islands.Keys.Any(i =>
            (island == "all" || island.Equals(i, StringComparison.OrdinalIgnoreCase)) &&
            Path.GetFileName(f).Contains("Eureka" + i, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(File.GetLastWriteTimeUtc).Take(latest);
        foreach (var recording in recordings)
        {
            var fi = new FileInfo(recording);
            if (fi.Length == 0 || fi.Length > 256L * 1024 * 1024 || fi.LastWriteTimeUtc > DateTime.UtcNow.AddSeconds(-15)) continue;
            ++files;
            try
            {
                using var check = new Checks();
                read(recording, check.Visit, CancellationToken.None);
                check.Tick();
                if (new FileInfo(recording).Length != fi.Length) throw new IOException("Recording changed");
            }
            catch (Exception e)
            {
                var error = e.GetBaseException();
                var frames = new System.Diagnostics.StackTrace(error, false).GetFrames().Take(6)
                    .Select(f => f.GetMethod()).Select(m => $"{m?.DeclaringType?.Name}.{m?.Name}");
                if (++errors <= 6) Console.Error.WriteLine($"Input #{files}: {error.GetType().Name} in {string.Join(" / ", frames)}");
            }
        }
        Console.WriteLine(UseManager ? "BossModuleManager (default settings, selected module only)" : "Registry (direct OID lookup)");
        Console.WriteLine("FATE loaded active ticks casts components forbiddenTicks maxSimultaneous damageTicks moduleErrors closestEngaged inFateTicks");
        foreach (var (id, s) in Totals.OrderBy(k => k.Key))
        {
            var distance = float.IsFinite(s.ClosestEngaged) ? s.ClosestEngaged.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "-";
            Console.WriteLine($"{id} {s.Loaded} {s.Active} {s.Frames} {s.Casts.Count} {s.Components} {s.Zones} {s.MaxZones} {s.Damage} {s.Errors} {distance} {s.InFateFrames}");
        }
        var missing = Require.Where(f => !Totals.TryGetValue(f, out var s) || s.Active == 0 || s.Frames == 0 || s.Components == 0 ||
            (RequireZones.Contains(f) && s.Zones == 0)).Order().ToArray();
        var active = Totals.Count(p => p.Value.Active > 0);
        Console.WriteLine($"Files {files}, eligible FATEs {Totals.Count}, active {active}, exceptions {errors}, missing [{string.Join(',', missing)}]");
        return files > 0 && active > 0 && missing.Length == 0 && errors == 0 && Totals.Values.Sum(s => s.Errors) == 0 ? 0 : 2;
    }

    private bool Visit(WorldState ws, WorldState.Operation op)
    {
        _ws = ws;
        if (UseManager && _manager == null)
        {
            _manager = new BossModuleManager(ws, followConfig: false, quiet: true);
            _manager.ModuleLoaded.Subscribe(m =>
            {
                if (m.Info is { } mi && EligibleOids.Contains(mi.PrimaryActorOID) &&
                    mi.GroupID == ws.CurrentCFCID && Totals.TryGetValue(mi.NameID, out var stats) &&
                    _loaded.TryAdd(m, new(m, stats)))
                {
                    ++stats.Loaded;
                    m.Error.Subscribe((mod, comp, msg) => { ++stats.Errors; });
                }
            });
            _manager.ModuleCrashed.Subscribe((m, _) =>
            {
                if (_loaded.TryGetValue(m, out var instance)) ++instance.Stats.Errors;
            });
        }
        // StreamRecording supplies raw operations. Once the next frame begins,
        // all actor changes and callbacks for the previous frame have run.
        if (op is WorldState.OpFrameStart) Tick();
        // Some modules gate pull/reset on the player's actual FATE. Remote casts and an
        // actor's FateID are not evidence that the player entered the encounter.
        if (op is WorldState.OpFrameStart or WorldState.OpZoneChange or WorldState.OpDirectorUpdate
            or ActorState.Operation or PartyState.OpModify or ClientState.OpActiveFateChange)
            ws.Execute(op);
        if (op is ActorState.OpCreate c && EligibleOids.Contains(c.OID) && BossModuleRegistry.FindByOID(c.OID) is { } info &&
            info.GroupID == ws.CurrentCFCID &&
            Totals.TryGetValue(info.NameID, out var stats) && ws.Actors.Find(c.InstanceID) is { } primary)
        {
            if (c.FateID != 0 && c.FateID != info.NameID) throw new InvalidOperationException("FATE mismatch");
            _observed[c.InstanceID] = (primary, stats);
            var module = UseManager ? null : BossModuleRegistry.CreateModuleForActor(ws, primary);
            if (module != null)
            {
                _modules.Add(c.InstanceID, new(module, stats));
                stats.Loaded++;
                module.Error.Subscribe((mod, comp, msg) => { ++stats.Errors; });
            }
        }
        if (op is ActorState.OpCastInfo { Value: { } cast } ci && cast.IsSpell() && ws.Actors.Find(ci.InstanceID) is { } caster &&
            caster.FateID != 0 && Totals.TryGetValue(caster.FateID, out var affected))
            affected.Casts.Add(cast.Action.ID);
        if (op is ActorState.OpDestroy d)
        {
            _observed.Remove(d.InstanceID);
            if (_modules.Remove(d.InstanceID, out var ended)) ended.Module.Dispose();
        }
        return true;
    }

    private void Tick()
    {
        if (_ws?.Party.Player() is not { } pc) return;
        if (Totals.TryGetValue(_ws.Client.ActiveFate.ID, out var present)) ++present.InFateFrames;
        foreach (var (actor, stats) in _observed.Values)
        {
            if (!actor.IsTargetable || !actor.InCombat || actor.IsDeadOrDestroyed) continue;
            var delta = actor.PosRot - pc.PosRot;
            stats.ClosestEngaged = MathF.Min(stats.ClosestEngaged, MathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y + delta.Z * delta.Z));
        }
        if (_manager != null)
        {
            _manager.Update();
            if (_manager.ActiveModule is { } active && _loaded.TryGetValue(active, out var instance))
                Evaluate(instance, pc);
            return;
        }
        foreach (var i in _modules.Values)
        {
            i.Module.Update();
            Evaluate(i, pc);
        }
    }

    private void Evaluate(Instance i, Actor pc)
    {
        var m = i.Module;
        if (m.StateMachine.ActiveState == null) return;
        var s = i.Stats;
        if (!i.Active) { i.Active = true; ++s.Active; }
        s.Components = Math.Max(s.Components, m.Components.Count);
        ++s.Frames;
        _hints.Clear();
        m.CalculateAIHints(0, pc, default, _hints);
        if (_hints.ForbiddenZones.Count > 0)
        {
            ++s.Zones;
            s.MaxZones = Math.Max(s.MaxZones, _hints.ForbiddenZones.Count);
            foreach (var (shape, _, _) in _hints.ForbiddenZones)
                if (float.IsNaN(shape.Distance(pc.Position))) throw new ArithmeticException("Invalid zone distance");
        }
        if (_hints.PredictedDamage.Count > 0) ++s.Damage;
    }

    public void Dispose()
    {
        _manager?.Dispose();
        _loaded.Clear();
        foreach (var entry in _modules.Values) entry.Module.Dispose();
        _modules.Clear();
    }
}
