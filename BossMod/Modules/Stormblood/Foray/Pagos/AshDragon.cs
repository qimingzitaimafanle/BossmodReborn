namespace BossMod.Stormblood.Foray.Pagos.AshDragon;

public enum OID : uint
{
    Boss = 0x2397, // R6.5
    UnquietDead = 0x2398
}

public enum AID : uint
{
    LithicBreath = 11576, // range 25+R, petrification
    TheLook = 11577, // instant, range 6+R, 120-degree frontal cleave
    TailDrive = 11578, // cast rotation points backwards already
    Rocksplitter = 11579 // UnquietDead->self
}

// No fan omen. Use a conservative half-angle for the gap between hits and unaffected players.
sealed class LithicBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LithicBreath, new AOEShapeCone(31.5f, 60f.Degrees()));
sealed class TailDrive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailDrive, new AOEShapeCone(36.5f, 45f.Degrees()));
sealed class Rocksplitter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rocksplitter, 10f);

// The Look follows a tail swipe or an unpaired breath. Its timing varies and
// the current target can already have moved out of the dragon's facing.
sealed class TheLook(BossModule module) : Components.Cleave(module, (uint)AID.TheLook, new AOEShapeCone(12.5f, 60f.Degrees()))
{
    private readonly List<(Actor origin, Actor target, Angle angle)> _origins = new(1);
    private DateTime _start, _end;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor)
        {
            _end = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        switch (spell.Action.ID)
        {
            case (uint)AID.LithicBreath:
                _start = WorldState.FutureTime(2.5d); // allow the paired Tail Drive to start
                _end = WorldState.FutureTime(5d);
                break;
            case (uint)AID.TailDrive:
                _start = WorldState.CurrentTime;
                _end = WorldState.FutureTime(7d);
                break;
            case (uint)AID.TheLook:
                ++NumCasts;
                _end = default;
                break;
        }
    }

    public override List<(Actor origin, Actor target, Angle angle)> OriginsAndTargets()
    {
        _origins.Clear();
        var boss = Module.PrimaryActor;
        if (WorldState.CurrentTime >= _start && WorldState.CurrentTime < _end && boss.IsTargetable && !boss.IsDead && boss.CastInfo == null
            && WorldState.Actors.Find(boss.TargetID) is { IsDead: false } target)
        {
            _origins.Add((boss, target, boss.Rotation));
        }
        return _origins;
    }
}

sealed class AshDragonStates : PagosStates
{
    public AshDragonStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<LithicBreath>()
            .ActivateOnEnter<TheLook>()
            .ActivateOnEnter<TailDrive>()
            .ActivateOnEnter<Rocksplitter>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1353, SortOrder = 4)]
public sealed class AshDragon(WorldState ws, Actor primary) : PagosNM(ws, primary);
