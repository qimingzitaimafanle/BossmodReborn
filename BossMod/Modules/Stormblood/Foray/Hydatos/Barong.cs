namespace BossMod.Stormblood.Foray.Hydatos.Barong;

public enum OID : uint
{
    Boss = 0x2746, // R7.0
    BarongsFire = 0x2775, // R1.5
    FirespitHelper = 0x2776, // R0.5
    VolcanicGlowHelper = 0x2789 // R0.5
}
public enum AID : uint
{
    AutoAttack = 14928, // Boss->player, no cast, single-target
    MarkOfTheBeast = 15008, // Boss->self, 3.0s cast, range 12 120-degree cone
    Firespit = 15009, // Boss->self, 5.0s cast, visual
    BlisteringRoar = 15010, // Boss->self, 3.5s cast, range 40 width 20 rect
    Encinder = 15012, // Boss->self, 4.0s cast, range 50 circle
    PyroclasticSurge = 15013, // Boss->self, 3.0s cast, range 40 circle
    PyroclasticSurgeRepeat = 15014, // Boss->self, no cast, range 40 circle
    LavaDome = 15015, // Boss->self, 3.0s cast, range 18 circle
    Burn = 15016, // BarongsFire->self, no cast, range 5 circle
    BlazeSpikes = 15017, // Boss->self, 3.0s cast, single-target
    FirespitAOE = 15018, // FirespitHelper->player, range 6 circle, about 5s after the icon
    VolcanicGlowAOE = 15021, // VolcanicGlowHelper->self, 7.0s cast, range 31+R circle
    VolcanicGlow = 15023 // Boss->self, 3.0s cast, visual
}
public enum IconID : uint
{
    Firespit = 139
}
public enum SID : uint
{
    BlazeSpikes = 197, // Boss->Boss
    Burns = 267, // Boss->player
    VulnerabilityUp = 202 // BarongsFire->player
}

sealed class MarkOfTheBeast(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MarkOfTheBeast, new AOEShapeCone(12f, 60f.Degrees()));
sealed class BlisteringRoar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlisteringRoar, new AOEShapeRect(40f, 10f));
sealed class LavaDome(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LavaDome, 18f);

sealed class VolcanicGlow(BossModule module) : Components.CastHint(module, (uint)AID.VolcanicGlow, "Watch for the blast marker!");
sealed class VolcanicGlowAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VolcanicGlowAOE, 31.5f);

// Firespit resolves from a helper after Barong's own cast ends. The icon identifies the moving target.
sealed class Firespit(BossModule module) : Components.GenericBaitAway(module, (uint)AID.FirespitAOE,
    centerAtTarget: true, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private static readonly AOEShapeCircle Circle = new(6f);

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (CurrentBaits.Count == 0 && Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.Firespit)
            hints.Add("Watch for the Firespit spread!");
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.Firespit || Module.PrimaryActor.CastInfo?.Action.ID != (uint)AID.Firespit)
            return;
        var target = WorldState.Actors.Find(targetID) ?? actor;
        if (target.Type != ActorType.Player)
            return;
        foreach (var bait in CurrentBaits)
            if (bait.Target == target)
                return;
        CurrentBaits.Add(new(Module.PrimaryActor, target, Circle, WorldState.FutureTime(5d)));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == (uint)AID.Firespit && !spell.EventHappened)
            CurrentBaits.Clear();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && caster.OID == (uint)OID.FirespitHelper)
            CurrentBaits.RemoveAll(b => b.Target.InstanceID == spell.MainTargetID);
    }

    public override void Update()
    {
        if (CurrentBaits.Count > 0)
            CurrentBaits.RemoveAll(b => b.Target.IsDeadOrDestroyed || WorldState.CurrentTime > b.Activation.AddSeconds(0.5));
    }
}

sealed class Burn(BossModule module) : Components.GenericAOEs(module, (uint)AID.Burn, "Stay clear of Barong's fire!")
{
    private static readonly AOEShapeCircle shape = new(5f);
    private readonly List<AOEInstance> _fires = [];

