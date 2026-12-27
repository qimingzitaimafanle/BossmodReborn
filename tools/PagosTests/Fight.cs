using BossMod;
using BossMod.Components;
using static BossMod.Components.GenericAOEs;

// A separate instance consumes the original actor callbacks even for distant
// encounters. No client operations are injected and this instance is never
// registered with the manager. It cannot count as an in-game activation.
sealed class Fight(uint fate) : IDisposable
{
    public int Entered, Active, Casts, Effects, Autos, Visuals, Untelegraphed, Icons, Statuses, Tethers, Hits, Checks;
    public int NoTarget, NoSignal;
    public int NoProbe => _noProbe + _pending.Count;
    public readonly HashSet<string> Review = [];
    private readonly Type? _actions = BossModuleRegistry.RegisteredModules.Values
        .FirstOrDefault(m => m.GroupID == 581 && m.NameID == fate && m.GroupType == BossModuleInfo.GroupType.EurekaNM)?.ActionIDType;
    private readonly List<Actor> _bosses = [];
    private readonly Dictionary<(ulong, uint), DateTime> _events = [];
    private readonly Dictionary<ulong, (uint ID, DateTime Finish)> _casting = [];
    private readonly Dictionary<Actor, ActorCastInfo> _pending = [];
    private readonly Dictionary<ulong, HashSet<ulong>> _pulled = [];
    private readonly HashSet<Actor> _buffChanges = [];
    private BossModule? _probe;
    private DateTime _timeline;
    private ulong _prey;
    private int _icefalls, _noProbe;

    public void Dispose() => _probe?.Dispose();

    public void Register(Actor actor, WorldState ws)
    {
        if (actor.OID == 0x236B)
            ++_icefalls;
        if (BossModuleRegistry.FindByOID(actor.OID) is not { GroupID: 581, GroupType: BossModuleInfo.GroupType.EurekaNM } info)
            return;
        if (info.NameID != fate)
            Review.Add($"oid-{actor.OID}");
        _bosses.Add(actor);
        SelectBoss(ws);
    }

    private void SelectBoss(WorldState ws)
    {
        if (_probe?.PrimaryActor is { IsDeadOrDestroyed: false })
            return;
        _probe?.Dispose();
        _probe = null;
        _bosses.RemoveAll(static b => b.IsDeadOrDestroyed);
        if (_bosses.Count == 0)
            return;
        _probe = BossModuleRegistry.CreateModuleForActor(ws, _bosses[0])!;
        _probe.Error.Subscribe((_, _, _) => Review.Add("component-error"));
        _probe.StateMachine.Start(ws.CurrentTime);
    }

    public void Update(Actor pc)
    {
        if (_probe?.PrimaryActor.IsDeadOrDestroyed == true)
            SelectBoss(_probe.WorldState);
        _probe?.Update();
        // An initial snapshot may enumerate the helpers before the boss and
        // party. Check those casts once initialization has replayed them.
        if (_probe != null && _pending.Count != 0)
        {
            foreach (var (caster, spell) in _pending)
            {
                if (caster.CastInfo == spell && !caster.IsDestroyed)
                    CheckCast(caster, spell, pc);
                else
                    ++_noProbe;
            }
            _pending.Clear();
        }
        if (_buffChanges.Count != 0)
        {
            foreach (var actor in _buffChanges)
            {
                if (_probe == null || actor.IsDeadOrDestroyed)
                {
                    ++_noProbe;
                    continue;
                }
                // Use the field's own position to test its local hint even if
                // the recorder was outside the area of effect.
                var (id, hint) = actor.OID == 9161 ? (1580u, "Thin Ice") : (1594u, "Faster attacks");
                var active = actor.FindStatus(id)?.ExpireAt > _probe.WorldState.CurrentTime;
                if (id != 1594 || actor.CastInfo?.Action.ID != 11629)
                    Check(_probe.CalculateGlobalHints(actor).Any(s => s.StartsWith(hint, StringComparison.Ordinal)) == active, id, "buff");
            }
            _buffChanges.Clear();
        }
    }

    private void Check(bool ok, uint id, string what)
    {
        ++Checks;
        if (!ok)
            Review.Add($"{id}-{what}");
    }

    private bool Recent(Actor caster, uint id, double seconds)
        => _events.TryGetValue((caster.InstanceID, id), out var time) && _probe!.WorldState.CurrentTime <= time.AddSeconds(seconds);

    private IEnumerable<AOEInstance> Zones(Actor pc) => _probe!.Components.OfType<GenericAOEs>().SelectMany(c => c.ActiveAOEs(0, pc).ToArray());
    private IEnumerable<GenericKnockback.Knockback> Displacements(Actor pc)
        => _probe!.Components.OfType<GenericKnockback>().SelectMany(c => c.ActiveKnockbacks(0, pc).ToArray());
    private static bool Near(DateTime a, DateTime b, double tolerance = 0.25) => Math.Abs((a - b).TotalSeconds) < tolerance;

