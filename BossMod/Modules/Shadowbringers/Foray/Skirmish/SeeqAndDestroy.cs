namespace BossMod.Shadowbringers.Foray.Skirmish.SeeqAndDestroy;

public enum OID : uint
{
    Boss = 0x2F59, // R1.500, Daguza the Shrewd
    Henchman1 = 0x2F5A, // R1.000, Daguza's henchman
    Henchman2 = 0x2F5B, // R0.960, Daguza's henchman
    Henchman3 = 0x2F5C, // R0.960, Daguza's henchman
    Henchman4 = 0x2F5D, // R1.900, Daguza's henchman
    TamedPeiste = 0x2F5E, // R2.200, tamed peiste
    TamedMada = 0x2F5F, // R2.280, tamed mada
    TamedLion = 0x2F60, // R2.000, tamed lion
    TamedCyclops = 0x2F61, // R4.000, tamed cyclops
    WarGarula = 0x2F62 // R4.000, war Garula
}

public enum AID : uint
{
    RunWild = 21286, // Boss->WarGarula, 4.0s cast, single-target

    Lunge = 21478, // Boss->self, 3.0s cast, range 4 width 3 rect
    Overpower = 21287, // Henchman1->self, 4.0s cast, range 6 90-degree cone
    Iai = 21288, // Henchman3->self, 3.0s cast, range 6 120-degree cone
    Buffet = 21289, // TamedMada->self, 3.0s cast, range 8 120-degree cone
    Glower = 21290, // TamedCyclops->self, 3.0s cast, range 17 width 7 rect
    HundredTonzeSwing = 21291, // TamedCyclops->self, 5.0s cast, range 13 circle
    Heave = 21292, // WarGarula->self, 2.5s cast, range 9+R 120-degree cone
    DisorientingGroan = 21293 // WarGarula->self, 5.0s cast, range 15 circle
}

sealed class Lunge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(6f, 45f.Degrees()));
sealed class Iai(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Iai, new AOEShapeCone(6f, 60f.Degrees()));
sealed class Buffet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Buffet, new AOEShapeCone(8f, 60f.Degrees()));
sealed class Glower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Glower, new AOEShapeRect(17f, 3.5f));
sealed class HundredTonzeSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HundredTonzeSwing, 13f);
sealed class Heave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heave, new AOEShapeCone(13f, 60f.Degrees()));
sealed class DisorientingGroan(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DisorientingGroan, 15f);

sealed class SeeqAndDestroyStates : StateMachineBuilder
{
    public SeeqAndDestroyStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<Overpower>()
            .ActivateOnEnter<Iai>()
            .ActivateOnEnter<Buffet>()
            .ActivateOnEnter<Glower>()
            .ActivateOnEnter<HundredTonzeSwing>()
            .ActivateOnEnter<Heave>()
            .ActivateOnEnter<DisorientingGroan>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1603u)]
public sealed class SeeqAndDestroy(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Henchman1, (uint)OID.Henchman2, (uint)OID.Henchman3, (uint)OID.Henchman4,
        (uint)OID.TamedPeiste, (uint)OID.TamedMada, (uint)OID.TamedLion, (uint)OID.TamedCyclops, (uint)OID.WarGarula];

    // Check against live PrimaryActor position because OpenWorldFate's Arena.Center stays at spawn position until after CheckPull succeeds.
    protected override bool CheckPull() => PrimaryActor.IsTargetable && PrimaryActor.InCombat && (Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) ?? false);
    public override bool CheckReset() => !PrimaryActor.InCombat || !(Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) ?? false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}
