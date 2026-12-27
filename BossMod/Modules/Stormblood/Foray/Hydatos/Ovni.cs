namespace BossMod.Stormblood.Foray.Hydatos.Ovni;

public enum OID : uint
{
    Boss = 0x2685, // R16.0
    UnfoundOgre = 0x26BF, // R1.3
}

public enum AID : uint
{
    AutoAttack1 = 14781, // Boss->player, no cast, single-target
    AutoAttack2 = 15228, // UnfoundOgre->player, no cast, single-target

    RockHard = 14786, // Boss->location, 3.0s cast, range 8 circle
    TorrentialTorment = 14785, // Boss->self, 5.0s cast, range 40+R 45-degree cone
    Fluorescence = 14789, // Boss->self, 3.0s cast, single-target
    PullOfTheVoid = 14782, // Boss->self, 3.0s cast, range 30 circle
    Megastorm = 14784, // Boss->self, 5.0s cast, range 5-40 donut
    IonShower = 14787, // Boss->player, 5.0s cast, single-target damage, stun and Prey
    IonStorm = 14788, // Boss->player, no cast, three range 20 circles on the marked player
    VitriolicBarrage = 14790, // Boss->self, 4.0s cast, range 25+R circle
    ConcussiveOscillation = 14783, // Boss->self, 5.0s cast, range 24 circle
    StraightPunch = 15430, // UnfoundOgre->player, no cast, single-target
    PlainPound = 15431 // UnfoundOgre->self, 3.0s cast, range 6 circle
}

public enum IconID : uint
{
    IonShower = 111 // player->self
}

public enum SID : uint
{
    DamageUp = 1766, // Boss->Boss, extra=0x1
    Prey = 562 // Boss->player, 12s
}

class PullOfTheVoid(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.PullOfTheVoid, 30f, shape: new AOEShapeCircle(30f), kind: Kind.TowardsOrigin, minDistanceBetweenHitboxes: true);
class Megastorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Megastorm, new AOEShapeDonut(5f, 40f));
class ConcussiveOscillation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ConcussiveOscillation, 24f);
class VitriolicBarrage(BossModule module) : Components.RaidwideCast(module, (uint)AID.VitriolicBarrage)
{
    // A type 5 circle includes the caster's hitbox. Party members may be elsewhere on the island.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, 25f + caster.HitboxRadius);
                if (targets != default)
                {
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
                }
            }
        }
    }
}
class RockHard(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockHard, 8);
class TorrentialTorment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TorrentialTorment, new AOEShapeCone(56f, 22.5f.Degrees()));
class Fluorescence(BossModule module) : Components.Dispel(module, (uint)SID.DamageUp, (uint)AID.Fluorescence);
class IonShower(BossModule module) : Components.GenericStackSpread(module, raidwideOnResolve: false)
{
    private const double PreyDuration = 12;
    private const double FirstStormDelay = 6.2;
    private const double StormInterval = 2.1;
    private int _remaining;
    private DateTime _expiresAt;