    public void Status(uint id)
    {
        ++Statuses;
        // Only the recorded source's FATE can attribute a status to this fight.
        // Leave newly observed combinations for review, including add effects.
        if (id != 1965 && (fate, id) is not ((1351, 3479) or (1353, 1511) or (1355, 3 or 149 or 1509)
            or (1356, 562) or (1357, 3479) or (1358, 18 or 56 or 64) or (1360, 149 or 486 or 1594 or 1595)
            or (1361, 1582) or (1365, 18 or 149 or 1580) or (1366, 17 or 562) or (1369, 9 or 149)))
            Review.Add($"status-{id}");
    }

    public void Before(Actor caster, WorldState.Operation op, WorldState ws)
    {
        if (op is ActorState.OpStatus status && caster.OID is 9123 or 9161 &&
            (status.Value.ID is 1580 or 1594 || caster.Statuses[status.Index].ID is 1580 or 1594))
            _buffChanges.Add(caster);
        if (op is ActorState.OpTether { Value.ID: > 0 } tether)
        {
            ++Tethers;
            if (ws.Actors.Find(tether.Value.Target) is { } target)
                Check(caster.OID == 9157 && tether.Value.ID == 1 && target.OID == 9155, tether.Value.ID, "tether");
            else
                ++NoTarget;
        }
        if (op is ActorState.OpPlayActionTimelineEvent { ActionTimelineID: 1222 } && caster == _probe?.PrimaryActor)
            _timeline = ws.CurrentTime;

        if (op is ActorState.OpCastInfo { Value: { } next } && next.IsSpell())
        {
            ++Casts;
            var id = next.Action.ID;
            if (_actions == null || !Enum.IsDefined(_actions, id))
                Review.Add($"cast-{id}");
            if (id == 11676 && _probe != null && Recent(caster, 11675, 3) && ws.Party.Player() is { } player)
                Check(_probe.CalculateGlobalHints(player).Any(s => s.Contains("Snowcap")), id, "jump");
            // Compare against the prediction before the real cast replaces it.
            var precursor = id switch { 11801 => 11804u, 11803 => 11802u, _ => 0u };
            if (_probe != null && precursor != 0 && Recent(caster, precursor, 3) && ws.Party.Player() is { } pc)
            {
                var aoes = Zones(pc).Where(a => a.ActorID == caster.InstanceID).ToArray();
                Check(aoes.Length == 1 && (aoes[0].Origin - next.LocXZ).Length() < 0.3f
                    && Math.Abs((aoes[0].Rotation - next.Rotation).Normalized().Rad) < 0.02f
                    && Near(aoes[0].Activation, _probe.CastFinishAt(next), 0.4), id, "prediction");
            }
        }

        if (op is not ActorState.OpCastEvent { Value: var effect } || !effect.IsSpell())
            return;
        ++Effects;
        var aid = effect.Action.ID;
        switch (aid)
        {
            // Basic attacks are separate actions per enemy, including the adds.
            case 11561 or 11562 or 11567 or 11575 or 11580 or 11581 or 11589 or 11600 or 11606 or 11616 or 11617
                or 11649 or 11659 or 11673 or 11674 or 11682 or 11699 or 11716 or 11717 or 11799 or 11859 or 11860 or 11916 or 11917:
                ++Autos;
                return;
            case 4731 or 11586 or 11727 or 11813: // despawn, model state or relocation
                ++Visuals;
                return;
            case 11591 or 11700: // Inhale and Body Blow have no reliable lead-in
                ++Untelegraphed;
                return;
        }
        if (_actions == null || !Enum.IsDefined(_actions, aid))
            Review.Add($"effect-{aid}");
        if (_probe != null && ws.Party.Player() is { } recorder)
            CheckEffect(caster, effect, recorder, ws);
        else
            ++_noProbe;
        _events[(caster.InstanceID, aid)] = ws.CurrentTime;
    }

