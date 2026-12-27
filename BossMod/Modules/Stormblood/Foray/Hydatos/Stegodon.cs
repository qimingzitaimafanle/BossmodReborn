namespace BossMod.Stormblood.Foray.Hydatos.Stegodon;

public enum OID : uint
{
    Boss = 0x2742, // R8.000, x1
    HydatosPrimelephas = 0x26AF // R4.000, nearby enemies outside the FATE
}

public enum AID : uint
{
    AutoAttack = 15491, // Boss->player, no cast, single-target

    TrunkTawse = 14938, // Boss->self, 2.0s cast, range 10 120-degree cone
    TuskCharge1 = 14939, // Boss->location, 3.0s cast, width 10 rect charge, knockback 15 forward
    TuskCharge2 = 14940, // Boss->location, 4.0s cast, width 10 rect charge, knockback 15 forward
    TuskCharge3 = 14945, // Boss->location, 3.0s cast, width 10 rect charge, knockback 15 forward
    TuskCharge4 = 14946, // Boss->location, 4.0s cast, width 10 rect charge, knockback 15 forward
    Siphon = 14941, // Boss->self, 4.0s cast, range 40 60-degree cone, pull and stun
    TuskButt = 14942, // Boss->self, no cast, range 10 120-degree cone
    Rear = 14953, // Boss->self, 3.0s cast, range 6+R circle, Vulnerability Up
    RockOfAges = 14954, // Boss->location, 3.0s cast, range 5 circle

    PrimelephasAutoAttack = 15212, // HydatosPrimelephas->player, no cast, single-target
    PrimelephasTrunkTawse = 15287, // HydatosPrimelephas->self, no cast, range 6 cone
    Rout = 15288, // HydatosPrimelephas->player, 5.0s cast, width 10 rect charge, knockback 10 forward
    PrimelephasRear = 15289 // HydatosPrimelephas->self, 3.0s cast, range 6 circle
}

public enum SID : uint
{
    Stun = 2 // Boss->player, applied by Siphon
}

sealed class TrunkTawse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TrunkTawse, new AOEShapeCone(10f, 60f.Degrees()));
// Include the endpoint even if the charge origin rounds away from it on the position grid.
sealed class TuskCharge(BossModule module) : Components.SimpleChargeAOEGroups(module,
    [(uint)AID.TuskCharge1, (uint)AID.TuskCharge2, (uint)AID.TuskCharge3, (uint)AID.TuskCharge4], 5f, extraLengthFront: 0.05f);
sealed class Rout(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.Rout, 5f);
sealed class PrimelephasRear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PrimelephasRear, 6f);

sealed class ChargeKnockbacks(BossModule module) : Components.GenericKnockback(module)
{
    private readonly TuskCharge _charges = module.FindComponent<TuskCharge>()!;
    private readonly Rout _rout = module.FindComponent<Rout>()!;
    private readonly List<Knockback> _sources = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _sources.Clear();
        foreach (var aoe in _charges.Casters)
            _sources.Add(new(aoe.Origin, 15f, aoe.Activation, aoe.Shape, aoe.Rotation, Kind.DirForward, actorID: aoe.ActorID));
        // Rout tracks its player target throughout the cast. Its lane can cross a fixed Tusk Charge.
        foreach (var bait in _rout.CurrentBaits)
            if (!bait.Source.IsDeadOrDestroyed)
                _sources.Add(new(bait.Source.Position, 10f, bait.Activation, actor == bait.Target ? null : bait.Shape,
                    bait.Rotation, Kind.DirForward, actorID: bait.Source.InstanceID));
        if (_sources.Count > 1)
            SortHelpers.SortKnockbacksByActivation(_sources);
        return CollectionsMarshal.AsSpan(_sources);
    }
}

sealed class Siphon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Siphon, Stegodon.PullCone);
sealed class SiphonPull(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Siphon, 60f,
    shape: Stegodon.PullCone, kind: Kind.TowardsOrigin, minDistanceBetweenHitboxes: true);
sealed class Rear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rear, 14f);
sealed class RockOfAges(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockOfAges, 5f);

sealed class TuskButt(BossModule module) : Components.GenericAOEs(module, (uint)AID.TuskButt)
{
    private static readonly AOEShapeCone cone = new(10f, 60f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_aoe.Length == 0 || _aoe[0].Activation <= WorldState.CurrentTime)
            return;
        // Siphon stuns through Tusk Butt. A pulled player can still appear outside the cone while moving.
        BitMask stunned = default;
        foreach (var (i, player) in Raid.WithSlot())
            if (player.FindStatus((uint)SID.Stun, _aoe[0].ActorID)?.ExpireAt >= _aoe[0].Activation)
                stunned.Set(i);
        if (stunned != default)
            hints.AddPredictedDamage(stunned, _aoe[0].Activation, AIHints.PredictedDamageType.None);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Siphon)
        {
            _aoe = [new(cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 2.6d), actorID: caster.InstanceID)];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Siphon && !spell.EventHappened)
            _aoe = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Siphon)
        {
            _aoe = [new(cone, caster.Position, spell.Rotation, WorldState.FutureTime(2.56d), actorID: caster.InstanceID)];
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}

sealed class AvoidPrimelephasPulls(BossModule module) : BossComponent(module)
{
    // Circle of Scorn and Reprisal reach 5y to the edge of the enemy's hitbox.
    private const float SplashRange = 5f;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!actor.InCombat || actor.IsDeadOrDestroyed || WorldState.Client.ActiveFate.ID != Module.Info?.NameID)
            return;
        List<(WPos Center, float Radius)>? nearby = null;
        foreach (var mob in Module.Enemies((uint)OID.HydatosPrimelephas))
        {
            // A mob fighting another group can still be pulled. Snapshot positions for async pathfinding.
            if (mob.FateID != 0 || !mob.IsTargetable || mob.IsAlly || mob.IsDeadOrDestroyed || mob.PendingDead ||
                mob.AggroPlayer || mob.TargetID == actor.InstanceID || Math.Abs(mob.PosRot.Y - actor.PosRot.Y) > 12f ||
                !mob.Position.InCircle(actor.Position, 20f))
                continue;
            (nearby ??= []).Add((mob.Position, SplashRange + mob.HitboxRadius));
        }
        if (nearby != null)
        {
            // Cap the combined cost below a melee goal, even when several enemies overlap.
            hints.GoalZones.Add(p =>
            {
                foreach (var (center, radius) in nearby)
                    if (p.InCircle(center, radius))
                        return -0.5f;
                return 0f;
            });
        }
    }
}

sealed class StegodonStates : StateMachineBuilder
{
    public StegodonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TrunkTawse>()
            .ActivateOnEnter<TuskCharge>()
            .ActivateOnEnter<Rout>()
            .ActivateOnEnter<ChargeKnockbacks>()
            .ActivateOnEnter<PrimelephasRear>()
            .ActivateOnEnter<AvoidPrimelephasPulls>()
            .ActivateOnEnter<Siphon>()
            .ActivateOnEnter<SiphonPull>()
            .ActivateOnEnter<TuskButt>()
            .ActivateOnEnter<Rear>()
            .ActivateOnEnter<RockOfAges>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639u, NameID = 1413u, SortOrder = 2)]
public sealed class Stegodon(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    internal static readonly AOEShapeCone PullCone = new(40f, 30f.Degrees());

    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
