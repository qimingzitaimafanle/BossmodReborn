namespace BossMod.Shadowbringers.Foray.Skirmish.SneakAndSpell;

public enum OID : uint
{
    Boss = 0x2F66, // R2.400, shadow familiar
    Signifer1 = 0x2F74, // R0.500, 4th Legion signifer
    Signifer2 = 0x2F75, // R0.500, 4th Legion signifer
    Signifer3 = 0x2F76, // R0.500, 4th Legion signifer
    Medicus = 0x2F77, // R0.500, 4th Legion medicus
    Hoplomachus = 0x2F78 // R0.500, 4th Legion hoplomachus
}

public enum AID : uint
{
    Fire = 21587, // Signifer1/2/3->player, 1.0s cast, single-target
    Stone = 21588, // Medicus->player, 1.0s cast, single-target
    FastBlade = 21532, // Hoplomachus->player, no cast, single-target
    AutoAttack = 21263, // Hoplomachus->player, no cast, single-target

    DarkArrivisme = 20563, // Boss->location, 3.0s cast, range 5 circle
    FireII = 21332 // Signifer1/2/3->location, 4.0s cast, range 5 circle
}

sealed class DarkArrivisme(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkArrivisme, 5f);
sealed class FireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireII, 5f);

sealed class SneakAndSpellStates : StateMachineBuilder
{
    public SneakAndSpellStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DarkArrivisme>()
            .ActivateOnEnter<FireII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1597u)]
public sealed class SneakAndSpell(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Signifer1, (uint)OID.Signifer2, (uint)OID.Signifer3, (uint)OID.Medicus, (uint)OID.Hoplomachus];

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