    private void CheckEffect(Actor caster, ActorCastEvent spell, Actor pc, WorldState ws)
    {
        var id = spell.Action.ID;
        var now = ws.CurrentTime;
        if (_casting.TryGetValue(caster.InstanceID, out var cast) && cast.ID == id)
        {
            Check(Near(cast.Finish, now), id, "timing");
            foreach (var zone in Zones(pc).Where(a => a.ActorID == caster.InstanceID && Near(a.Activation, cast.Finish, 0.01)))
                CheckHits(spell, zone, ws);
        }
        if (id is 11568 or 11574)
        {
            foreach (var zone in Zones(pc).Where(a => a.Shape is AOEShapeCircle { Radius: 19.8f or 20.8f } && Near(a.Activation, now)))
                CheckHits(spell, zone, ws);
        }
        if (id is 11668 or 11703 or 11760 && _probe!.FindComponent<GenericStackSpread>()?.Stacks is [var stack])
            CheckHits(spell, new(new AOEShapeCircle(stack.Radius), stack.Target.Position), ws);
        switch (id)
        {
            case 11568:
                _icefalls = 0;
                if (now <= _timeline.AddSeconds(1.5))
                    Check(Zones(pc).Any(a => a.Shape is AOEShapeCircle { Radius: 19.8f } && Near(a.Activation, now)), id, "groan");
                else
                    ++NoSignal;
                break;
            case 11574:
                if (Recent(caster, 11568, 3) && _icefalls >= 5)
                    Check(Displacements(pc).Any(k => k.Kind == GenericKnockback.Kind.TowardsOrigin
                        && k.Shape is AOEShapeCircle { Radius: 20.8f } && Near(k.Activation, now)), id, "pull");
                else
                    ++NoSignal;
                break;
            case 11577:
                if (ws.Actors.Find(caster.TargetID) == null)
                    ++NoTarget;
                else if (Recent(caster, 11576, 5) || Recent(caster, 11578, 7))
                {
                    var cleave = _probe!.FindComponent<Cleave>();
                    Check(cleave?.OriginsAndTargets().Any(c => c.origin == caster
                        && Math.Abs((c.angle - spell.Rotation).Normalized().Rad) < 0.1f) == true, id, "cleave");
                    if (cleave != null)
                        CheckHits(spell, new(cleave.Shape, caster.Position, caster.Rotation), ws);
                }
                else
                    ++NoSignal;
                break;
            case 11619:
                _pulled[caster.InstanceID] = spell.Targets.Select(t => t.ID).ToHashSet();
                Check(Displacements(pc).Any(k => k.Kind == GenericKnockback.Kind.TowardsOrigin
                    && k.Shape is AOEShapeCircle { Radius: 5 } && k.Distance == 30 && Near(k.Activation, now)
                    && (k.Origin - caster.Position).Length() < 0.6f), id, "pull");
                break;
            case 11620 when Recent(caster, 11619, 2):
                Check(Zones(pc).Any(a => a.ActorID == caster.InstanceID && a.Shape is AOEShapeCircle { Radius: 2f }
                    && Near(a.Activation, now) && (a.Origin - caster.Position).Length() < 0.6f), id, "bubble");
                if (_pulled.Remove(caster.InstanceID, out var pulled) && pulled.Count > 0)
                    Check(spell.Targets.Any(t => pulled.Contains(t.ID)), id, "follow-up-target");
                break;
            case 11661:
                var fire = Zones(pc).FirstOrDefault(a => a.Shape is AOEShapeCircle { Radius: 5f } && a.Origin == caster.Position);
                Check(fire.Shape != null, id, "persistent");
                if (fire.Shape != null)
                    CheckHits(spell, fire, ws);
                break;
            case 12499:
                _prey = spell.MainTargetID;
                break;
            case 11702 when Recent(caster, 12499, 5):
                if (ws.Actors.Find(_prey) is { IsDeadOrDestroyed: false })
                {
                    var baits = _probe!.FindComponent<GenericBaitAway>()?.CurrentBaits;
                    Check(baits is [var bait]
                        && Near(bait.Activation, now) && bait.Target.InstanceID == _prey && spell.Targets.Any(t => t.ID == _prey)
                        && Displacements(pc).Any(k => k.Distance == 25f && k.Kind == GenericKnockback.Kind.DirForward), id, "prey");
                    if (baits is [var cone])
                        CheckHits(spell, new(cone.Shape, cone.Source.Position, cone.Rotation), ws);
                }
                else
                    ++NoTarget;
                break;
            case 11730 when Recent(_probe!.PrimaryActor, 11729, 1):
                Check(Displacements(pc).Any(k => k.Distance == 6f && Near(k.Activation, now)
                    && (k.Origin - spell.TargetXZ).Length() < 0.4f), id, "advent");
                break;
            case 11760 when Recent(caster, 11703, 5):
                if (ws.Actors.Find(spell.MainTargetID) != null)
                    Check(_probe!.FindComponent<GenericStackSpread>()?.Stacks.Any(s => s.Target.InstanceID == spell.MainTargetID
                        && Near(s.Activation, now)) == true, id, "repeat");
                else
                    ++NoTarget;
                break;
            case 11620 or 11702 or 11730 or 11760:
                ++NoSignal;
                break;
        }
    }

