namespace BossMod.Shadowbringers.Foray.Skirmish.PagagasStand;

public enum OID : uint
{
    Boss = 0x334C, // Pagaga in skirmish 1725, not the earlier encounter
    Berda = 0x334D,
    Obda = 0x334E
}

public enum AID : uint
{
    BloodCyclone = 24801,
    BeastOrder = 24802,
    Dive = 24804,
    Freefall = 24805,
    MountainBreeze = 24806,
    GoldenTalons = 24807,
    MagitekLaser = 24417,
    DiffractiveLaser = 24422,
    MagitekNapalm = 24424,
    GrandSword = 24425,
    AirstrikeLarge = 24703,
    AirstrikeSmall = 24704,
    AirstrikeMedium = 24705
}

sealed class BloodCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BloodCyclone, 5f);
sealed class Freefall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Freefall, 8f);
sealed class MountainBreeze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MountainBreeze, new AOEShapeRect(45f, 2.5f));
sealed class GoldenTalons(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GoldenTalons, new AOEShapeCone(8f, 45f.Degrees()));

// Nearby patrols and bombardments remain active during the skirmish.
sealed class MagitekLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekLaser, new AOEShapeRect(38f, 3f));
sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, 5f);
sealed class MagitekNapalm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekNapalm, 8f);
sealed class GrandSword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandSword, new AOEShapeCone(12f, 60f.Degrees()));
sealed class AirstrikeLarge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AirstrikeLarge, 10f);
sealed class AirstrikeSmall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AirstrikeSmall, 4f);
sealed class AirstrikeMedium(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AirstrikeMedium, 6f);

sealed class BeastOrder(BossModule module) : BossComponent(module)
{
    private DateTime _expires;
    private int _dives;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BeastOrder)
        {
            _expires = WorldState.FutureTime(15.5d);
            _dives = 0;
            foreach (var beast in Module.Enemies(PagagasStand.Beasts))
                if (!beast.IsDeadOrDestroyed && beast.IsTargetable && beast.InCombat)
                    ++_dives;
        }
        else if (spell.Action.ID == (uint)AID.Dive && _dives > 0)
            --_dives;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus(2645) != null)
            hints.Add("Prey: bait the beasts' line attacks away from others!");
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        // Instant dives land at different ground positions. Prey is not a reliable center.
        if (_dives > 0 && _expires > WorldState.CurrentTime && _expires <= WorldState.FutureTime(6d))
            hints.Add("Watch for the beasts' dives after the second set of lines!");
    }
}

sealed class PagagasStandStates : StateMachineBuilder
{
    public PagagasStandStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<Freefall>()
            .ActivateOnEnter<MountainBreeze>()
            .ActivateOnEnter<GoldenTalons>()
            .ActivateOnEnter<BeastOrder>()
            .ActivateOnEnter<MagitekLaser>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<MagitekNapalm>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<AirstrikeLarge>()
            .ActivateOnEnter<AirstrikeSmall>()
            .ActivateOnEnter<AirstrikeMedium>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1725u)]
public sealed class PagagasStand(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    internal static readonly uint[] Beasts = [(uint)OID.Berda, (uint)OID.Obda];

    private bool Fighting => PrimaryActor.IsTargetable && PrimaryActor.InCombat && !PrimaryActor.IsDeadOrDestroyed;
    protected override bool CheckPull() => PrimaryActor.FateID == 1725 && Fighting && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;
    public override bool CheckReset() => !Fighting || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, Beasts);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor.FateID == 1725 && enemy.Actor.OID is (uint)OID.Boss or (uint)OID.Berda or (uint)OID.Obda)
                enemy.Priority = 1;
    }
}
