namespace BossMod.Stormblood.Foray.Hydatos.Ceto;

public enum OID : uint
{
    Boss = 0x2765, // R5.0
    FaithlessGuard = 0x2767, // R2.0
    LifelessSlave1 = 0x2766, // R2.7
    LifelessSlave2 = 0x2785, // R2.7
    LifelessSlave3 = 0x2784, // R2.7
    HydatosDelphyne = 0x26C5, // R1.2
    DarkGargoyle = 0x26C6, // R2.3-4.14
    Helper = 0x2783
}

public enum AID : uint
{
    AutoAttack1 = 15496, // Boss->player, no cast, single-target
    AutoAttack2 = 15234, // HydatosDelphyne->player, no cast, single-target
    AutoAttack3 = 15235, // DarkGargoyle->player, no cast, single-target

    BuffSlaves = 16171, // Boss->self, no cast, range 50 circle, applies Magic Infusion buff to slaves
    SickleStrike = 15466, // Boss->player, 3.5s cast, single-target
    PetrifactionBoss = 15469, // Boss->self, 4.0s cast, range 50 circle
    AbyssalReaper = 15468, // Boss->self, 4.0s cast, range 18 circle
    PetrifactionAdds = 15475, // LifelessSlave1/LifelessSlave2/LifelessSlave3->self, 4.0s cast, range 50 circle
    CircleOfFlames = 15472, // FaithlessGuard->location, 3.0s cast, range 5 circle
    TailSlap = 15471, // FaithlessGuard->self, 3.0s cast, range 12 120-degree cone
    PetrattractionVisual = 15473, // FaithlessGuard->Helper, 3.0s cast, single-target
    Petrattraction = 15476, // Helper->self, no cast, range 50 circle, pull 50, between hitboxes
    GrimFate = 15451, // DarkGargoyle->self, 3.0s cast, range 8 120-degree cone
    Desolation = 15453, // DarkGargoyle->self, 3.0s cast, range 12 width 8 rect

    CircleBlade1 = 15470, // FaithlessGuard->self, 3.0s cast, range 7 circle
    CircleBlade2 = 15448, // HydatosDelphyne->self, 3.0s cast, range 7 circle
    FireToss = 15449, // HydatosDelphyne->player, 3.0s cast, range 5 circle around target
}

public enum SID : uint { StoneCurse = 1417 }
sealed class SickleStrike(BossModule module) : Components.SingleTargetCast(module, (uint)AID.SickleStrike);
sealed class Petrifaction(BossModule module) : Components.CastGazes(module, [(uint)AID.PetrifactionBoss, (uint)AID.PetrifactionAdds], range: 50f)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (actor.FindStatus(SID.StoneCurse, WorldState.CurrentTime) != null)
        {
            hints.Add("Stone Curse! Any damage is lethal!");
            return;
        }
        var boss = Module.PrimaryActor;
        if (actor.TargetID != boss.InstanceID || boss.IsDeadOrDestroyed)
            return;
        foreach (ref readonly var eye in ActiveEyes(slot, actor))
            if (eye.ActorID != boss.InstanceID && eye.Activation <= WorldState.FutureTime(1d) &&
                eye.Position.InCircleCone(actor.Position, eye.Range, actor.DirectionTo(boss), 45f.Degrees()))
            {
                hints.Add("Hold attacks on Ceto until the gaze resolves!");
                break;
            }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var eyes = ActiveEyes(slot, actor);
        var boss = Module.PrimaryActor;
        if (!EnableHints || eyes.Length != 3 || actor.Role is not (Role.Tank or Role.Melee) || !actor.InCombat || actor.IsDeadOrDestroyed ||
            actor.TargetID != boss.InstanceID || boss.TargetID == actor.InstanceID || !boss.IsTargetable || boss.IsDeadOrDestroyed ||
            actor.DistanceToHitbox(boss) > 3f || actor.CastInfo != null || actor.FindStatus(SID.StoneCurse, WorldState.CurrentTime) != null)
            return;

        var first = eyes[0].Activation;
        foreach (ref readonly var eye in eyes)
        {
            if (eye.ActorID == boss.InstanceID || !actor.Position.InCircle(eye.Position, eye.Range))
                return;
            if (eye.Activation < first)
                first = eye.Activation;
        }
        // An attack can turn the player back towards Ceto. Prefer a melee position reachable before the final facing lock.
        var reach = WorldState.Client.MoveSpeed * ((float)(first - WorldState.CurrentTime).TotalSeconds - 0.5f);
        if (reach <= 0 || CanFaceCeto(actor.Position, boss.Position, eyes))
            return;

        var origin = actor.Position;
        var target = boss.Position;
        var melee = boss.HitboxRadius + 3f;
        var sources = eyes.ToArray();
        hints.GoalZones.Add(p => p.InCircle(origin, reach) && p.InCircle(target, melee) && !p.InCircle(target, 1.5f) &&
            CanFaceCeto(p, target, sources) ? 0.25f : 0f);
    }

    // Give attacks five degrees of slack when scoring positions. The gaze itself still uses 45 degrees.
    private static bool CanFaceCeto(WPos pos, WPos target, ReadOnlySpan<Eye> eyes)
    {
        var facing = (target - pos).Normalized();
        foreach (ref readonly var eye in eyes)
            if (eye.Position.InCircleCone(pos, eye.Range, facing, 50f.Degrees()))
                return false;
        return true;
    }
}
sealed class AbyssalReaper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalReaper, 18f);
sealed class CircleOfFlames(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CircleOfFlames, 5f);
sealed class TailSlap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSlap, new AOEShapeCone(12f, 60f.Degrees()));
sealed class GrimFate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrimFate, new AOEShapeCone(8f, 60f.Degrees()));
sealed class Desolation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Desolation, new AOEShapeRect(12f, 4f));

