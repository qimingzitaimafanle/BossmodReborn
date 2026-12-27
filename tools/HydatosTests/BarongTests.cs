using BossMod;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Barong;
using static Encounter;

static class BarongTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2746, 7965, 1420, 7);
        var boss = e.Boss;
        e.Combat(true);
        e.Cast(boss, (uint)AID.BlisteringRoar, 3.5f, facing: 90.Degrees());
        Check(e.Active == null, "Remote Barong activated");
        e.Fate(1420);
        Check(e.Module is Barong && e.Module.Info is { GroupID: 639, NameID: 1420 }, "Wrong Barong registration");
        e.CheckArea(boss, 3.5f, [new(39.9f, 9.9f), new(1, -9.9f)], [new(40.1f, 0), new(-1, 0), new(5, 10.1f)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.MarkOfTheBeast, 3);
        e.CheckArea(boss, 3, [new(0, 11.9f), new(-8, 5)], [new(0, 12.1f), new(9, 5), new(0, -1)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.LavaDome, 3);
        e.CheckArea(boss, 3, [new(-17.9f, 0)], [new(0, 18.1f)]);
        e.Stop(boss);
        e.CheckClear();

        CheckSurge(e);
        CheckSpikes(e);
        CheckFires(e);
        Console.WriteLine("Barong checks passed");
    }

    static void CheckSurge(Encounter e)
    {
        var boss = e.Boss;
        var ally = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, ally.InstanceID, false)));
        Move(e, ally, new(40.1f, 0));
        e.Cast(boss, (uint)AID.PyroclasticSurge, 3);
        var damage = e.Hints().PredictedDamage.Single();
        Check(damage.Activation == e.World.FutureTime(2.5) && damage.Players[0] && !damage.Players[1] &&
            e.Hints().ForbiddenZones.Count == 0, "Wrong surge timing, mask or movement");
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && e.Module.CalculateGlobalHints(ally).Count == 0,
            "Surge warning ignored range");
        Move(e, ally, new(39.9f, 0));
        Check(e.Hints().PredictedDamage.Single().Players[1], "Surge did not update for a moving ally");
        e.Hit(boss, (uint)AID.PyroclasticSurge, boss);
        e.Stop(boss);
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, new(267, 0, e.World.FutureTime(30), ally.InstanceID)));
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(267, 0, e.World.FutureTime(30), boss.InstanceID)));
        var cleanse = e.Hints().ShouldCleanse;
        Check(cleanse[0] && !cleanse[1] && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1, "Wrong Burns source");
        e.CheckClear();
        e.Hit(boss, (uint)AID.PyroclasticSurgeRepeat, boss);
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, new(267, 0, e.World.FutureTime(30), boss.InstanceID)));
        Check(e.Hints().ShouldCleanse[1], "No cleanse on the instant surge");
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, default));
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, default));
        Check(e.Hints().ShouldCleanse == default && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0,
            "Burns hint remained after cleanse");
        e.CheckClear();
    }

    static void CheckSpikes(Encounter e)
    {
        var boss = e.Boss;
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, boss.InstanceID));
        e.Cast(boss, (uint)AID.BlazeSpikes, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && !e.Hints(boss).FindEnemy(boss)!.Spikes,
            "Missing Blaze Spikes cast hint or premature retaliation");
        e.Stop(boss);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(197, 0, e.World.FutureTime(60), boss.InstanceID)));
        e.Fate(0);
        Check(e.Active == null, "Leaving the event retained Barong");
        e.Fate(1420);
        Check(e.Hints(boss).FindEnemy(boss) is { Priority: 1, Spikes: true } &&
            e.Hints(boss, AIHints.Enemy.PriorityForbidden).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Joining during spikes lost the warning or overrode a restricted target");
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1, "No warning while targeting Barong");
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, 0));
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0, "Warning applied to an unrelated target");
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        Check(!e.Hints(boss).FindEnemy(boss)!.Spikes, "Retaliation lingered after status loss");
        e.CheckClear();
    }

    static void CheckFires(Encounter e)
    {
        Actor SpawnFire(WPos pos, uint fate = 1420)
        {
            var fire = e.Spawn(0x2775, 1.5f, 7959, fate);
            Move(e, fire, pos);
            e.World.Execute(new ActorState.OpTargetable(fire.InstanceID, false));
            return fire;
        }
        var first = SpawnFire(new(16, 0));
        var second = SpawnFire(new(-14, 0));
        SpawnFire(default, 0);
        e.Fate(0);
        e.Fate(1420);
        var fires = e.Areas();
        var zone = fires.Single(z => z.ActorID == first.InstanceID);
        Check(fires.Length == 2 && zone.Check(new(20.9f, 0)) && !zone.Check(new(21.1f, 0)),
            "Wrong fire range or source after late entry");
        Move(e, e.Player, first.Position);
        var inside = e.Hints();
        Check(inside.TemporaryObstacles.Count == 1 && inside.ForbiddenZones.Any(z => z.shapeDistance.Contains(e.Player.Position)) &&
            NavigationDecision.Build(new(), e.World.CurrentTime, inside, e.Player).Destination is { } exit && !zone.Check(exit),
            "A fire underneath the player must allow an escape");

        Move(e, e.Player, new(6, 0));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        Check(e.Hints().GoalZones.Count == 0, "Positioning without targeting Barong");
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, e.Boss.InstanceID));
        var edge = e.Hints().GoalZones.Single();
        Check(edge(new(8, 0)) > edge(default) && edge(new(11, 0)) == 0, "Positioning must preserve melee range");
        Move(e, e.Player, new(8, 0));
        Check(e.Hints().GoalZones.Count == 0, "Unnecessary goal outside the hitbox");
        Move(e, e.Player, new(6, 0));
        e.Cast(e.Boss, (uint)AID.LavaDome, 3);
        var hints = e.Hints();
        Check(hints.ForbiddenZones.Count == 3 && hints.TemporaryObstacles.Count == 2 && hints.GoalZones.Count == 0 &&
            e.Areas().Length == 3, "Missing hazard or stale positioning goal during Lava Dome");
        // Destination is a waypoint. Follow each turn around the fire until the cast finishes.
        for (var step = 0; step < 25; ++step)
        {
            hints = e.Hints();
            hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 10, 1));
            var nav = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
            if (nav.Destination is { } waypoint)
            {
                var to = waypoint - e.Player.Position;
                Move(e, e.Player, e.Player.Position + (to.LengthSq() > 0.36f ? 0.6f * to.Normalized() : to));
            }
            Check(fires.All(fire => !fire.Check(e.Player.Position)), "Lava Dome path crossed a fire");
            e.Advance(0.1f);
        }
        Check(e.Areas().All(z => !z.Check(e.Player.Position)), "Did not escape Lava Dome in time");
        e.Stop(e.Boss);
        e.World.Execute(new ActorState.OpDead(first.InstanceID, true));
        e.Hit(first, (uint)AID.Burn, first);
        Check(e.Areas().Single().ActorID == second.InstanceID && e.Hints().ForbiddenZones.Count == 1,
            "Explosion did not clear exactly one fire");
        e.World.Execute(new ActorState.OpDestroy(second.InstanceID));
        e.CheckClear();
        Move(e, e.Player, default);
        Check(e.Hints().GoalZones.Count == 0 && e.Hints().TemporaryObstacles.Count == 0, "Fire hints survived despawn");
        SpawnFire(new(5, 5));
        e.Cast(e.Boss, (uint)AID.VolcanicGlow, 3);
        Check(e.Areas().Length == 1, "Speculative follow-up on visual cast");
        var active = e.Module;
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null && active.Components.Count == 0, "Fire persisted after Barong's death");
    }

    static void Move(Encounter e, Actor actor, WPos pos) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, pos.ToVec4()));
}