    private void CheckHits(ActorCastEvent effect, AOEInstance zone, WorldState ws)
    {
        var distance = zone.Shape.Distance(zone.Origin, zone.Rotation);
        foreach (var target in effect.Targets)
        {
            if (ws.Actors.Find(target.ID) is not { Type: ActorType.Player } actor)
                continue;
            foreach (var fx in target.Effects.ValidEffects())
            {
                if (fx.Type is not (ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage))
                    continue;
                ++Hits;
                Check(distance.Distance(actor.Position) <= 0.3f, effect.Action.ID, "hit-outside");
                break;
            }
        }
    }

    public void AfterCast(Actor caster, Actor? pc)
    {
        if (_pending.Remove(caster))
            ++_noProbe;
        var spell = caster.CastInfo;
        if (pc == null || _probe == null || _probe.PrimaryActor.IsDeadOrDestroyed)
        {
            if (spell?.IsSpell() == true)
                _pending[caster] = spell;
            _casting.Remove(caster.InstanceID);
            return;
        }
        if (_casting.Remove(caster.InstanceID, out var old))
            Check(!Zones(pc).Any(a => a.ActorID == caster.InstanceID && Near(a.Activation, old.Finish, 0.01)), old.ID, "stale");
        if (spell?.IsSpell() == true)
            CheckCast(caster, spell, pc);
    }

    private void CheckCast(Actor caster, ActorCastInfo spell, Actor pc)
    {
        var id = spell.Action.ID;
        var finish = _probe!.CastFinishAt(spell);
        _casting[caster.InstanceID] = (id, finish);
        if (spell.Interruptible)
            Check(_probe.Components.OfType<CastInterruptHint>().Any(h => h.Casters.Contains(caster)), id, "interrupt");
        if (id is 11573 or 11802 or 11912)
        {
            var kind = id == 11802 ? GenericKnockback.Kind.TowardsOrigin : GenericKnockback.Kind.AwayFromOrigin;
            Check(Displacements(pc).Any(k => k.Kind == kind && k.Distance == (id == 11802 ? 40 : 10)
                && Near(k.Activation, finish) && (k.Origin - spell.LocXZ).Length() < 0.02f), id, "displacement");
        }
        switch (id)
        {
            case 11570 or 11663 or 11667 or 12499: // visual or mark, no damaging cast circle
                Check(!Zones(pc).Any(a => a.ActorID == caster.InstanceID && a.Activation != default), id, "visual");
                break;
            case 11563 or 11668 or 11703:
                if (_probe.WorldState.Actors.Find(spell.TargetID) == null)
                {
                    ++NoTarget;
                    break;
                }
                var stacks = _probe.FindComponent<GenericStackSpread>();
                Check(stacks != null && (id == 11563 ? stacks.Spreads.Any(s => s.Target.InstanceID == spell.TargetID && Near(s.Activation, finish))
                    : stacks.Stacks.Any(s => s.Target.InstanceID == spell.TargetID && Near(s.Activation, finish))), id, "marker");
                break;
            case 11671:
                Check(_probe.FindComponent<GenericGaze>()?.ActiveEyes(0, pc).Length == 1, id, "gaze");
                break;
            case 11729:
                Check(Displacements(pc).Any(k => k.Distance == 6f && Near(k.Activation, finish.AddSeconds(0.6))), id, "knockback");
                break;
            case 11665 or 11914:
                if (_probe.WorldState.Actors.Find(spell.TargetID) is { } target)
                {
                    var hints = new BossComponent.TextHints();
                    foreach (var hint in _probe.Components.OfType<CastHint>().Where(h => h.Casters.Contains(caster)))
                        hint.AddHints(0, target, hints);
                    Check(hints.Any(h => h.Item1.Contains("on you")), id, "personal");
                }
                else
                    ++NoTarget;
                break;
            case 11565 or 11573 or 11592 or 11601 or 11603 or 11607 or 11609 or 11618 or 11622 or 11627 or 11629
                or 11652 or 11669 or 11690 or 11692 or 11720 or 11726 or 11728 or 11800 or 11804 or 11808 or 11809 or 11812:
                Check(_probe.Components.OfType<CastHint>().Any(h => h.Casters.Contains(caster)), id, "missing");
                break;
            default:
                // An interrupt hint alone cannot stand in for the add's damaging AOE.
                var matches = Zones(pc).Where(a => a.ActorID == caster.InstanceID && a.Activation != default).ToArray();
                Check(matches.Length == 1 && Near(matches[0].Activation, finish, 0.02)
                    && (matches[0].Origin - spell.LocXZ).Length() < 0.02f
                    && Math.Abs((matches[0].Rotation - spell.Rotation).Normalized().Rad) < 0.01f, id, "geometry");
                break;
        }
    }
}
