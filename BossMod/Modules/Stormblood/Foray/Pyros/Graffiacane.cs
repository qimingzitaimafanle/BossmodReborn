namespace BossMod.Stormblood.Foray.Pyros.Graffiacane;

public enum OID : uint
{
    Boss = 0x2487, // R2.25
    Graffi = 0x258C, // R0.9
    Acane = 0x258D, // R0.9
    Valking = 0x24E8 // R0.5, nearby non-FATE enemies
}

public enum AID : uint
{
    HeatGazeSmallCone = 13553, // Graffi/Acane->self, 3.0s
    HeatGazeDonut = 13554, // Boss->self, 3.0s
    HeatGazeLargeCone = 13556, // Boss->self, 5.0s, inflicts Confusion
    Slapstick = 13557, // Boss->self, no cast, 40y
    Tag = 13558, // Boss->player, 5.0s, applies Prey
    Knockout = 13559, // Boss->player, no cast
    HeatGazeAddDonut = 13648, // Graffi/Acane->self, 3.0s
    RagingAxe = 13796 // Valking->self, 3.0s or 3.6s, 4+R 90-degree cone
}

public enum SID : uint
{
    Prey = 562
}

sealed class HeatGazeSmallCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeSmallCone, new AOEShapeCone(19.9f, 30f.Degrees()));
sealed class HeatGazeLargeCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeLargeCone, new AOEShapeCone(42.25f, 60f.Degrees()));
// The adds use cast type 2 but share er_sicle_1005f with the boss. Players inside 5y were spared.
sealed class HeatGazeDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeDonut, new AOEShapeDonut(5f, 10f));
sealed class HeatGazeAddDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatGazeAddDonut, new AOEShapeDonut(5f, 10f));

// SimpleAOEs uses the cast location. A moving Valking can still be over 2y from it at cast start.
sealed class RagingAxe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RagingAxe, new AOEShapeCone(4.5f, 45f.Degrees()))
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster is { OID: (uint)OID.Valking, FateID: 0, IsDead: false } && !spell.EventHappened)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

sealed class Valkings(BossModule module) : BossComponent(module)
{
    // Reprisal and the paladin's point-blank attacks reach 5y from the player to the enemy hitbox.
    private const float SplashRange = 5f;

    private bool FightingHere(Actor actor) => actor.InCombat && !actor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Module.Info?.NameID;
    private static bool Nearby(Actor mob, Actor actor) => mob.FateID == 0 && mob.IsTargetable && !mob.IsAlly && !mob.IsDeadOrDestroyed
        && !mob.PendingDead && Math.Abs(mob.PosRot.Y - actor.PosRot.Y) <= 12f && mob.Position.InCircle(actor.Position, 20f);

    // A Valking already fighting another group can still be clipped by our attacks.
    private bool Unengaged(Actor mob) => !mob.AggroPlayer && Raid.FindSlot(mob.TargetID) < 0;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!FightingHere(actor))
        {
            return;
        }

        var dodging = hints.ForbiddenZones.Exists(z => z.shapeDistance.Contains(actor.Position));
        foreach (var mob in Module.Enemies((uint)OID.Valking))
        {
            if (Nearby(mob, actor) && Unengaged(mob))
            {
                // Prefer clear landing spots without removing any escape route. Use a snapshot for async pathfinding.
                hints.GoalZones.Add(AIHints.GoalSingleTarget(mob.Position, SplashRange + mob.HitboxRadius, -0.5f));
                if (dodging)
                {
                    // One pull was first observed at 9.7y. This is a tie-breaker, not a detection radius.
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(mob.Position, 10f, -0.1f));
                }
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!FightingHere(actor))
        {
            return;
        }

        var attacking = 0;
        var splash = false;
        foreach (var mob in Module.Enemies((uint)OID.Valking))
        {
            if (Nearby(mob, actor))
            {
                if (mob.InCombat && mob.TargetID == actor.InstanceID)
                {
                    ++attacking;
                }
                else if (Unengaged(mob) && AIHints.TargetInAOECircle(mob, actor.Position, SplashRange))
                {
                    splash = true;
                }
            }
        }
        if (splash)
        {
            hints.Add("Avoid hitting nearby Valkings with AOEs!");
        }
        if (attacking > 0)
        {
            hints.Add($"Valkings targeting you: {attacking} - mitigate!");
        }
    }
}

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
            .ActivateOnEnter<HeatGazeAddDonut>()
            .ActivateOnEnter<Tag>()
            .ActivateOnEnter<Slapstick>()
            .ActivateOnEnter<RagingAxe>()
            .ActivateOnEnter<Valkings>();

        // Graffi and Acane can finish their casts after Graffiacane dies. Rebuild only the
        // outstanding hazards, then immediately return control to generic avoidance.
        SimplePhase(1u, id => SimpleState(id, 3f, "Heat Gaze"), "Lingering Heat Gaze")
            .ActivateOnEnter<HeatGazeSmallCone>()
            .ActivateOnEnter<HeatGazeAddDonut>()
            .ActivateOnEnter<RagingAxe>()
            .Raw.Update = () => Module.StateMachine.TimeSincePhaseEnter >= 3.5f
                || Module.FindComponent<HeatGazeSmallCone>()!.Casters.Count == 0 && Module.FindComponent<HeatGazeAddDonut>()!.Casters.Count == 0;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1391, SortOrder = 4)]
public sealed class Graffiacane(WorldState ws, Actor primary) : PyrosNM(ws, primary)
{
    public override bool CheckReset() => StateMachine.ActivePhaseIndex == 0 && base.CheckReset();
}
