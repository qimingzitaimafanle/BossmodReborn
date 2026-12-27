namespace BossMod.Stormblood.Foray.Pyros.Leucosia;

public enum OID : uint
{
    Boss = 0x2491, // R3.6
    Helper = 0x254F
}

public enum AID : uint
{
    DebilitatingSpout = 13253, // Helper->location, 7.5s
    MorbidAdvance = 13254, // Boss->self, 4.0s, forced march forward
    MorbidRetreat = 13255, // Boss->self, 4.0s, forced march backward
    StreamOfFilth = 13256, // Helper->location, 3.0s
    EyesOfAnguish = 13257, // Boss->self, 3.5s
    Ram = 13258, // Boss->player, 4.0s
    BadWater = 13264 // Helper->player, 8.0s
}

public enum SID : uint
{
    ForcedMarch = 1257
}

sealed class DebilitatingSpout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DebilitatingSpout, Radius)
{
    public const float Radius = 8f;
}

sealed class StreamOfFilth(BossModule module) : Components.SimpleAOEs(module, (uint)AID.StreamOfFilth, 5f);
sealed class EyesOfAnguish(BossModule module) : Components.CastGaze(module, (uint)AID.EyesOfAnguish, range: 43.6f);
sealed class Ram(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Ram);
sealed class BadWater(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.BadWater, 6f);

sealed class MorbidMarch(BossModule module) : Components.GenericForcedMarch(module)
{
    private const double StatusDelay = 0.55d;
    private readonly DebilitatingSpout _spouts = module.FindComponent<DebilitatingSpout>()!;
    private DateTime _expire;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.MorbidAdvance or (uint)AID.MorbidRetreat)
        {
            var dir = spell.Action.ID == (uint)AID.MorbidAdvance ? default : 180f.Degrees();
            var activation = Module.CastFinishAt(spell, StatusDelay);
            _expire = activation.AddSeconds(1d);
            foreach (var player in Raid.WithoutSlot())
            {
                if (player.Position.InCircle(spell.LocXZ, 43.6f))
                {
                    AddForcedMovement(player, dir, 3f, activation);
                }
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && (spell.Action.ID is (uint)AID.MorbidAdvance or (uint)AID.MorbidRetreat))
        {
            ClearPredictions();
        }
    }

    public override void Update()
    {
        if (_expire != default && WorldState.CurrentTime > _expire)
        {
            ClearPredictions();
        }
    }

    private void ClearPredictions()
    {
        _expire = default;
        foreach (var s in State.Values)
        {
            s.PendingMoves.Clear();
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ForcedMarch && Raid.FindSlot(actor.InstanceID) >= 0)
        {
            var s = State.GetOrAdd(actor.InstanceID);
            s.PendingMoves.Clear();
            if (s.ForcedEnd == default)
            {
                ActivateForcedMovement(actor, status.ExpireAt);
            }
            else
            {
                s.ForcedEnd = status.ExpireAt;
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ForcedMarch && State.TryGetValue(actor.InstanceID, out var s) && s.ForcedEnd != default)
        {
            DeactivateForcedMovement(actor);
            State.Remove(actor.InstanceID);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        switch (Module.PrimaryActor.CastInfo?.Action.ID)
        {
            case (uint)AID.MorbidAdvance:
                hints.Add("Forced march forward");
                break;
            case (uint)AID.MorbidRetreat:
                hints.Add("Forced march backward");
                break;
        }
    }

    // On retreat the actor moves backward immediately, but the displayed facing takes about 0.5s to turn.
    private WPos? RetreatDestination(Actor actor)
    {
        var step = actor.LastFrameMovement;
        if (step == default || actor.FindStatus(SID.ForcedMarch) is not { Extra: 2 } status || status.ExpireAt <= WorldState.CurrentTime)
        {
            return null;
        }
        return actor.Position + step.Normalized() * (MovementSpeed * (float)(status.ExpireAt - WorldState.CurrentTime).TotalSeconds);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (RetreatDestination(pc) is not { } end)
        {
            base.DrawArenaForeground(pcSlot, pc);
            return;
        }
        Arena.ActorProjected(pc.Position, end, Angle.FromDirection(pc.LastFrameMovement), Colors.Danger);
        Arena.AddLine(pc.Position, end);
    }

    // Spouts hit during the march. Check the position at each snapshot, before the full 18y movement ends.
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (State.TryGetValue(actor.InstanceID, out var s))
        {
            pos = RetreatDestination(actor) ?? pos;
            var start = s.PendingMoves.Count > 0 ? s.PendingMoves[0].activation : WorldState.CurrentTime;
            var dir = (pos - actor.Position).Normalized();
            foreach (ref readonly var aoe in _spouts.ActiveCasters)
            {
                var travel = MovementSpeed * (float)(aoe.Activation - start).TotalSeconds;
                if (travel > 0 && aoe.Check(actor.Position + dir * Math.Min(travel, (pos - actor.Position).Length())))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!State.TryGetValue(actor.InstanceID, out var s) || s.PendingMoves.Count == 0)
        {
            return;
        }
        var move = s.PendingMoves[0];
        foreach (ref readonly var aoe in _spouts.ActiveCasters)
        {
            var travel = MovementSpeed * Math.Min(move.duration, (float)(aoe.Activation - move.activation).TotalSeconds);
            var delta = aoe.Origin - actor.Position;
            var distance = delta.Length();
            if (travel > 0 && distance > 0)
            {
                var cos = (delta.LengthSq() + travel * travel - DebilitatingSpout.Radius * DebilitatingSpout.Radius) / (2f * distance * travel);
                if (cos is > -1f and < 1f)
                {
                    hints.ForbiddenDirections.Add(((Angle.FromDirection(delta) - move.dir).Normalized(), Angle.Acos(cos), move.activation.AddSeconds(-StatusDelay)));
                }
            }
        }
    }
}

sealed class LeucosiaStates : StateMachineBuilder
{
    public LeucosiaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DebilitatingSpout>()
            .ActivateOnEnter<StreamOfFilth>()
            .ActivateOnEnter<EyesOfAnguish>()
            .ActivateOnEnter<Ram>()
            .ActivateOnEnter<BadWater>()
            .ActivateOnEnter<MorbidMarch>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1388, SortOrder = 1)]
public sealed class Leucosia(WorldState ws, Actor primary) : PyrosNM(ws, primary);
