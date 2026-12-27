namespace BossMod.Stormblood.Foray.Pyros.Graffiacane;

public enum OID : uint
{
    Boss = 0x2487, // R2.25
    Graffi = 0x258C, // R0.9
    Acane = 0x258D // R0.9
}

public enum AID : uint
{
    HeatGazeSmallCone = 13553, // Graffi/Acane->self, 3.0s
    HeatGazeDonut = 13554, // Boss->self, 3.0s
    HeatGazeLargeCone = 13556, // Boss->self, 5.0s, inflicts Confusion
    Slapstick = 13557, // Boss->self, no cast, 40y
    Tag = 13558, // Boss->player, 5.0s, applies Prey
    Knockout = 13559, // Boss->player, no cast
    HeatGazeAddDonut = 13648 // Graffi/Acane->self, 3.0s
}

public enum SID : uint
{
    Prey = 562
}

sealed class HeatGazeSmallCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeSmallCone, new AOEShapeCone(19.9f, 30f.Degrees()));
sealed class HeatGazeLargeCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeLargeCone, new AOEShapeCone(42.25f, 60f.Degrees()));
// The adds use cast type 2 but share er_sicle_1005f with the boss. Players inside 5y were spared.
sealed class HeatGazeDonut(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.HeatGazeDonut, (uint)AID.HeatGazeAddDonut], new AOEShapeDonut(5f, 10f));

sealed class Tag(BossModule module) : Components.CastHint(module, (uint)AID.Tag, "Marked player should kite the boss")
{
    private bool Chased(Actor actor)
        => Module.PrimaryActor.CastInfo is { } cast && cast.Action.ID == WatchedAction && cast.TargetID == actor.InstanceID
            || actor.FindStatus((uint)SID.Prey, Module.PrimaryActor.InstanceID) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Chased(actor))
        {
            hints.Add("Run away from the boss!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Chased(actor))
        {
            hints.AddForbiddenZone(new SDCircle(Module.PrimaryActor.Position, 10f));
        }
    }
}

sealed class Slapstick(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Slapstick, hint: "Repeated raidwide damage")
{
    private int _remaining;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Knockout)
        {
            _remaining = 8;
            Activation = WorldState.FutureTime(2d);
        }
        else if (spell.Action.ID == WatchedAction && _remaining > 0 && --_remaining > 0)
        {
            Activation = WorldState.FutureTime(1.56d);
        }
    }

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(1d))
        {
            Activation = default;
            _remaining = 0;
        }
    }
}

sealed class GraffiacaneStates : StateMachineBuilder
{
    public GraffiacaneStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HeatGazeSmallCone>()
            .ActivateOnEnter<HeatGazeLargeCone>()
            .ActivateOnEnter<HeatGazeDonut>()
            .ActivateOnEnter<Tag>()
            .ActivateOnEnter<Slapstick>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1391, SortOrder = 4)]
public sealed class Graffiacane(WorldState ws, Actor primary) : PyrosNM(ws, primary);
