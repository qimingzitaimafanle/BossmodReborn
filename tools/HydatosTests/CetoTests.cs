using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Ceto;
using static Encounter;

static class CetoTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2765, 7955, 1421, 5);
        e.Fate(1421);
        var mob = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
        e.World.Execute(new ActorState.OpCombat(mob.InstanceID, true));
        e.Cast(mob, (uint)AID.CircleBlade2, 3);
        e.Advance(0.1f);
        Check(e.Active == null, "Waiting near Ceto must leave automatic hints in control");
        e.Fate(0);
        e.Combat(true);
        Check(e.Active == null, "Ceto activated outside the FATE");
        e.Fate(1421);
        Check(e.Module is Ceto && e.Module.Info is { GroupType: BossModuleInfo.GroupType.EurekaNM, GroupID: 639, NameID: 1421 },
            "Incorrect Ceto registration");
        e.CheckArea(mob, 2.9f, [new(6.9f, 0)], [new(7.1f, 0)]);
        e.Stop(mob);
        Check(e.Hints(e.Boss).FindEnemy(e.Boss)?.Priority == 1 &&
            e.Hints(mob, AIHints.Enemy.PriorityForbidden).FindEnemy(mob)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Ceto priorities overrode an exclusion");
        CheckGazes(e);
        CheckPulls(e);
        CheckBaits(e, mob);
        CheckTail(e, mob);
        CheckTimeout();
        CheckLastPull();
        CheckOverlappingBaits();
        Console.WriteLine("Ceto checks passed");
    }

    static void Move(Encounter e, Actor actor, float x, float z = 0) =>
        e.World.Execute(new ActorState.OpMove(actor.InstanceID, new WPos(x, z).ToVec4()));

    static void CheckGazes(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.AbyssalReaper, 4);
        e.CheckArea(e.Boss, 4, [new(17.9f, 0)], [new(18.1f, 0)]);
        e.Stop(e.Boss);
        var slaves = new[] { OID.LifelessSlave1, OID.LifelessSlave2, OID.LifelessSlave3 }
            .Select(id => e.Spawn((uint)id, 2.7f, fate: 1421)).ToArray();
        Move(e, e.Player, 49);
        e.Cast(e.Boss, (uint)AID.PetrifactionBoss, 4);
        foreach (var slave in slaves)
            e.Cast(slave, (uint)AID.PetrifactionAdds, 4);
        var eyes = e.Hints().ForbiddenDirections;
        Check(eyes.Count == 4 && eyes.All(a => a.activation == e.World.FutureTime(3.5)), "Concurrent gazes lost a source");
        Move(e, e.Player, 51);
        Check(e.Hints().ForbiddenDirections.Count == 0, "Gaze beyond range");
        e.Stop(e.Boss);
        Move(e, e.Player, 8);
        Check(e.Hints().ForbiddenDirections.Count == 3, "Boss gaze removed the slaves' gazes");
        foreach (var slave in slaves)
            e.Stop(slave);
        Check(e.Hints().ForbiddenDirections.Count == 0, "Gaze lingered");
    }

    static void CheckPulls(Encounter e)
    {
        var guard = e.Spawn((uint)OID.FaithlessGuard, 2, fate: 1421);
        var second = e.Spawn((uint)OID.FaithlessGuard, 2, fate: 1421);
        var helper = e.Spawn((uint)OID.Helper, 0.5f, fate: 1421);
        var other = e.Spawn((uint)OID.Helper, 0.5f, fate: 1421);
        e.World.Execute(new ActorState.OpTargetable(helper.InstanceID, false));
        Move(e, helper, 2);
        Move(e, other, -4);
        var pull = e.Module.Components.OfType<GenericKnockback>().Single();
        GenericKnockback.Knockback[] Sources() => pull.ActiveKnockbacks(0, e.Player).ToArray();
        e.Cast(guard, (uint)AID.PetrattractionVisual, 3, helper.Position, target: helper);
        var kb = Sources().Single();
        Check(kb.ActorID == helper.InstanceID && kb.Origin == helper.Position && kb.MinDistance == 1 && kb.Distance == 50 &&
            kb.Kind == GenericKnockback.Kind.TowardsOrigin && kb.Activation == e.World.FutureTime(3.5), "Wrong pull prediction");
        Check(pull.CalculateMovements(0, e.Player).Single().to == new WPos(3, 0), "Pull landed inside the helper");
        Move(e, e.Player, 53);
        Check(pull.CalculateMovements(0, e.Player).Count == 0, "Pull affected a player beyond range");
        Move(e, e.Player, 8);
        e.Advance(2.5f);
        e.Hit(guard, (uint)AID.PetrattractionVisual, helper);
        e.Stop(guard);
        Check(Sources().Single().Activation == e.World.FutureTime(0.9), "Jump duplicated or cleared the pull");
        e.Cast(second, (uint)AID.PetrattractionVisual, 3, other.Position, target: other);
        Check(Sources().Length == 2, "Second guard overwrote the first pull");
        e.Hit(guard, (uint)AID.Petrattraction, helper);
        Check(Sources().Length == 2, "An unrelated caster cleared a pull");
        e.Hit(helper, (uint)AID.Petrattraction, e.Player);
        Check(Sources().Single().ActorID == other.InstanceID, "Resolution cleared the wrong helper");
        e.Stop(second);
        Check(Sources().Length == 0, "Cancelled jump retained a pull");
        e.Cast(second, (uint)AID.PetrattractionVisual, 3, target: e.Player);
        Check(Sources().Length == 0, "An unrelated target became a pull source");
        e.Stop(second);
        e.Hit(guard, (uint)AID.PetrattractionVisual, helper);
        Check(Sources().Single().ActorID == helper.InstanceID, "Missed a jump that began before entry");
        e.Advance(3.1f);
        Check(Sources().Length == 0, "Unresolved pull did not expire");
    }

    static void CheckBaits(Encounter e, Actor mob)
    {
        var extra = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
        var helper = e.Spawn((uint)OID.Helper, 0.5f, fate: 1421);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, other, -9);
        e.Cast(mob, (uint)AID.FireToss, 3, other.Position, target: other);
        Check(e.Hints().GoalZones.Count == 0, "Extra spacing without a pull");
        Move(e, other, 6);
        var bait = e.Module.Components.OfType<GenericBaitAway>().Single().ActiveBaits.Single();
        var zone = e.Hints().ForbiddenZones.Single();
        Check(bait.Target == other && zone.activation == e.World.FutureTime(2.5) && zone.shapeDistance.Contains(new(10.9f, 0)) &&
            !zone.shapeDistance.Contains(new(11.1f, 0)) && !zone.shapeDistance.Contains(new(-9, 0)), "Fire Toss did not follow its target");
        e.Hit(helper, (uint)AID.Petrattraction, e.Player);
        var spread = e.Hints();
        var cost = spread.GoalZones.Single();
        Check(spread.PredictedDamage.Count == 0 && cost(new(13, 0)) < cost(new(18, 0)) &&
            !spread.ForbiddenZones.Single().shapeDistance.Contains(new(13, 0)), "Spacing distorted the hit radius");
        // The first waypoint can still be inside the circle. Follow the route until the snapshot.
        for (var i = 0; i < 22; ++i)
        {
            var step = e.Hints();
            step.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 8));
            step.Normalize();
            var nav = NavigationDecision.Build(new(), e.World.CurrentTime, step, e.Player);
            if (nav.Destination is { } dst)
            {
                var delta = dst - e.Player.Position;
                var next = delta.Length() > 0.6f ? e.Player.Position + 0.6f * delta.Normalized() : dst;
                Move(e, e.Player, next.X, next.Z);
            }
            e.Advance(0.1f);
        }
        Check(!e.Player.Position.InCircle(other.Position, 5), "Nav stayed in Fire Toss");
        Move(e, other, -12);
        Check(cost(new(13, 0)) < 0 && e.Hints().GoalZones.Single()(new(13, 0)) == 0, "Mutable or stale bait position");
        e.Cast(extra, (uint)AID.FireToss, 3, e.Player.Position, target: e.Player);
        var mixed = e.Hints();
        Check(mixed.PredictedDamage.Single().Players[0] && mixed.ForbiddenZones.Single().shapeDistance.Contains(other.Position),
            "Personal Fire Toss hid another player's circle");
        e.Stop(mob);
        var self = e.Hints();
        Check(self.GoalZones.Count == 0 && self.ForbiddenZones.Count == 0 && self.PredictedDamage.Single().Players[0],
            "Tried to outrun a personal Fire Toss");
        e.Stop(extra);
        e.CheckClear();
        e.Advance(3.1f);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.Cast(mob, (uint)AID.FireToss, 3, other.Position, target: other);
        Check(e.Hints().GoalZones.Count == 0 && e.Hints().PredictedDamage.Single().Players[1], "Stale pull or missing party bait");
        e.Stop(mob);
        e.CheckClear();
    }

    static void CheckTail(Encounter e, Actor mob)
    {
        var guard = e.Spawn((uint)OID.FaithlessGuard, 2, fate: 1421);
        var target = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.Cast(guard, (uint)AID.TailSlap, 3);
        e.Advance(1);
        e.Cast(mob, (uint)AID.FireToss, 3, target: target);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Combat(false);
        Check(e.Hints().ForbiddenZones.Count == 2 && e.Hints(e.Boss).FindEnemy(e.Boss)?.Priority != 1,
            "Boss death dropped pending casts or promoted a dead target");
        e.Advance(1.5f);
        e.Hit(guard, (uint)AID.TailSlap, guard);
        e.Stop(guard);
        Move(e, target, 10);
        e.Advance(0.1f);
        Check(e.Hints().ForbiddenZones.Single().shapeDistance.Contains(target.Position), "Last bait froze after the boss died");
        e.Hit(mob, (uint)AID.FireToss, target);
        e.Stop(mob);
        e.Advance(0.1f);
        Check(e.Active == null, "Idle enemies kept Ceto active");
        e.Fate(0);
        e.Fate(1421);
        Check(e.Active == null, "Re-entering the FATE reactivated a dead boss");
    }

    static void CheckLastPull()
    {
        foreach (var mode in new[] { "resolve", "cancel", "despawn", "new fate", "early exit", "distant", "timeout", "no bait", "new bait", "dead target", "bait timeout" })
        {
            using var e = new Encounter(0x2765, 7955, 1421, 5);
            e.Fate(1421);
            e.Combat(true);
            var guard = e.Spawn((uint)OID.FaithlessGuard, 2, fate: 1421);
            var helper = e.Spawn((uint)OID.Helper, 0.5f, fate: 1421);
            var mob = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
            var target = e.Spawn(0, 0.5f, type: ActorType.Player);
            Move(e, helper, mode == "distant" ? 51 : 3);
            e.Cast(guard, (uint)AID.PetrattractionVisual, 3, helper.Position, target: helper);
            e.Advance(0.5f);
            e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
            e.Combat(false);
            if (mode == "distant")
            {
                Check(e.Active == null, "Out-of-range pull retained Ceto");
                continue;
            }
            Check(e.Active != null, "Ceto's death hid a guard's jump");
            var pull = e.Module.Components.OfType<GenericKnockback>().Single();
            Check(pull.ActiveKnockbacks(0, e.Player).ToArray().Single().ActorID == helper.InstanceID,
                "Wrong source for the last pull");
            if (mode is "cancel" or "early exit")
            {
                if (mode == "cancel")
                    e.Stop(guard);
                else
                    e.Fate(0);
                e.Advance(0.1f);
                Check(e.Active == null, "Unconfirmed pull survived cancellation or early exit");
                continue;
            }
            e.Advance(1.7f);
            if (mode != "no bait")
                e.Cast(mob, (uint)AID.FireToss, 3, target: target);
            e.Advance(0.3f);
            e.Hit(guard, (uint)AID.PetrattractionVisual, helper);
            e.Stop(guard);
            e.Advance(1);
            e.Fate(mode == "new fate" ? 1424u : 0u);
            if (mode == "new fate")
            {
                Check(e.Active == null, "Ceto held on to a different FATE");
                continue;
            }
            Check(e.Active != null && pull.ActiveKnockbacks(0, e.Player).Length == 1, "Lost the confirmed pull on completion");
            if (mode is "timeout" or "despawn")
            {
                if (mode == "despawn")
                    e.World.Execute(new ActorState.OpDestroy(helper.InstanceID));
                e.Advance(mode == "timeout" ? 0.6f : 0.1f);
                Check(e.Active == null, "Stale helper kept Ceto active");
                continue;
            }
            e.Hit(helper, (uint)AID.Petrattraction, e.Player);
            e.Advance(0.1f);
            if (mode == "no bait")
            {
                Check(e.Active == null, "Completed pull without overlapping casts retained Ceto");
                continue;
            }
            Move(e, target, -8);
            e.Advance(0.7f);
            Check(e.Active != null && pull.ActiveKnockbacks(0, e.Player).Length == 0 && e.Hints().GoalZones.Count == 1,
                "Missing spread after the last pull or duplicate pull");
            var zone = e.Hints().ForbiddenZones.Single();
            Check(zone.shapeDistance.Contains(new(-12.9f, 0)) && !zone.shapeDistance.Contains(new(-13.1f, 0)) &&
                !zone.shapeDistance.Contains(default), "Last Fire Toss lost its moving center");
            if (mode == "resolve")
                e.Hit(mob, (uint)AID.FireToss, target);
            if (mode == "new bait")
            {
                e.Stop(mob);
                e.Cast(mob, (uint)AID.FireToss, 3, target: target);
            }
            if (mode == "dead target")
                e.World.Execute(new ActorState.OpDead(target.InstanceID, true));
            e.Advance(mode == "bait timeout" ? 1.2f : 0.1f);
            Check(e.Active == null, $"Stale or unrelated Fire Toss kept Ceto active on {mode}");
        }
    }

    static void CheckOverlappingBaits()
    {
        using var e = new Encounter(0x2765, 7955, 1421, 5);
        e.Fate(1421);
        e.Combat(true);
        var guard = e.Spawn((uint)OID.FaithlessGuard, 2, fate: 1421);
        var helper = e.Spawn((uint)OID.Helper, 0.5f, fate: 1421);
        var personal = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
        var other = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
        var target = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, target, 8);
        e.Cast(guard, (uint)AID.PetrattractionVisual, 3, target: helper);
        e.Advance(2.5f);
        e.Hit(guard, (uint)AID.PetrattractionVisual, helper);
        e.Stop(guard);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Combat(false);
        e.Cast(personal, (uint)AID.FireToss, 3, target: e.Player);
        e.Cast(other, (uint)AID.FireToss, 3, target: target);
        e.Fate(0);
        e.Hit(helper, (uint)AID.Petrattraction, e.Player);
        e.Advance(0.1f);
        var mixed = e.Hints(guard);
        Check(mixed.FindEnemy(guard)?.Priority == AIHints.Enemy.PriorityPointless && mixed.PredictedDamage.Single().Players[0] &&
            mixed.ForbiddenZones.Single().shapeDistance.Contains(target.Position), "Wrong priorities or missing overlapping Fire Toss");
        e.Stop(other);
        e.Advance(0.1f);
        var self = e.Hints();
        Check(self.PredictedDamage.Single().Players[0] && self.ForbiddenZones.Count == 0 && self.GoalZones.Count == 0,
            "Clearing a different bait also cleared the personal one");
        e.Fate(1424);
        Check(e.Active == null, "An overlapping bait carried into another FATE");
    }

    static void CheckTimeout()
    {
        foreach (var mode in new[] { "exit", "timeout", "distant" })
        {
            using var e = new Encounter(0x2765, 7955, 1421, 5);
            e.Fate(1421);
            e.Combat(true);
            var mob = e.Spawn((uint)OID.HydatosDelphyne, 1.2f);
            if (mode == "distant")
                Move(e, mob, 60);
            e.Cast(mob, (uint)AID.CircleBlade2, 3, mob.Position);
            e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
            e.Combat(false);
            if (mode == "exit")
                e.Fate(0);
            if (mode == "timeout")
                e.Advance(3.6f);
            Check(e.Active == null, $"Ceto retained an irrelevant cast on {mode}");
        }
    }
}