sealed class Petrattraction(BossModule module) : Components.GenericKnockback(module)
{
    private readonly record struct Pull(Actor Guard, Actor Helper, DateTime Activation, bool Confirmed);
    private static readonly AOEShapeCircle Circle = new(50f);
    private readonly List<Pull> _pending = [];
    private readonly List<Knockback> _sources = [];
    private readonly List<(Actor Source, ActorCastInfo Cast, Actor Target, DateTime Expiry)> _overlaps = [];

    private bool Valid(Pull pull) => !pull.Helper.IsDeadOrDestroyed && (pull.Confirmed || !pull.Guard.IsDeadOrDestroyed) &&
        WorldState.CurrentTime <= pull.Activation.AddSeconds(0.6);

    // A jump already in progress can complete after Ceto dies. The FATE can end between the jump and the pull.
    internal bool HasFinalPull(bool leftFate)
    {
        if (Raid.Player() is not { IsDeadOrDestroyed: false } player)
            return false;
        foreach (var pull in _pending)
            if ((!leftFate || pull.Confirmed) && Valid(pull) && pull.Helper.Position.InCircle(player.Position, 50f))
                return true;
        foreach (var (source, cast, target, expiry) in _overlaps)
            if (WorldState.CurrentTime < expiry && !source.IsDeadOrDestroyed && source.CastInfo == cast && !cast.EventHappened &&
                !target.IsDeadOrDestroyed && target.Position.InCircle(player.Position, 30f))
                return true;
        return false;
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _sources.Clear();
        foreach (var pull in _pending)
        {
            var helper = pull.Helper;
            _sources.Add(new(helper.Position, 50f, pull.Activation, Circle, kind: Kind.TowardsOrigin,
                minDistance: actor.HitboxRadius + helper.HitboxRadius, actorID: helper.InstanceID));
        }
        if (_sources.Count > 1)
            SortHelpers.SortKnockbacksByActivation(_sources);
        return CollectionsMarshal.AsSpan(_sources);
    }

    // The guard jumps to the helper. Only the helper pulls, about a second after the jump.
    private void Track(Actor guard, ulong targetID, DateTime activation, bool confirmed)
    {
        if (guard.OID != (uint)OID.FaithlessGuard || WorldState.Actors.Find(targetID) is not { OID: (uint)OID.Helper } helper)
            return;
        if (((Ceto)Module).BossDead && (!confirmed || !_pending.Exists(p => p.Guard == guard && p.Helper == helper && !p.Confirmed && Valid(p))))
            return;
        _pending.RemoveAll(p => p.Helper == helper || p.Guard == guard && !p.Confirmed);
        _pending.Add(new(guard, helper, activation, confirmed));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.PetrattractionVisual)
            Track(caster, spell.TargetID, Module.CastFinishAt(spell, 1d), false);
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.PetrattractionVisual && !spell.EventHappened)
            _pending.RemoveAll(p => p.Guard == caster && !p.Confirmed);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.PetrattractionVisual)
        {
            Track(caster, spell.MainTargetID, WorldState.FutureTime(0.9d), true);
            return;
        }
        if (spell.Action.ID != (uint)AID.Petrattraction)
            return;

        var resolved = _pending.RemoveAll(p => p.Helper == caster);
        if (resolved == 0 || !((Ceto)Module).BossDead || Raid.Player() is not { } player || !caster.Position.InCircle(player.Position, 50f))
            return;

        // Carry only the individual Fire Toss casts that overlap this pull. A new cast cannot extend the encounter.
        foreach (var source in Module.Enemies((uint)OID.HydatosDelphyne))
            if (source.CastInfo is { Action.ID: (uint)AID.FireToss, EventHappened: false } cast &&
                WorldState.Actors.Find(cast.TargetID) is { } target && target.Position.InCircle(player.Position, 30f))
                _overlaps.Add((source, cast, target, Module.CastFinishAt(cast, 0.5d)));
    }

    public override void Update()
    {
        if (_pending.Count > 0)
            _pending.RemoveAll(p => !Valid(p));
    }
}

