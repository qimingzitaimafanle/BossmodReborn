namespace BossMod.Shadowbringers.Foray.Skirmish.Lovro;

public enum OID : uint
{
    Boss = 0x33A0,
    WhiteMana = 0x33DA,
    BlackMana = 0x33DB
}

public enum AID : uint
{
    Veraero = 24941,
    Verthunder = 24942,
    Puncture = 24943,
    CrimsonCataclysm = 24945,
    WhiteManaBurst = 25030,
    BlackManaBurst = 25031
}

// Lovro places small circles on the ground. Mana detonates at its own location.
sealed class Veraero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Veraero, 5f);
sealed class Verthunder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Verthunder, 5f);
sealed class Puncture(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Puncture, 5f);
sealed class CrimsonCataclysm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrimsonCataclysm, 15f);
sealed class BlackManaBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlackManaBurst, 6f);
sealed class WhiteManaBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteManaBurst, 6f);

// The first single-target hit applies Prey. The actual circle appears later,
// at the marked player's location when Puncture starts casting.
sealed class Prey(BossModule module) : BossComponent(module)
{
    private ulong _target;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == 2645 && status.SourceID == Module.PrimaryActor.InstanceID && Module.PrimaryActor.CastInfo?.Action.ID != (uint)AID.Puncture)
            _target = actor.InstanceID;
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == 2645 && actor.InstanceID == _target)
            _target = 0;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Puncture)
            _target = 0;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.InstanceID == _target)
            hints.Add("Bait Puncture away from others!");
    }
}

sealed class LovroStates : StateMachineBuilder
{
    public LovroStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Prey>()
            .ActivateOnEnter<Veraero>()
            .ActivateOnEnter<Verthunder>()
            .ActivateOnEnter<Puncture>()
            .ActivateOnEnter<CrimsonCataclysm>()
            .ActivateOnEnter<BlackManaBurst>()
            .ActivateOnEnter<WhiteManaBurst>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1731u)]
public sealed class Lovro(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly WPos _center = new(-713.36f, 369.31f);

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1731 && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(_center, 50f) == true;

    public override bool CheckReset() => !PrimaryActor.InCombat || !PrimaryActor.IsTargetable
        || Raid.Player()?.Position.InCircle(_center, 60f) != true;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor && !enemy.Actor.IsAlly)
                enemy.Priority = 1;
    }
}
