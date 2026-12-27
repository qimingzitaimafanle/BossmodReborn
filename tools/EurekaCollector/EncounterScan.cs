using System.Numerics;
using BossMod;

// This is the complete on-disk event schema. Never serialize an Actor, an Operation,
// a filename, a wall clock, or any source/target instance ID.
sealed record Fight(uint Fate, uint[] Bosses, List<Observation> Events, Indicator[] Indicators);
sealed record Indicator(int T, string Kind, uint Id);
sealed record SpawnInfo(string Type, bool Targetable, uint MaxHP);
sealed record HitExtent(int Count, float MinDistance, float MaxDistance, float MaxAngle, float MaxLateral);
sealed record Observation(int T, string Kind, uint Id, int Actor, uint Oid, uint NameId,
    float[] Pos, float Radius, float Facing, string? Target = null, float[]? Aim = null,
    float? Direction = null, int? Duration = null, int? Elapsed = null, int? Hits = null,
    string[]? Effects = null, uint? Extra = null, bool? Candidate = null, SpawnInfo? Spawn = null,
    HitExtent? DamageExtent = null, bool? Interruptible = null, float? ActiveRadius = null,
    int[]? TargetIndicators = null, int[]? HitIndicators = null);

sealed class EncounterScan
{
    // FATE -> primary BNpcName. The corresponding BNpcBase is read from the recording.
    private static readonly Dictionary<uint,uint> Primary = new()
    {
        [1328]=7166, [1329]=7143, [1331]=7150, [1332]=7169, [1333]=7170,
        [1334]=7171, [1335]=7167, [1336]=7168, [1337]=7172, [1338]=7147,
        [1339]=7149, [1340]=7177, [1341]=7152, [1342]=7148, [1343]=7173,
        [1344]=7157, [1345]=7158, [1346]=7165, [1347]=7160, [1348]=7151,
        [1351]=7526, [1352]=7512, [1353]=7520, [1354]=7516, [1355]=7497,
        [1356]=7522, [1357]=7503, [1358]=7514, [1359]=7524, [1360]=7508,
        [1361]=7499, [1362]=7523, [1363]=7495, [1364]=7529, [1365]=7505,
        [1366]=7518, [1369]=7535,
        [1388]=7759, [1389]=7753, [1390]=7740, [1391]=7736, [1392]=7742,
        [1393]=7746, [1394]=7754, [1395]=7726, [1396]=7727, [1397]=7760,
        [1398]=7748, [1399]=7756, [1400]=7750, [1401]=7729, [1402]=7763,
        [1403]=7739, [1404]=7731,
        [1412]=8063, [1413]=8069, [1414]=8070, [1415]=8073, [1416]=8072,
        [1417]=7967, [1418]=7966, [1419]=8068, [1420]=7965, [1421]=7955,
        [1422]=8066, [1423]=8061, [1424]=8060
    };

    public static bool IsKnown(ushort zone, uint fate) => Primary.ContainsKey(fate) && zone == (fate switch
    {
        <=1348 => 732, <=1369 => 763, <=1404 => 795, _ => 827
    });

    private sealed class Npc(ActorState.OpCreate op)
    {
        public readonly uint Oid = op.OID;
        public uint NameId = op.NameID;
        public readonly uint Fate = op.FateID;
        public readonly ActorType Type = op.Type;
        public bool Helper => Type == ActorType.Helper;
        public bool Targetable = op.IsTargetable;
        public uint MaxHP = op.HPMP.MaxHP;
        public uint LastCast;
        public readonly float Radius = op.HitboxRadius;
        public float ActiveRadius = op.HitboxRadius;
        public Vector4 Pos = op.PosRot;
        // Several invisible casters share the exact BNpcName and have real HP.
        // Require the name match to be targetable at least once in this sample.
        public bool Boss => !Helper && Targetable && Matches(Fate,NameId);
    }

    // Brothers has two distinct targetable bosses.
    private static bool Matches(uint fate, uint nameId) =>
        (Primary.TryGetValue(fate, out var name) && name == nameId) || (fate == 1358 && nameId == 7515);

