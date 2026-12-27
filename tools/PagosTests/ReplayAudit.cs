using BossMod;
using System.Reflection;

// Each replay keeps its own WorldState. The manager is the only source of
// activation counts. Mechanic checks also run outside the recorder's FATE.
sealed class ReplayAudit : IDisposable
{
    private readonly Dictionary<uint, Fight> _fights = [];
    private readonly Dictionary<ulong, (DateTime Time, uint Icon)> _icons = [];
    private BossModuleManager? _manager;
    private WorldState? _world;
    private int _errors;

    public static int Run(string input)
    {
        Service.Config.Initialize();
        var read = typeof(ReplayParserLog).GetMethod("StreamRecording", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<string, Func<WorldState, WorldState.Operation, bool>, CancellationToken>>();
        string[] files = Directory.Exists(input)
            ? Directory.GetFiles(input, "*EurekaPagos*.log", SearchOption.AllDirectories).Order().ToArray()
            : [input];
        int cases = 0, errors = 0;
        Console.WriteLine("input fate entered active casts effects autos visuals untelegraphed icons statuses tethers hits checks noProbe noTarget noSignal review");
        for (var i = 0; i < files.Length; ++i)
        {
            try
            {
                var file = new FileInfo(files[i]);
                var size = file.Length;
                var modified = file.LastWriteTimeUtc;
                if (size == 0)
                    throw new InvalidDataException();
                using var audit = new ReplayAudit();
                read(file.FullName, audit.Visit, CancellationToken.None);
                audit.Tick();
                file.Refresh();
                if (file.Length != size || file.LastWriteTimeUtc != modified)
                    throw new IOException();
                foreach (var (id, fight) in audit._fights.OrderBy(x => x.Key))
                {
                    if (fight.Casts + fight.Effects + fight.Active == 0)
                        continue;
                    ++cases;
                    Console.WriteLine($"{i + 1} {id} {fight.Entered} {fight.Active} {fight.Casts} {fight.Effects} {fight.Autos} {fight.Visuals} {fight.Untelegraphed} "
                        + $"{fight.Icons} {fight.Statuses} {fight.Tethers} {fight.Hits} {fight.Checks} {fight.NoProbe} {fight.NoTarget} {fight.NoSignal} {string.Join(',', fight.Review.Order())}");
                    errors += fight.Review.Count;
                }
                errors += audit._errors;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Input #{i + 1} failed ({ex.GetBaseException().GetType().Name})");
                ++errors;
            }
        }
        Console.WriteLine($"Files {files.Length}, encounters {cases}, review items {errors}");
        return errors == 0 && cases != 0 ? 0 : 1;
    }

    private Fight Get(uint fate)
    {
        if (!_fights.TryGetValue(fate, out var result))
            _fights[fate] = result = new(fate);
        return result;
    }

    private static bool IsNM(uint fate) => fate is >= 1351 and <= 1366 or 1369;

    private void Tick()
    {
        if (_world?.Party.Player() is not { } pc || _manager == null)
            return;
        _manager.Update();
        var current = _world.Client.ActiveFate.ID;
        if (IsNM(current))
            ++Get(current).Entered;
        if (_manager.ActiveModule is { StateMachine.ActiveState: not null, Info.GroupID: 581 } module)
        {
            var id = module.Info!.NameID;
            ++Get(id).Active;
            if (id != current)
                Get(id).Review.Add("wrong-fate");
        }
        foreach (var fight in _fights.Values)
            fight.Update(pc);
    }

    private bool Visit(WorldState ws, WorldState.Operation op)
    {
        if (op is WorldState.OpZoneChange zone && zone.Zone != 763)
            return false;
        if (_manager == null)
        {
            _world = ws;
            _manager = new(ws, followConfig: false, quiet: true);
            _manager.ModuleCrashed.Subscribe((_, _) => ++_errors);
        }
        if (op is WorldState.OpFrameStart)
            Tick();
        var actor = op is ActorState.Operation change ? ws.Actors.Find(change.InstanceID) : null;
        var fight = actor != null && IsNM(actor.FateID) ? Get(actor.FateID) : null;
        if (op is ActorState.OpIcon icon && actor?.Type == ActorType.Player)
            _icons[icon.InstanceID] = (ws.CurrentTime, icon.IconID);
        if (op is ActorState.OpStatus { Value.ID: > 0 } status && ws.Actors.Find(status.Value.SourceID) is { } source && IsNM(source.FateID))
            Get(source.FateID).Status(status.Value.ID);
        if (fight != null && op is ActorState.OpCastEvent { Value: var effect }
            && _icons.TryGetValue(effect.MainTargetID, out var marker) && (ws.CurrentTime - marker.Time).TotalSeconds <= 8
            && (effect.Action.ID, marker.Icon) is (11563, 140) or (12499, 22) or (11703, 93) or (11668, 62) or (11914, 1))
        {
            ++fight.Icons;
            _icons.Remove(effect.MainTargetID);
        }
        if (fight != null)
            fight.Before(actor!, op, ws);

        // Replay only recorded operations. In particular, an NPC's FateID
        // never replaces the client's recorded ActiveFate.
        if (op is WorldState.OpFrameStart or WorldState.OpZoneChange or WorldState.OpDirectorUpdate
            or ActorState.Operation or PartyState.OpModify or ClientState.OpActiveFateChange)
            ws.Execute(op);
        if (op is ActorState.OpCreate spawn && IsNM(spawn.FateID) && ws.Actors.Find(spawn.InstanceID) is { } added)
            Get(spawn.FateID).Register(added, ws);
        if (fight != null && op is ActorState.OpCastInfo)
            fight.AfterCast(actor!, ws.Party.Player());
        return true;
    }

    public void Dispose()
    {
        foreach (var fight in _fights.Values)
            fight.Dispose();
        _manager?.Dispose();
    }
}
