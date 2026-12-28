namespace BossMod.Stormblood.Foray.Hydatos.KingGoldemar;

public enum OID : uint
{
    Boss = 0x2745, // R2.6
    KingsKnight = 0x2771, // R0.9
    DunurStrikeHelper = 0x276F, // R0.5, untargetable
    HydatosGrenade = 0x26A5, // R1.2, R1.5 after mutation
    ThorTheLost = 0x26BE, // R1.2
    HydatosWraith = 0x26E6 // R2.0
}

public enum AID : uint
{
    AutoAttack = 14927, // Boss->player, no cast, single-target
    ThundrisShriek = 14930, // Boss->self, 4.0s cast, range 50 circle
    Necromancy = 14931, // Boss->self, 3.0s cast, summons King's Knights
    Hellclap = 14934, // Boss->player, 4.0s cast, range 5 circle
    AutoAttackKnight = 15066, // KingsKnight->player, no cast, single-target
    DeadOrUndead = 14935, // KingsKnight->self, 4.0s cast, range 30 donut, Vulnerability Up
    DunurStrike = 14929, // Boss->self, 4.0s cast, visual
    DunurStrikeAOE = 14932, // DunurStrikeHelper->location, 4.0s cast, range 8 circle, Vulnerability Up

    GrenadeAutoAttack = 15202, // HydatosGrenade->player, no cast, single-target
    Burst = 15101, // HydatosGrenade->self, 3.0s cast, range 6 circle
    Mutation = 15130, // HydatosGrenade->self, 5.0s cast, single-target
    MutatedAutoAttack = 15168, // HydatosGrenade->player, no cast, single-target
    BurstMutated = 15102, // HydatosGrenade->self, 2.0s cast, range 6 circle
    ThorAutoAttack = 15227, // ThorTheLost->player, no cast, single-target
    SpinningKick = 15427, // ThorTheLost->self, 3.0s cast, range 3 circle
    LightningBolt = 15428, // ThorTheLost->location, 3.0s cast, range 5 circle
    WraithAutoAttack = 15251, // HydatosWraith->player, no cast, single-target
    AccursedPox = 15313 // HydatosWraith->location, 3.5s cast, range 8 circle, Petrification
}
public enum SID : uint
{
    Petrification = 1511 // Dispellable
}

sealed class ThundrisShriek(BossModule module) : Components.RaidwideCast(module, (uint)AID.ThundrisShriek, "Mitigate Thundris Shriek!")
{
    private const float Radius = 50f;
    private WPos _origin;
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor || spell.Action.ID != WatchedAction)
            return;
        base.OnCastStarted(caster, spell);
        _origin = spell.LocXZ;
        // NPCRemainingTime drops to zero when the cast bar ends, just before the damage resolves.
        _activation = Module.CastFinishAt(spell);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Active && actor.Position.InCircle(_origin, Radius))
            base.AddGlobalHints(actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Active)
            return;
        var targets = Raid.WithSlot().MaskInRadius(_origin, Radius);
        if (targets != default)
            hints.AddPredictedDamage(targets, _activation);
    }
}

sealed class Necromancy(BossModule module) : Components.CastHint(module, (uint)AID.Necromancy, "King's Knights incoming!");
sealed class Hellclap(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Hellclap, 5f);

// No omen specifies the inner radius. Use a conservative estimate based on the safe positions near each knight.
sealed class DeadOrUndead(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeadOrUndead, new AOEShapeDonut(8f, 30f));

// Both ground casts outlast the boss's visual by about a second.
sealed class DunurStrike(BossModule module) : Components.CastHint(module, (uint)AID.DunurStrike, "Watch for ground circles!");
sealed class DunurStrikeAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DunurStrikeAOE, 8f);

// A creature outside the arena can still place a circle near the player.
abstract class NearbyCircles(BossModule module, OID source, uint[] aids, float radius) : Components.SimpleAOEGroups(module, aids, radius)
{
    private readonly List<AOEInstance> _visible = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)source)
            base.OnCastStarted(caster, spell);
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _visible.Clear();
        var reach = Arena.Bounds.Radius + ((AOEShapeCircle)Shape).Radius;
        foreach (ref readonly var aoe in base.ActiveAOEs(slot, actor))
            if (aoe.Origin.InCircle(actor.Position, reach))
                _visible.Add(aoe);
        return CollectionsMarshal.AsSpan(_visible);
    }
}

sealed class Burst(BossModule module) : NearbyCircles(module, OID.HydatosGrenade, [(uint)AID.Burst, (uint)AID.BurstMutated], 6f);
sealed class SpinningKick(BossModule module) : NearbyCircles(module, OID.ThorTheLost, [(uint)AID.SpinningKick], 3f);
sealed class LightningBolt(BossModule module) : NearbyCircles(module, OID.ThorTheLost, [(uint)AID.LightningBolt], 5f);
sealed class AvoidGrenadePulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.HydatosGrenade);
sealed class Mutation(BossModule module) : Components.CastHint(module, (uint)AID.Mutation, "Hydatos Grenade is mutating!")
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.HydatosGrenade && Raid.Player() is { } player && player.Position.InCircle(caster.Position, 30f))
            base.OnCastStarted(caster, spell);
    }
}

sealed class AccursedPox(BossModule module) : NearbyCircles(module, OID.HydatosWraith, [(uint)AID.AccursedPox], 8f)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (actor.FindStatus((uint)SID.Petrification) != null)
            hints.Add("Cleanse Petrification!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var (i, member) in Raid.WithSlot())
            if (member.FindStatus((uint)SID.Petrification) != null)
                hints.ShouldCleanse.Set(i);

        // A distant wraith can aim at the arena while fighting another group. Avoid its circle without pulling it.
        foreach (ref readonly var aoe in ActiveAOEs(slot, actor))
            if (WorldState.Actors.Find(aoe.ActorID) is { OID: (uint)OID.HydatosWraith, CastInfo.Interruptible: true } caster &&
                (caster.AggroPlayer || Raid.FindSlot(caster.TargetID) is >= 0 and < PartyState.MaxPartySize) &&
                hints.FindEnemy(caster) is { Priority: >= 0 } enemy)
                enemy.ShouldBeInterrupted = true;
    }
}

sealed class KingGoldemarStates : StateMachineBuilder
{
    public KingGoldemarStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThundrisShriek>()
            .ActivateOnEnter<Necromancy>()
            .ActivateOnEnter<Hellclap>()
            .ActivateOnEnter<DeadOrUndead>()
            .ActivateOnEnter<DunurStrike>()
            .ActivateOnEnter<DunurStrikeAOE>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<SpinningKick>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<Mutation>()
            .ActivateOnEnter<AccursedPox>()
            .ActivateOnEnter<AvoidGrenadePulls>();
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