    private sealed class Encounter
    {
        public readonly HashSet<uint> Bosses = [];
        public readonly Dictionary<Npc,int> Indices = [];
        public readonly List<Observation> Events = [];
        public readonly List<Indicator> Indicators = [];
        // Only the indices into Indicators can leave memory, never these keys.
        public readonly Dictionary<ulong,List<int>> Markers = [];
    }
    private readonly Dictionary<ulong,Npc> _npcs = [];
    private readonly Dictionary<ulong,Vector4> _players = [];
    private readonly Dictionary<uint,Encounter> _fights = [];
    private DateTime? _start;
    private int _time;
    public ushort Zone { get; private set; }

    private static float Round(float value) => MathF.Round(value, 3);
    private static float[] XZ(Vector3 pos) => [Round(pos.X), Round(pos.Z)];
    private string Target(ulong self, ulong target) =>
        target is 0 or 0xE0000000 ? "none" : self == target ? "self" :
        _players.ContainsKey(target) ? "player" : _npcs.ContainsKey(target) ? "npc" : "unknown";

    public bool Visit(WorldState _, WorldState.Operation op)
    {
        switch (op)
        {
            case WorldState.OpZoneChange z:
                if (Zone != 0 && Zone != z.Zone) return false;
                Zone = z.Zone;
                break;
            case WorldState.OpFrameStart f:
                _start ??= f.Frame.Timestamp;
                _time = (int)(f.Frame.Timestamp-_start.Value).TotalMilliseconds;
                break;
            case ActorState.OpCreate c:
                _npcs.Remove(c.InstanceID);
                DropPlayer(c.InstanceID);
                // Subkind can vary between patches. The high byte is ObjectKind.
                if (((ushort)c.Type >> 8) == ((ushort)ActorType.Player >> 8)) _players[c.InstanceID] = c.PosRot;
                if (c.Type is ActorType.Enemy or ActorType.Part or ActorType.Helper)
                {
                    var npc = new Npc(c);
                    _npcs[c.InstanceID] = npc;
                    if (Primary.ContainsKey(npc.Fate)) Add(npc, "spawn", 0);
                }
                break;
            case ActorState.OpDestroy d:
                DropPlayer(d.InstanceID);
                _npcs.Remove(d.InstanceID);
                break;
            case ActorState.OpMove m:
                if (_npcs.TryGetValue(m.InstanceID, out var mover)) mover.Pos = m.PosRot;
                else if (_players.ContainsKey(m.InstanceID)) _players[m.InstanceID] = m.PosRot;
                break;
            case ActorState.OpRename r:
                if (_npcs.TryGetValue(r.InstanceID, out var renamed)) renamed.NameId = r.NameID;
                break;
            case ActorState.Operation a when _npcs.TryGetValue(a.InstanceID, out var actor):
                VisitNpc(actor, a);
                break;
            case ActorState.OpIcon i when _players.TryGetValue(i.InstanceID, out var p):
                MarkNearby(i.InstanceID, p, "icon", i.IconID);
                break;
            case ActorState.OpVFX v when _players.TryGetValue(v.InstanceID, out var p):
                MarkNearby(v.InstanceID, p, "vfx", v.VfxID);
                break;
            case ActorState.OpTether t when _players.ContainsKey(t.InstanceID) &&
                _npcs.TryGetValue(t.Value.Target, out var to):
                Add(to, "tetherFromPlayer", t.Value.ID, "player");
                break;
        }
        return true;
    }

    // No player coordinates, IDs, or per-player sequences leave this class. Markers
    // on players do not name their caster, so they remain separate candidates.
    private uint NearbyFate(Vector4 p)
    {
        uint fate = 0;
        foreach (var n in _npcs.Values)
        {
            if (!n.Boss || Vector3.DistanceSquared(new(n.Pos.X,n.Pos.Y,n.Pos.Z),new(p.X,p.Y,p.Z)) > 60*60) continue;
            if (fate != 0 && fate != n.Fate) return 0;
            fate = n.Fate;
        }
        return fate;
    }