sealed class CircleBlade(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.CircleBlade1, (uint)AID.CircleBlade2], 7f);

sealed class FireToss(BossModule module) : Components.BaitAwayCast(module, (uint)AID.FireToss, 5f)
{
    private DateTime _spreadUntil;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Petrattraction && caster.OID == (uint)OID.Helper)
            _spreadUntil = WorldState.FutureTime(3d);
    }

    public override void Update()
    {
        if (CurrentBaits.Count > 0)
            CurrentBaits.RemoveAll(b => b.Source.IsDeadOrDestroyed || b.Target.IsDeadOrDestroyed ||
                WorldState.CurrentTime > b.Activation.AddSeconds(0.5));
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (WorldState.CurrentTime >= _spreadUntil || CurrentBaits.Count == 0)
            return;

        // Targets can cross the group after the pull. Prefer extra space without enlarging the danger circle.
        List<WPos>? centers = null;
        foreach (var bait in ActiveBaits)
            if (bait.Target != actor)
                (centers ??= []).Add(bait.Target.Position);
        if (centers != null)
            hints.GoalZones.Add(p =>
            {
                foreach (var center in centers)
                    if (p.InCircle(center, 10f))
                        return -0.5f;
                return 0f;
            });
    }
}

sealed class CetoStates : StateMachineBuilder
{
    public CetoStates(Ceto module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SickleStrike>()
            .ActivateOnEnter<Petrifaction>()
            .ActivateOnEnter<AbyssalReaper>()
            .ActivateOnEnter<CircleOfFlames>()
            .ActivateOnEnter<TailSlap>()
            .ActivateOnEnter<Petrattraction>()
            .ActivateOnEnter<CircleBlade>()
            .ActivateOnEnter<GrimFate>()
            .ActivateOnEnter<Desolation>()
            .ActivateOnEnter<FireToss>()
            .Raw.Update = () => module.BossDead && !module.FinalCasts;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1421, SortOrder = 9)]
public sealed class Ceto(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    private static readonly uint[] trash = [(uint)OID.FaithlessGuard, (uint)OID.HydatosDelphyne, (uint)OID.DarkGargoyle];
    private DateTime _tailUntil;

    internal bool BossDead => PrimaryActor.IsDeadOrDestroyed || PrimaryActor.HPMP.CurHP == 0;

    // Ordinary casts get one cast window. A pending pull and its overlapping baits have their own deadlines.
    internal bool FinalCasts
    {
        get
        {
            var fate = WorldState.Client.ActiveFate.ID;
            if (fate != 0 && fate != Info?.NameID)
                return false;
            if (FindComponent<Petrattraction>()?.HasFinalPull(fate == 0) == true)
                return true;
            if (fate == 0 || WorldState.CurrentTime >= _tailUntil)
                return false;
            foreach (var oid in trash)
                foreach (var add in Enemies(oid))
                {
                    if (add.IsDeadOrDestroyed || add.CastInfo is not { EventHappened: false } cast)
                        continue;
                    var center = (AID)cast.Action.ID switch
                    {
                        AID.FireToss => WorldState.Actors.Find(cast.TargetID)?.Position ?? cast.LocXZ,
                        AID.CircleOfFlames => cast.LocXZ,
                        AID.CircleBlade1 or AID.CircleBlade2 or AID.TailSlap or AID.GrimFate or AID.Desolation => add.Position,
                        _ => (WPos?)null
                    };
                    if (center is { } pos && pos.InCircle(Arena.Center, 30f))
                        return true;
                }
            return false;
        }
    }

    protected override bool CheckPull() => base.CheckPull() && !BossDead && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => BossDead ? !FinalCasts : WorldState.Client.ActiveFate.ID != Info?.NameID || base.CheckReset();

    protected override void UpdateModule()
    {
        base.UpdateModule();
        if (!BossDead)
            _tailUntil = WorldState.FutureTime(3.5d);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, trash);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Priority is >= 0 or AIHints.Enemy.PriorityUndesirable)
            {
                if (e.Actor == PrimaryActor && !BossDead)
                    e.Priority = 1;
                else if (e.Actor.OID == (uint)OID.FaithlessGuard)
                    e.Priority = AIHints.Enemy.PriorityPointless;
            }
        }
    }
}
