namespace BossMod.Stormblood.Foray.Hydatos.KingGoldemar;

public enum OID : uint
{
    Boss = 0x2745, // R2.6
    KingsKnight = 0x2771, // R0.9
    DunurStrikeHelper = 0x276F // R0.5, untargetable
}

public enum AID : uint
{
    AutoAttack = 14927, // Boss->player, no cast, single-target
    Necromancy = 14931, // Boss->self, 3.0s cast, summons King's Knights
    Hellclap = 14934, // Boss->player, 4.0s cast, range 5 circle
    AutoAttackKnight = 15066, // KingsKnight->player, no cast, single-target
    DeadOrUndead = 14935, // KingsKnight->self, 4.0s cast, range 30 donut, Vulnerability Up
    DunurStrike = 14929, // Boss->self, 4.0s cast, visual
    DunurStrikeAOE = 14932 // DunurStrikeHelper->location, 4.0s cast, range 8 circle, Vulnerability Up
}

sealed class Necromancy(BossModule module) : Components.CastHint(module, (uint)AID.Necromancy, "King's Knights incoming!");
sealed class Hellclap(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Hellclap, 5f);

// No omen specifies the inner radius. Use a conservative estimate based on the safe positions near each knight.
sealed class DeadOrUndead(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeadOrUndead, new AOEShapeDonut(7f, 30f));

// Both ground casts outlast the boss's visual by about a second.
sealed class DunurStrike(BossModule module) : Components.CastHint(module, (uint)AID.DunurStrike, "Watch for ground circles!");
sealed class DunurStrikeAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DunurStrikeAOE, 8f);

sealed class KingGoldemarStates : StateMachineBuilder
{
    public KingGoldemarStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Necromancy>()
            .ActivateOnEnter<Hellclap>()
            .ActivateOnEnter<DeadOrUndead>()
            .ActivateOnEnter<DunurStrike>()
            .ActivateOnEnter<DunurStrikeAOE>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1418, SortOrder = 7)]
public sealed class KingGoldemar(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        foreach (var knight in Enemies((uint)OID.KingsKnight))
        {
            if (knight.IsTargetable && !knight.IsDeadOrDestroyed && knight.FateID == PrimaryActor.FateID)
            {
                Arena.Actor(knight);
            }
        }
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
        {
            boss.Priority = 1;
        }
    }
}