    private void DropPlayer(ulong actor)
    {
        if (_players.Remove(actor))
            foreach (var f in _fights.Values) f.Markers.Remove(actor);
    }

    private void MarkNearby(ulong actor, Vector4 p, string kind, uint id)
    {
        if (!_fights.TryGetValue(NearbyFate(p), out var fight)) return;
        if (!fight.Markers.TryGetValue(actor, out var list)) fight.Markers[actor] = list = [];
        list.Add(fight.Indicators.Count);
        fight.Indicators.Add(new(_time,kind,id));
    }

    private int[]? Linked(Encounter fight, ulong target, List<ActorCastEvent.Target>? hits = null)
    {
        if (fight.Markers.Count == 0) return null;
        SortedSet<int>? matches = null;
        void Check(ulong actor)
        {
            if (!fight.Markers.TryGetValue(actor, out var indices)) return;
            foreach (var index in indices)
                if (_time - fight.Indicators[index].T is >=0 and <=15000)
                    (matches ??= []).Add(index);
        }
        if (hits != null)
            foreach (var hit in hits) Check(hit.ID);
        else
            Check(target);
        return matches?.ToArray();
    }

    private void VisitNpc(Npc npc, ActorState.Operation op)
    {
        switch (op)
        {
            case ActorState.OpCastInfo { Value: { } cast } when cast.IsSpell():
                npc.LastCast = cast.Action.ID;
                Add(npc, "cast", cast.Action.ID, Target(op.InstanceID,cast.TargetID), XZ(cast.Location),
                    Round(cast.Rotation.Rad), (int)MathF.Round(cast.TotalTime*1000), (int)MathF.Round(cast.ElapsedTime*1000),
                    interruptible:cast.Interruptible, targetID:cast.TargetID);
                break;
            case ActorState.OpCastInfo { Value: null } when npc.LastCast != 0:
                Add(npc, "castEnd", npc.LastCast);
                npc.LastCast = 0;
                break;
            case ActorState.OpCastEvent { Value: var hit } when hit.IsSpell():
                var effects = new SortedSet<string>(StringComparer.Ordinal);
                var count = 0;
                float min = float.MaxValue, max = 0, angle = 0, lateral = 0;
                var (sin,cos) = MathF.SinCos(hit.Rotation.Rad);
                foreach (var target in hit.Targets)
                {
                    var damage = false;
                    foreach (var effect in target.Effects.ValidEffects())
                    {
                        damage |= effect.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage;
                        var text = effect.Type switch
                        {
                            ActionEffectType.Knockback => $"kb:{effect.Value}:{effect.Param0}",
                            ActionEffectType.ApplyStatusEffectTarget => $"status:{effect.Value}",
                            ActionEffectType.ApplyStatusEffectSource => $"self:{effect.Value}",
                            _ => effect.Type.ToString()
                        };
                        effects.Add(text);
                    }
                    if (damage && _players.TryGetValue(target.ID, out var pos))
                    {
                        var dx = pos.X - npc.Pos.X;
                        var dz = pos.Z - npc.Pos.Z;
                        var distance = MathF.Sqrt(dx*dx+dz*dz);
                        var side = MathF.Abs(dx*cos-dz*sin);
                        ++count;
                        min = MathF.Min(min,distance);
                        max = MathF.Max(max,distance);
                        angle = MathF.Max(angle,MathF.Atan2(side,dx*sin+dz*cos)*180/MathF.PI);
                        lateral = MathF.Max(lateral,side);
                    }
                }
                Add(npc, "effect", hit.Action.ID, Target(op.InstanceID, hit.MainTargetID), XZ(hit.TargetPos),
                    Round(hit.Rotation.Rad), hits:hit.Targets.Count, effects:effects.ToArray(),
                    extent:count==0 ? null : new(count,Round(min),Round(max),Round(angle),Round(lateral)),
                    targetID:hit.MainTargetID, hitTargets:hit.Targets);
                break;
            case ActorState.OpSizeChange size:
                npc.ActiveRadius = size.HitboxRadius;
                break;
            case ActorState.OpHPMP h:
                npc.MaxHP = h.HPMP.MaxHP;
                break;
            case ActorState.OpTargetable t:
                npc.Targetable = t.Value;
                Add(npc, "targetable", t.Value ? 1u : 0);
                break;
            case ActorState.OpDead { Value:true }:
                Add(npc, "death", 0);
                break;
            case ActorState.OpCombat c:
                Add(npc, "combat", c.Value ? 1u : 0);
                break;
            case ActorState.OpVFX v:
                Add(npc, "vfx", v.VfxID, Target(op.InstanceID, v.TargetID));
                break;
            case ActorState.OpStatus s when s.Value.ID != 0 && s.Value.SourceID == s.InstanceID:
                Add(npc, "status", s.Value.ID, extra:s.Value.Extra);
                break;
            case ActorState.OpTether t:
                Add(npc, "tether", t.Value.ID, Target(op.InstanceID, t.Value.Target));
                break;
            case ActorState.OpIcon i:
                Add(npc, "icon", i.IconID, Target(op.InstanceID, i.TargetID));
                break;
            case ActorState.OpPlayActionTimelineEvent t:
                Add(npc, "timeline", t.ActionTimelineID);
                break;
            case ActorState.OpModelState m:
                Add(npc, "model", m.Value.ModelState, extra:(uint)(m.Value.AnimState1 + (m.Value.AnimState2 << 8)));
                break;
        }
    }

