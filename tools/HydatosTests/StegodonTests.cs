using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Stegodon;
using static Encounter;

static class StegodonTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2742, 8069, 1413, 8);
        e.Combat(true);
        Check(e.Active == null, "Remote Stegodon activated");
        e.Cast(e.Boss, (uint)AID.TuskCharge4, 4, new(20, 0), groundTarget: true);
        e.Fate(1413);
        Check(e.Module is Stegodon && e.Module.Info is { GroupID: 639, NameID: 1413 } && e.Areas().Length == 1,
            "Stegodon should recover the opening charge on entry");
        Check(e.Hints(e.Boss).FindEnemy(e.Boss)?.Priority == 1 &&
            e.Hints(e.Boss, AIHints.Enemy.PriorityInvincible).FindEnemy(e.Boss)?.Priority == AIHints.Enemy.PriorityInvincible,
            "Unexpected Stegodon priority");
        e.Stop(e.Boss);
        foreach (var id in new[] { AID.TuskCharge1, AID.TuskCharge2, AID.TuskCharge3, AID.TuskCharge4 })
            Charge(e, id);
        Siphon(e);
        OrdinaryCasts(e);
        Rout(e);
        AvoidPulls(e);
        e.Fate(0);
        Check(e.Active == null, "Stegodon active after FATE exit");
        Console.WriteLine("Stegodon checks passed");
    }

    static GenericKnockback Knockback(Encounter e) => e.Module.Components.OfType<GenericKnockback>()
        .Single(c => !c.ActiveKnockbacks(0, e.Player).IsEmpty);

    static void Move(Encounter e, Actor actor, WPos p) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, p.ToVec4()));

    static void Charge(Encounter e, AID id)
    {
        var duration = id is AID.TuskCharge1 or AID.TuskCharge3 ? 3 : 4;
        e.Cast(e.Boss, (uint)id, duration, new(20, 0), groundTarget: true);
        var rect = e.Areas().Single();
        var zone = e.Hints().ForbiddenZones.Single();
        var kb = Knockback(e);
        var src = kb.ActiveKnockbacks(0, e.Player)[0];
        Check(src.ActorID == e.Boss.InstanceID && src.Distance == 15 && src.Kind == GenericKnockback.Kind.DirForward &&
            src.Activation == zone.activation && src.Activation == rect.Activation && src.Activation == e.World.FutureTime(duration - 0.5),
            "Incorrect Tusk Charge timing or knockback");
        void Point(WPos p, bool hit)
        {
            Move(e, e.Player, p);
            var moves = kb.CalculateMovements(0, e.Player);
            Check(rect.Check(p) == hit && zone.shapeDistance.Contains(p) == hit && moves.Count == (hit ? 1 : 0),
                "Tusk Charge hitbox inconsistent");
            if (hit)
                Check(moves.Single().to.AlmostEqual(p + new WDir(15, 0), 0.01f), "Charge should knock forward");
        }
        Point(new(20, 0), true);
        Point(new(20.2f, 0), false);
        Point(new(-1, 0), false);
        Point(new(7, 4.9f), true);
        Point(new(7, -5.1f), false);
        e.Stop(e.Boss);
        Check(kb.ActiveKnockbacks(0, e.Player).IsEmpty, "Cancelled Tusk Charge persisted");
        e.CheckClear();
    }

    static void Siphon(Encounter e)
    {
        var boss = e.Boss;
        e.Cast(boss, (uint)AID.Siphon, 4);
        var kb = Knockback(e);
        var src = kb.ActiveKnockbacks(0, e.Player)[0];
        var cones = e.Areas().OrderBy(x => x.Activation).ToArray();
        Check(cones.Length == 2 && e.Hints().ForbiddenZones.Count == 2 && src.Activation == cones[0].Activation &&
            src.Kind == GenericKnockback.Kind.TowardsOrigin && src.Distance == 60 && src.MinDistance == 8.5f &&
            Math.Abs((cones[1].Activation - cones[0].Activation).TotalSeconds - 2.6) < 0.001, "Missing Siphon combo");
        Check(cones[0].Check(new(10, 18)) && !cones[0].Check(new(11, 18)) && cones[0].Check(new(0, 39.9f)) &&
            !cones[0].Check(new(0, 40.1f)) && !cones[0].Check(new(0, -1)), "Incorrect Siphon sector");
        Move(e, e.Player, new(0, 28));
        Check(kb.CalculateMovements(0, e.Player).Single().to.AlmostEqual(new(0, 8.5f), 0.01f), "Incorrect pull to hitbox");
        Move(e, e.Player, new(5, 4));
        Check(kb.CalculateMovements(0, e.Player).Count == 0 && cones[1].Check(e.Player.Position), "Follow-up should be wider than Siphon");
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.Siphon, 4);
        e.Advance(3.5f);
        e.Hit(boss, (uint)AID.Siphon, boss);
        e.Stop(boss);
        var butt = e.Areas().Single();
        Check(butt.Activation == e.World.FutureTime(2.56) && butt.Check(new(0, 9.9f)) && !butt.Check(new(0, 10.1f)) &&
            butt.Check(new(5, 3)) && !butt.Check(new(6, 3)) && kb.ActiveKnockbacks(0, e.Player).IsEmpty, "Incorrect Tusk Butt");
        Move(e, e.Player, new(0, 12));
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(2, 0, e.World.FutureTime(3), e.Player.InstanceID)));
        Check(e.Hints().PredictedDamage.Count == 0, "Unrelated stun treated as Siphon");
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(2, 0, e.World.FutureTime(3), boss.InstanceID)));
        var damage = e.Hints().PredictedDamage.Single();
        Check(damage.Players[0] && damage.Activation == butt.Activation, "Pulled player missing Tusk Butt prediction");
        e.Advance(2.5f);
        Check(e.Hints().ForbiddenZones.Single().shapeDistance.Contains(new(5, 3)), "Instant follow-up lost too early");
        e.Hit(boss, (uint)AID.TuskButt, boss);
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, default));
        e.Hit(boss, (uint)AID.Siphon, boss);
        Check(e.Areas().Length == 1, "Missed Siphon event without cast start");
        e.Advance(5);
        e.CheckClear();
    }

    static void OrdinaryCasts(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.TrunkTawse, 2);
        e.CheckArea(e.Boss, 2, [new(0, 9.9f), new(5, 3)], [new(0, 10.1f), new(6, 3), new(0, -1)]);
        e.Stop(e.Boss);
        e.Cast(e.Boss, (uint)AID.Rear, 3);
        e.CheckArea(e.Boss, 3, [new(13.9f, 0)], [new(14.1f, 0)]);
        e.Stop(e.Boss);
        e.Cast(e.Boss, (uint)AID.RockOfAges, 3, new(9, 0), groundTarget: true);
        e.CheckArea(e.Boss, 3, [new(9, 4.9f)], [new(9, 5.1f), default]);
        e.Stop(e.Boss);
        e.Hit(e.Boss, (uint)AID.AutoAttack, e.Player);
        e.CheckClear();
    }

    static void Rout(Encounter e)
    {
        var mob = e.Spawn(0x26AF, 4, 8028);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, other, new(0, 10));
        Move(e, e.Player, new(14, 1));
        e.Cast(mob, (uint)AID.Rout, 5, target: other);
        Check(!e.Hints().ForbiddenZones.Single().shapeDistance.Contains(e.Player.Position), "Rout aimed at wrong player");
        Move(e, other, new(18, 0));
        e.Advance(1.5f);
        var kb = Knockback(e);
        var zone = e.Hints().ForbiddenZones.Single();
        Check(zone.shapeDistance.Contains(e.Player.Position) && !zone.shapeDistance.Contains(new(0, 9)) &&
            !zone.shapeDistance.Contains(new(14, 5.1f)) && !zone.shapeDistance.Contains(new(18.1f, 0)) &&
            kb.CalculateMovements(0, e.Player).Single().to.AlmostEqual(new(24, 1), 0.01f),
            "Rout should follow its target and push bystanders forward");
        e.Cast(e.Boss, (uint)AID.TuskCharge1, 3, new(0, 20), groundTarget: true);
        var sources = kb.ActiveKnockbacks(0, e.Player);
        Check(sources.Length == 2 && sources[0].ActorID == e.Boss.InstanceID && sources[1].ActorID == mob.InstanceID &&
            sources[0].Activation < sources[1].Activation && e.Hints().ForbiddenZones.Count == 2, "Overlapping charges lost or out of order");
        e.Stop(e.Boss);
        e.Stop(mob);
        e.Cast(mob, (uint)AID.Rout, 5, target: e.Player);
        Check(e.Hints().ForbiddenZones.Count == 0 && e.Hints().PredictedDamage.Any(d => d.Players[0]),
            "Cannot sidestep a charge tracking yourself");
        Move(e, e.Player, new(21, 4));
        Check(kb.CalculateMovements(0, e.Player).Count == 1, "A moving bait target lost the Rout knockback");
        e.Stop(mob);
        e.Cast(mob, (uint)AID.PrimelephasRear, 3);
        e.CheckArea(mob, 3, [new(5.9f, 0)], [new(6.1f, 0)]);
        e.Stop(mob);
        e.Hit(mob, (uint)AID.PrimelephasAutoAttack, e.Player);
        e.Hit(mob, (uint)AID.PrimelephasTrunkTawse, mob);
        e.CheckClear();
        e.World.Execute(new ActorState.OpDestroy(other.InstanceID));
        e.World.Execute(new ActorState.OpDestroy(mob.InstanceID));
    }

    static void AvoidPulls(Encounter e)
    {
        Move(e, e.Player, default);
        var first = e.Spawn(0x26AF, 4, 8028);
        Move(e, first, new(6, 0));
        e.World.Execute(new ActorState.OpCombat(first.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, 100));
        Check(e.Hints().GoalZones.Count == 0, "Steered an out-of-combat player");
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var hints = e.Hints(first, AIHints.Enemy.PriorityUndesirable);
        Check(hints.FindEnemy(first)?.Priority == AIHints.Enemy.PriorityUndesirable && hints.ForbiddenZones.Count == 0 &&
            hints.ForcedDestination == null && hints.ForcedMovement == null && hints.ForcedTarget == null,
            "Splash preference should never override targeting or movement");
        var goal = hints.GoalZones.Single();
        Check(goal(new(-2.9f, 0)) < 0 && goal(new(-3.1f, 0)) == 0, "Incorrect splash radius against enemy hitbox");
        hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 11));
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } safe && !AIHints.TargetInAOECircle(first, safe, 5) && safe.InCircle(e.Boss.Position, 11),
            "Failed to prefer splash-free melee position");
        hints.AddForbiddenZone(new SDInvertedCircle(first.Position, 2), e.World.FutureTime(3));
        path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } escape && escape.InCircle(first.Position, 2), "Splash preference blocked the only escape");
        var second = e.Spawn(0x26AF, 4, 8028);
        Check(e.Hints().GoalZones.Sum(z => z(default)) == -0.5f, "Overlapping hints outweighed melee uptime");
        e.World.Execute(new ActorState.OpDead(second.InstanceID, true));
        Move(e, first, new(25, 0));
        Check(goal(default) < 0 && e.Hints().GoalZones.Count == 0, "Stale or mutable splash preference");
        Move(e, first, new(6, 0));
        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, true));
        Check(e.Hints().GoalZones.Count == 0, "Already engaged enemy still penalized");
        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, false));
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, e.Player.InstanceID));
        Check(e.Hints().GoalZones.Count == 0, "Enemy targeting player still penalized");
    }
}