    // Ion Shower locks the bait in place. Only the later Ion Storm pulses hit nearby players.
    private void Track(Actor target, DateTime stunAt)
    {
        _expiresAt = stunAt.AddSeconds(PreyDuration);
        var next = stunAt.AddSeconds(FirstStormDelay);
        _remaining = 3;
        while (_remaining > 0 && next < WorldState.CurrentTime)
        {
            --_remaining;
            next = next.AddSeconds(StormInterval);
        }
        Spreads.Clear();
        if (_remaining > 0)
        {
            Spreads.Add(new(target, 20f, next));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == (uint)AID.IonShower && WorldState.Actors.Find(spell.TargetID) is { } target)
        {
            Track(target, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.IonShower && Spreads.Count == 0 && Module.PrimaryActor.CastInfo is { Action.ID: (uint)AID.IonShower } spell)
        {
            Track(WorldState.Actors.Find(targetID) ?? actor, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == (uint)AID.IonShower && !spell.EventHappened)
        {
            Spreads.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        if (spell.Action.ID == (uint)AID.IonShower && WorldState.Actors.Find(spell.MainTargetID) is { } target)
        {
            Track(target, WorldState.CurrentTime);
        }
        else if (spell.Action.ID == (uint)AID.IonStorm && Spreads.Count > 0 && spell.MainTargetID == Spreads[0].Target.InstanceID)
        {
            if (--_remaining == 0)
            {
                Spreads.Clear();
            }
            else
            {
                Spreads[0] = Spreads[0] with { Activation = WorldState.FutureTime(StormInterval) };
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        // Recover the remaining pulses when entering after the cast and icon.
        if (status.ID == (uint)SID.Prey && status.SourceID == Module.PrimaryActor.InstanceID && Spreads.Count == 0 && status.ExpireAt > WorldState.CurrentTime)
        {
            Track(actor, status.ExpireAt.AddSeconds(-PreyDuration));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && status.SourceID == Module.PrimaryActor.InstanceID && IsSpreadTarget(actor))
        {
            Spreads.Clear();
        }
    }

    public override void Update()
    {
        if (Spreads.Count > 0 && (Spreads[0].Target.IsDeadOrDestroyed || WorldState.CurrentTime >= _expiresAt))
        {
            Spreads.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsSpreadTarget(actor))
        {
            if (Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.IonShower)
            {
                hints.Add("Move away from others before the stun!");
            }
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spreads.Count == 0)
        {
            return;
        }
        var spread = Spreads[0];
        if (spread.Target != actor)
        {
            // GenericStackSpread skips avoidance for solo players, even with a non-party target.
            hints.AddForbiddenZone(new SDCircle(spread.Target.Position.Quantized(), spread.Radius + ExtraAISpreadThreshold), spread.Activation);
        }
        if (Module.PrimaryActor.CastInfo is { Action.ID: (uint)AID.IonShower, EventHappened: false } spell)
        {
            var targetSlot = Raid.FindSlot(spread.Target.InstanceID);
            if (targetSlot is >= 0 and < PartyState.MaxPartySize)
            {
                hints.AddPredictedDamage(new BitMask().WithBit(targetSlot), Module.CastFinishAt(spell), AIHints.PredictedDamageType.None);
            }
            if (spread.Target == actor)
                AddBaitGoal(actor, hints, Module.CastFinishAt(spell), spread.Radius + ExtraAISpreadThreshold);
        }
    }

    private void AddBaitGoal(Actor actor, AIHints hints, DateTime stunAt, float clearance)
    {
        // The initial hit is targeted. Before it stuns us, try to expose as few other players as possible to the three pulses.
        var origin = actor.Position;
        var reach = Math.Max(1f, 6f * ((float)(stunAt - WorldState.CurrentTime).TotalSeconds - 0.5f));
        var fate = WorldState.Client.ActiveFate;
        var center = new WPos(fate.Center);
        var radius = fate.Radius - 1f;
        List<WPos> players = [];
        foreach (var other in WorldState.Actors)
        {
            if (other != actor && other.Type == ActorType.Player && other.IsTargetable && !other.IsDeadOrDestroyed &&
                Math.Abs(other.PosRot.Y - actor.PosRot.Y) <= 12f && other.Position.InCircle(origin, reach + clearance))
                players.Add(other.Position);
        }
        if (players.Count == 0)
            return;

        // Snapshot positions for async pathfinding. Prefer sparing one more player over melee uptime, never over a dodge.
        hints.GoalZones.Add(p =>
        {
            if (!p.InCircle(origin, reach) || radius > 0 && !p.InCircle(center, radius))
                return 0f;
            var safe = 0;
            foreach (var player in players)
                if (!p.InCircle(player, clearance))
                    ++safe;
            return 2f * safe;
        });
    }
}

class PlainPound(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PlainPound, 6);

class OvniStates : StateMachineBuilder
{
    public OvniStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<PullOfTheVoid>()
            .ActivateOnEnter<Megastorm>()
            .ActivateOnEnter<ConcussiveOscillation>()
            .ActivateOnEnter<VitriolicBarrage>()
            .ActivateOnEnter<RockHard>()
            .ActivateOnEnter<TorrentialTorment>()
            .ActivateOnEnter<IonShower>()
            .ActivateOnEnter<Fluorescence>()
            .ActivateOnEnter<PlainPound>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1424, SortOrder = 11)]
public class Ovni(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override bool CheckPull() => base.CheckPull() && !PrimaryActor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.UnfoundOgre));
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