    private void Add(Npc npc, string kind, uint id, string? target=null, float[]? aim=null, float? direction=null,
        int? duration=null, int? elapsed=null, int? hits=null, string[]? effects=null, uint? extra=null, HitExtent? extent=null,
        bool? interruptible=null, ulong targetID=0, List<ActorCastEvent.Target>? hitTargets=null)
    {
        var fate = npc.Fate;
        if (!Primary.ContainsKey(fate))
        {
            // Some anonymous helper BNpcs have no FATE tag. Keep only unambiguous
            // spatial candidates and mark them separately; never infer a boss ID.
            if (fate != 0 || !npc.Helper || kind is not ("cast" or "effect")) return;
            fate = NearbyFate(npc.Pos);
            if (fate == 0) return;
        }
        if (!_fights.TryGetValue(fate, out var fight)) _fights[fate] = fight = new();
        if (npc.Boss) fight.Bosses.Add(npc.Oid);
        if (!fight.Indices.TryGetValue(npc,out var index)) fight.Indices[npc] = index = fight.Indices.Count+1;
        fight.Events.Add(new(_time,kind,id,index,npc.Oid,npc.NameId,[Round(npc.Pos.X),Round(npc.Pos.Z)],
            Round(npc.Radius),Round(npc.Pos.W),target,aim,direction,duration,elapsed,hits,effects,extra,npc.Fate==0 ? true : null,
            kind=="spawn" ? new(npc.Type.ToString(),npc.Targetable,npc.MaxHP) : null, extent, interruptible,
            npc.ActiveRadius!=npc.Radius ? Round(npc.ActiveRadius) : null,
            targetID!=0 ? Linked(fight,targetID) : null, hitTargets!=null ? Linked(fight,0,hitTargets) : null));
    }

    public IEnumerable<Fight> Fights()
    {
        foreach (var (id,f) in _fights.OrderBy(kv => kv.Key))
        {
            if (!IsKnown(Zone,id) || f.Bosses.Count==0 || !f.Events.Any(e => e.Candidate!=true && e.Kind is "cast" or "effect")) continue;
            var origin = f.Events[0].T;
            yield return new(id, f.Bosses.Order().ToArray(), f.Events.Select(e => e with { T=e.T-origin }).ToList(),
                f.Indicators.Select(i => i with { T=i.T-origin }).ToArray());
        }
    }
}
