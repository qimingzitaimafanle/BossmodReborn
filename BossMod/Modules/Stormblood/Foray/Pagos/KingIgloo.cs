namespace BossMod.Stormblood.Foray.Pagos.KingIgloo;

public enum OID : uint
{
    Boss = 0x23B8, // R9.6
    Igloo = 0x23B9,
    Helper = 0x23BA
}

public enum AID : uint
{
    Jump = 11675, // untargeted relocation, followed by Snowcap
    Snowcap = 11676,
    SnowcapIgloo = 11677,
    WhiteDeath = 11678, // range 45+R, deep freeze
    Snowblind = 11679,
    SnowblindIgloo = 11680,
    BergyBit = 11681 // Helper->location
}

// The jump has no destination in the action event. Wait for the cast at the
// new position before adding the circle.
sealed class Jump(BossModule module) : BossComponent(module)
{
    private DateTime _until;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == (uint)AID.Jump)
        {
            _until = WorldState.FutureTime(2.5d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor)
        {
            _until = default;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_until > WorldState.CurrentTime)
        {
            hints.Add("Snowcap after jump");
        }
    }
}

sealed class SnowcapSnowblind(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Snowcap, (uint)AID.SnowcapIgloo, (uint)AID.Snowblind, (uint)AID.SnowblindIgloo], 12f);
sealed class WhiteDeath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteDeath, new AOEShapeCone(54.6f, 45f.Degrees()));
sealed class BergyBit(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BergyBit, 6f);

sealed class KingIglooStates : PagosStates
{
    public KingIglooStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Jump>()
            .ActivateOnEnter<SnowcapSnowblind>()
            .ActivateOnEnter<WhiteDeath>()
            .ActivateOnEnter<BergyBit>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1357, SortOrder = 7)]
public sealed class KingIgloo(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Igloo);
