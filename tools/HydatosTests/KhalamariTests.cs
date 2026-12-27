using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Khalamari;
using static Encounter;
static class KhalamariTests
{
    public static void Run()
    {
        using var e = Start();
        Lanes(e);
        Bubbles(e);
        XzomitPulls();
        Cleanup();
        Console.WriteLine("Khalamari checks passed");
    }
    static Encounter Start()
    {
        var e = new Encounter(0x2688, 8063, 1412, 4);
        e.Combat(true);
        e.Cast(e.Boss, (uint)AID.WatergaIII, 3, new(14, 0), groundTarget: true);
        Check(e.Active == null, "Remote Khalamari activated");
        e.Fate(1412);
        Check(e.Module is Khalamari && e.Module.Info is { GroupID: 639, NameID: 1412 }, "Incorrect Khalamari registration");
        e.CheckArea(e.Boss, 3, [new(14, 7.9f)], [new(14, 8.1f), default]);
        e.Stop(e.Boss);
        Check(e.Hints(e.Boss).FindEnemy(e.Boss)?.Priority == 1 &&
            e.Hints(e.Boss, AIHints.Enemy.PriorityInvincible).FindEnemy(e.Boss)?.Priority == AIHints.Enemy.PriorityInvincible,
            "Unexpected Khalamari priority");
        return e;
    }
    static void Move(Encounter e, Actor actor, WPos p) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, p.ToVec4()));
    static GenericKnockback Knockback(Encounter e) => e.Module.Components.OfType<GenericKnockback>()
        .Single(c => !c.ActiveKnockbacks(0, e.Player).IsEmpty);
    static void Lanes(Encounter e)
    {
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        var squid = e.Spawn(0x26AB, 2, 8024);
        Move(e, other, new(10, 0));
        e.Cast(e.Boss, (uint)AID.MantleDrill, 3, other.Position, target: other);
        Check(e.Hints().ForbiddenZones.Single().shapeDistance.Contains(new(9, 0)), "Missing Mantle Drill");
        Move(e, other, new(0, 6));
        e.Advance(0.1f);
        var lane = e.Hints().ForbiddenZones.Single().shapeDistance;
        Check(lane.Contains(new(1.4f, 6)) && !lane.Contains(new(1.6f, 4)) && !lane.Contains(new(0, 6.2f)) &&
            !lane.Contains(new(9, 0)) && !e.Module.Components.OfType<GenericKnockback>().Any(c => !c.ActiveKnockbacks(0, e.Player).IsEmpty),
            "Drill should follow the moving target without knockback");
        e.Cast(squid, (uint)AID.MantlePierce, 3, other.Position, target: other);
        Move(e, e.Player, new(0, 3));
        var kb = Knockback(e);
        Check(kb.ActiveKnockbacks(0, e.Player)[0].ActorID == squid.InstanceID &&
            kb.CalculateMovements(0, e.Player).Single().to.AlmostEqual(new(0, 13), 0.01f), "Missing Xzomit knockback");
        Move(e, e.Player, new(2, 3));
        Check(kb.CalculateMovements(0, e.Player).Count == 0, "Knockback outside the lane");
        e.Stop(squid);
        e.Stop(e.Boss);
        e.Cast(e.Boss, (uint)AID.MantleDrill, 3, e.Player.Position, target: e.Player);
        Check(e.Hints().PredictedDamage.Single().Players[0], "Personal Drill should predict damage");
        e.Stop(e.Boss);
        e.CheckClear();
        Move(e, e.Player, default);
    }
    static Actor Bubble(Encounter e)
    {
        var add = e.Spawn(0x26F1, 1, 8065, 1412);
        e.World.Execute(new ActorState.OpTargetable(add.InstanceID, false));
        e.World.Execute(new ActorState.OpCombat(add.InstanceID, true));
        return add;
    }
    static void Bubbles(Encounter e)
    {
        var first = Bubble(e);
        var second = Bubble(e);
        e.Advance(0.1f);
        e.CheckClear();
        Move(e, first, new(4, 0));
        e.Combat(true);
        var early = e.Hints();
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, early, e.Player);
        Check(early.ForbiddenZones.Single().shapeDistance.Contains(default) && path.Destination is { } safe &&
            !safe.InCircle(first.Position, 5), "No early escape from a moving bubble");
        e.Advance(0.6f);
        e.CheckClear();
        Move(e, first, new(3, 0));
        e.Combat(true);
        e.Cast(first, (uint)AID.Riptide, 1, new(2, 0));
        var kb = Knockback(e);
        var pull = kb.ActiveKnockbacks(0, e.Player)[0];
        var fixedCircle = e.Areas().Single();
        Check(fixedCircle.Origin == new WPos(2, 0) && fixedCircle.Activation == e.World.FutureTime(0.5) &&
            fixedCircle.Check(new(6.9f, 0)) && !fixedCircle.Check(new(7.1f, 0)) && pull.Activation == fixedCircle.Activation &&
            pull.Kind == GenericKnockback.Kind.TowardsOrigin && pull.Distance == 30 && pull.MinDistance == 0 &&
            kb.CalculateMovements(0, e.Player).Single().to.AlmostEqual(fixedCircle.Origin, 0.01f), "Wrong Riptide pull");
        Move(e, e.Player, new(7.1f, 0));
        Check(kb.CalculateMovements(0, e.Player).Count == 0, "Pull outside Riptide");
        Move(e, first, fixedCircle.Origin);
        e.Hit(first, (uint)AID.Riptide, first);
        e.Stop(first);
        var grave = e.Areas().Single();
        Check(grave.ActorID == first.InstanceID && grave.Activation == e.World.FutureTime(1.1d) &&
            grave.Check(new(3.9f, 0)) && !grave.Check(new(4.1f, 0)) && kb.ActiveKnockbacks(0, e.Player).IsEmpty,
            "Incorrect Watery Grave timing or size");
        e.Cast(second, (uint)AID.Riptide, 1);
        Check(e.Hints().ForbiddenZones.Count == 2, "Lost overlapping bubbles");
        e.Hit(second, (uint)AID.Riptide, second);
        e.Stop(second);
        e.Hit(first, (uint)AID.WateryGrave, first);
        Check(e.Areas().Single().ActorID == second.InstanceID, "Removed another bubble's follow-up");
        e.Hit(second, (uint)AID.Burst, second);
        e.Advance(0.1f);
        e.CheckClear();
        e.Cast(first, (uint)AID.Riptide, 1, first.Position);
        e.Stop(first);
        e.CheckClear();
        e.Hit(second, (uint)AID.Riptide, second);
        e.Advance(1.7f);
        e.CheckClear();
    }
    static void XzomitPulls()
    {
        using var e = Start();
        var first = e.Spawn(0x26AB, 2, 8024);
        var second = e.Spawn(0x26AB, 2, 8024);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, first, new(5, -2));
        Move(e, second, new(5, 2));
        foreach (var mob in new[] { first, second })
        {
            e.World.Execute(new ActorState.OpCombat(mob.InstanceID, true));
            e.World.Execute(new ActorState.OpTarget(mob.InstanceID, other.InstanceID));
        }
        Check(e.Hints().GoalZones.Count == 0, "Xzomits affected an out-of-combat player");
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var hints = e.Hints(first, AIHints.Enemy.PriorityUndesirable);
        var goal = hints.GoalZones.Single();
        Check(hints.ForbiddenZones.Count == 0 && hints.FindEnemy(first)?.Priority == AIHints.Enemy.PriorityUndesirable &&
            goal(default) == -0.5f && goal(new(-1.9f, -2)) < 0 && goal(new(-2.1f, -2)) == 0,
            "Xzomit splash preference changed targeting, stacked or used the wrong radius");

        hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 7));
        var route = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(route.Destination is { } dst && dst.InCircle(e.Boss.Position, 7) &&
            !AIHints.TargetInAOECircle(first, dst, 5) && !AIHints.TargetInAOECircle(second, dst, 5),
            "No melee destination clear of both Xzomits");

        e.Cast(e.Boss, (uint)AID.WatergaIII, 3, new(-5, 0), groundTarget: true);
        var dodge = e.Hints();
        Check(dodge.ForbiddenZones.Single().shapeDistance.Contains(default) && dodge.GoalZones.Count == 1,
            "Xzomit preference replaced Waterga III");
        dodge.AddForbiddenZone(new SDInvertedCircle(new(5, 0), 1.5f), e.World.FutureTime(3));
        route = NavigationDecision.Build(new(), e.World.CurrentTime, dodge, e.Player);
        Check(route.Destination is { } safe && safe.InCircle(new(5, 0), 1.5f) && !safe.InCircle(new(-5, 0), 8),
            "Xzomit preference blocked the only escape");
        e.Stop(e.Boss);

        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(second.InstanceID, e.Player.InstanceID));
        Check(e.Hints().GoalZones.Count == 0, "Already engaged Xzomits still affected positioning");
        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, false));
        var bubble = Bubble(e);
        e.Cast(bubble, (uint)AID.Riptide, 1, new(2, 0));
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Combat(false);
        Check(e.Hints().GoalZones.Count == 0 && e.Hints().ForbiddenZones.Count == 1,
            "Khalamari's death should leave only the bubble hazard");
    }

    static void Cleanup()
    {
        foreach (var exit in new[] { "idle", "despawn", "switch", "timeout" })
        {
            using var e = Start();
            var late = Bubble(e);
            e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
            e.Combat(false);
            e.Advance(1.2f);
            e.Cast(late, (uint)AID.Riptide, 1);
            Check(e.Areas().Length == 1 && e.Hints().ForbiddenZones.Count == 1, "Post-death Riptide lost");
            e.Advance(0.5f);
            e.Hit(late, (uint)AID.Riptide, late);
            e.Stop(late);
            Check(e.Areas().Single().Shape is AOEShapeCircle { Radius: 2 }, "Post-death Grave lost");
            switch (exit)
            {
                case "idle": e.World.Execute(new ActorState.OpCombat(late.InstanceID, false)); break;
                case "despawn": e.World.Execute(new ActorState.OpDestroy(late.InstanceID)); break;
                case "switch": e.Fate(1413); break;
                case "timeout": e.Advance(3); break;
            }
            e.Advance(0.1f);
            Check(e.Active == null, $"Khalamari still active after {exit}");
        }
    }
}
