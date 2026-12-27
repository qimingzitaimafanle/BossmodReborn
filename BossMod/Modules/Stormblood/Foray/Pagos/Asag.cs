namespace BossMod.Stormblood.Foray.Pagos.Asag;

public enum OID : uint
{
    Boss = 0x23C1 // R6.0
}

public enum AID : uint
{
    Prey = 12499, // marks the target of Bellows
    Bellows = 11702, // instant, forward knockback 25
    VoidThunderII = 11703, // player stack
    VoidThunderIIRepeat = 11760 // instant, same target
}

public enum SID : uint
{
    Prey = 562
}

sealed class Bellows(BossModule module) : Components.GenericBaitAway(module, (uint)AID.Bellows)
{
    private static readonly AOEShapeCone _shape = new(31f, 60f.Degrees());

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        switch (spell.Action.ID)
        {
            case (uint)AID.Prey:
                CurrentBaits.Clear();
                if (WorldState.Actors.Find(spell.MainTargetID) is { } target)
                {
                    CurrentBaits.Add(new(caster, target, _shape, WorldState.FutureTime(4.2d)));
                }
                break;
            case (uint)AID.Bellows:
                ++NumCasts;
                CurrentBaits.Clear();
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        // Joining mid-mechanic can miss the Prey action. Its status expires
        // about 1.3s after Bellows, so ignore the remaining post-hit duration.
        if (status.ID == (uint)SID.Prey && status.SourceID == Module.PrimaryActor.InstanceID && CurrentBaits.Count == 0)
        {
            var activation = status.ExpireAt.AddSeconds(-1.3d);
            if (activation > WorldState.FutureTime(0.2d) && activation <= WorldState.FutureTime(4.2d))
            {
                CurrentBaits.Add(new(Module.PrimaryActor, actor, _shape, activation));
            }
        }
    }

    public override void Update()
    {
        if (CurrentBaits.Count != 0 && (CurrentBaits[0].Target.IsDeadOrDestroyed || CurrentBaits[0].Activation.AddSeconds(0.5d) < WorldState.CurrentTime))
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class BellowsKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private readonly Bellows _bellows = module.FindComponent<Bellows>()!;
    private readonly Knockback[] _knockback = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_bellows.CurrentBaits.Count == 0)
        {
            return [];
        }
        var bait = _bellows.CurrentBaits[0];
        _knockback[0] = new(bait.Source.Position, 25f, bait.Activation, bait.Shape, bait.Rotation, Kind.DirForward);
        return _knockback;
    }
}

// The opener has one hit. When cast immediately after Bellows, the stack follows its
// own target (not necessarily the prey) through two more hits about two seconds apart.
sealed class VoidThunderII(BossModule module) : Components.UniformStackSpread(module, 4f, default)
{
    private DateTime _afterBellows;
    private int _repeats;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        Stacks.Clear();
        if (spell.Action.ID == (uint)AID.VoidThunderII && WorldState.Actors.Find(spell.TargetID) is { } target)
        {
            _repeats = WorldState.CurrentTime < _afterBellows ? 2 : 0;
            AddStack(target, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        if (spell.Action.ID == (uint)AID.Bellows)
        {
            _afterBellows = WorldState.FutureTime(3d);
        }
        else if (spell.Action.ID is (uint)AID.VoidThunderII or (uint)AID.VoidThunderIIRepeat && Stacks.Count != 0)
        {
            var target = Stacks[0].Target;
            Stacks.Clear();
            if (_repeats > 0)
            {
                --_repeats;
                AddStack(target, WorldState.FutureTime(2.1d));
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VoidThunderII && !spell.EventHappened)
        {
            Stacks.Clear();
        }
    }

    public override void Update()
    {
        if (Stacks.Count != 0 && (Stacks[0].Target.IsDeadOrDestroyed || Stacks[0].Activation.AddSeconds(0.5d) < WorldState.CurrentTime))
        {
            Stacks.Clear();
        }
    }
}

sealed class AsagStates : PagosStates
{
    public AsagStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Bellows>()
            .ActivateOnEnter<BellowsKnockback>()
            .ActivateOnEnter<VoidThunderII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1356, SortOrder = 8)]
public sealed class Asag(WorldState ws, Actor primary) : PagosNM(ws, primary);