    // The untargetable fires explode without a cast at different ages. Keep escape routes clear of live fires.
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _fires.Clear();
        foreach (var fire in Module.Enemies((uint)OID.BarongsFire))
            if (fire.FateID == Module.PrimaryActor.FateID && !fire.IsDeadOrDestroyed)
                _fires.Add(new(shape, fire.Position, actorID: fire.InstanceID));
        return CollectionsMarshal.AsSpan(_fires);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var fires = ActiveAOEs(slot, actor);
        if (fires.IsEmpty)
            return;
        foreach (ref readonly var fire in fires)
        {
            var zone = new SDCircle(fire.Origin, shape.Radius);
            hints.AddForbiddenZone(zone, source: fire.ActorID);
            // Without a temporary obstacle, a late Lava Dome escape can cut through a live fire.
            if (!zone.Contains(actor.Position))
                hints.TemporaryObstacles.Add(zone);
        }

        // Lava Dome leaves little time to run around fires. Prefer the outer part of melee range between casts.
        var boss = Module.PrimaryActor;
        var center = boss.Position;
        var radius = boss.HitboxRadius;
        var ready = radius + 1.5f;
        if (boss.CastInfo == null && actor.InCombat && actor.TargetID == boss.InstanceID && boss.TargetID != actor.InstanceID &&
            actor.Position.InCircle(center, ready))
            hints.GoalZones.Add(p =>
            {
                if (p.InCircle(center, radius) || !p.InCircle(center, radius + 2.5f))
                    return 0f;
                return p.InCircle(center, ready) ? 0.125f : 0.25f;
            });
    }
}

abstract class BarongRaidwide(BossModule module, AID aid, float radius, string hint) : Components.RaidwideCast(module, (uint)aid, hint)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.PrimaryActor.CastInfo is { } spell && actor.Position.InCircle(spell.LocXZ, radius))
            base.AddGlobalHints(actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, radius);
                if (targets != default)
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
            }
        }
    }
}

sealed class PyroclasticSurge(BossModule module) : BarongRaidwide(module, AID.PyroclasticSurge, 40f, "Mitigate Pyroclastic Surge!");
sealed class Encinder(BossModule module) : BarongRaidwide(module, AID.Encinder, 50f, "Mitigate Encinder!");

// Either surge can apply or refresh Burns. The instant repeat does not follow every cast.
sealed class Burns(BossModule module) : BossComponent(module)
{
    private bool Affected(Actor actor) => actor.FindStatus((uint)SID.Burns, Module.PrimaryActor.InstanceID) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Affected(actor))
            hints.Add("Cleanse Burns!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var (partySlot, member) in Raid.WithSlot())
            if (Affected(member))
                hints.ShouldCleanse.Set(partySlot);
    }
}

sealed class BlazeSpikes(BossModule module) : Components.CastHint(module, (uint)AID.BlazeSpikes, "Barong will retaliate against auto-attacks!")
{
    private bool Reflecting => Module.PrimaryActor.FindStatus(SID.BlazeSpikes, WorldState.CurrentTime) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Reflecting && actor.TargetID == Module.PrimaryActor.InstanceID)
            hints.Add("Stop auto-attacking Barong!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Reflecting && hints.FindEnemy(Module.PrimaryActor) is { } boss)
            boss.Spikes = true;
    }
}

sealed class BarongStates : StateMachineBuilder
{
    public BarongStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MarkOfTheBeast>()
            .ActivateOnEnter<BlisteringRoar>()
            .ActivateOnEnter<LavaDome>()
            .ActivateOnEnter<Burn>()
            .ActivateOnEnter<VolcanicGlow>()
            .ActivateOnEnter<VolcanicGlowAOE>()
            .ActivateOnEnter<Firespit>()
            .ActivateOnEnter<Encinder>()
            .ActivateOnEnter<PyroclasticSurge>()
            .ActivateOnEnter<Burns>()
            .ActivateOnEnter<BlazeSpikes>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1420, SortOrder = 9)]
public sealed class Barong(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override bool CheckPull() => base.CheckPull() && !PrimaryActor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
