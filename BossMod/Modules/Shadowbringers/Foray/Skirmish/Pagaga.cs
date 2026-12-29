namespace BossMod.Shadowbringers.Foray.Skirmish.Pagaga;

public enum OID : uint
{
    Boss = 0x3396, // Pagaga
    Torama = 0x33B2,
    Bandersnatch = 0x33B1
}

public enum AID : uint
{
    BloodCyclone = 24928, // Boss->self, 3.0s, range 5 circle
    BeastOrder = 24929, // Boss->beasts, applies status 2284
    PredatorClaws = 24930, // Bandersnatch->self, 3.0s, range 9, 90-degree cone
    BestialBlaze = 24931, // Bandersnatch->location, 3.0s, range 5 circle
    WideBlaster = 24932, // Torama->self, 3.0s, range 12, 90-degree cone
    ChargedWhisker = 24933, // Torama->self, 3.0s, range 7 circle
    DeathSpin = 24413, // roaming magitek patrol, 8y self circle
    MagitekNapalm = 24414 // roaming magitek patrol, 5y ground circle
}

sealed class BloodCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BloodCyclone, 5f);
sealed class PredatorClaws(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PredatorClaws, new AOEShapeCone(9f, 45f.Degrees()));
sealed class BestialBlaze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BestialBlaze, 5f);
sealed class WideBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WideBlaster, new AOEShapeCone(12f, 45f.Degrees()));
sealed class ChargedWhisker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ChargedWhisker, 7f);
sealed class BeastOrder(BossModule module) : Components.CastHint(module, (uint)AID.BeastOrder, "Pagaga is empowering her beasts", true);

sealed class DeathSpin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeathSpin, 8f);
sealed class MagitekNapalm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekNapalm, 5f);

sealed class PagagaStates : StateMachineBuilder
{
    public PagagaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<PredatorClaws>()
            .ActivateOnEnter<BestialBlaze>()
            .ActivateOnEnter<WideBlaster>()
            .ActivateOnEnter<ChargedWhisker>()
            .ActivateOnEnter<BeastOrder>()
            .ActivateOnEnter<DeathSpin>()
            .ActivateOnEnter<MagitekNapalm>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1717u)]
public sealed class Pagaga(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] beasts = [(uint)OID.Bandersnatch, (uint)OID.Torama];

    // Pagaga disengages and leaves at low HP. Waiting for a death event keeps
    // the module active after the skirmish has already finished.
    protected override bool CheckPull() => PrimaryActor.FateID == 1717 && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    public override bool CheckReset() => !PrimaryActor.InCombat || !PrimaryActor.IsTargetable
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, beasts);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
        {
            if (enemy.Actor == PrimaryActor)
            {
                enemy.Priority = 1;
            }
            else if (enemy.Actor.OID is (uint)OID.Bandersnatch or (uint)OID.Torama && enemy.Actor.FateID == 1717)
            {
                enemy.Priority = 0;
            }
        }
    }
}
