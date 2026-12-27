using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Molech;
using static Encounter;

static class MolechTests
{
    public static void Run()
    {
        using var e = Start();
        var boss = e.Boss;
        var add = e.Spawn(0x275E, 2.8f, 8071, 1414);
        Check(e.Hints(boss).FindEnemy(boss)?.Priority == 1, "Missing Molech priority");
        Check(e.Hints(add).FindEnemy(add)?.Priority == AIHints.Enemy.PriorityPointless, "Adulator prioritized over Molech");
        Check(e.Hints(boss, AIHints.Enemy.PriorityInvincible).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityInvincible,
            "Molech ignored targeting restrictions");
        e.Hit(boss, (uint)AID.AutoAttack, e.Player);
        e.Hit(add, (uint)AID.W11TonzeSwipeAdds, e.Player);
        e.CheckClear();

        CheckKnockback(e, AID.W11TonzeSwipe, 3, 9);
        CheckKnockback(e, AID.W111TonzeSwing, 4, 13);
        CheckKnockback(e, AID.W111TonzeSwingBig, 4, 20);
        CheckOrder(e, AID.OrderToAssault);
        e.Cast(add, (uint)AID.ZoomIn, 3, new(15, 0), groundTarget: true);
        e.CheckArea(add, 3, [new(15, 0), new(15.01f, 1), new(7, 3.9f)], [new(15.2f, 0), new(7, 4.1f), new(-1, 0)]);
        e.Stop(add);
        CheckOrder(e, AID.OrderToStandFast);
        CheckNearbyCast(e);
        CheckLastSwing(e, add);
        CheckCleanup();
        CheckNullchu();
        foreach (var selfFirst in new[] { true, false })
            foreach (var inParty in new[] { true, false })
                CheckMixedDeeproot(selfFirst, inParty);
        CheckNullchuPulls();
        Console.WriteLine("Molech checks passed");
    }

    static Encounter Start()
    {
        var e = new Encounter(0x275D, 8070, 1414, 6);
        e.Combat(true);
        Check(e.Active == null, "Remote Molech activated");
        e.Fate(1414);
        Check(e.Module is Molech, "Wrong module for Molech");
        return e;
    }

    static void CheckKnockback(Encounter e, AID id, int duration, int radius)
    {
        var center = new WPos(3, 0);
        e.Cast(e.Boss, (uint)id, duration, center);
        var area = e.Areas().Single();
        var zone = e.Hints().ForbiddenZones.Single();
        var kb = e.Module.Components.OfType<GenericKnockback>().Single(c => c.ActiveKnockbacks(0, e.Player).Length == 1);
        var source = kb.ActiveKnockbacks(0, e.Player)[0];
        Check(source.Activation == area.Activation && source.Activation == zone.activation && source.Origin == center &&
            source.Kind == GenericKnockback.Kind.AwayFromOrigin && source.Distance == 10, "Wrong Molech knockback");
        void CheckPoint(WPos p, bool hit)
        {
            e.World.Execute(new ActorState.OpMove(e.Player.InstanceID, p.ToVec4()));
            var move = kb.CalculateMovements(0, e.Player);
            Check(area.Check(p) == hit && zone.shapeDistance.Contains(p) == hit && move.Count == (hit ? 1 : 0),
                "Knockback must match the damage area");
            if (hit)
                Check(move.Single().to.AlmostEqual(p + 10 * (p - center).Normalized(), 0.01f), "Wrong landing");
        }
        CheckPoint(new(3, radius - 0.1f), true);
        CheckPoint(new(3, radius + 0.1f), false);
        CheckPoint(new(3, -1), id != AID.W11TonzeSwipe);
        if (id == AID.W11TonzeSwipe)
        {
            CheckPoint(new(8, 3), true);
            CheckPoint(new(9, 3), false);
        }
        e.Stop(e.Boss);
        Check(kb.ActiveKnockbacks(0, e.Player).IsEmpty, "Cancelled knockback persisted");
        e.CheckClear();
    }

    static void CheckOrder(Encounter e, AID order)
    {
        e.Cast(e.Boss, (uint)order, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing order warning");
        e.CheckClear();
        e.Hit(e.Boss, (uint)order, e.Boss);
        e.Stop(e.Boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Order warning persisted");
        e.CheckClear();
    }

    static void CheckNearbyCast(Encounter e)
    {
        var bird = e.Spawn(0x26AA, 1.2f, 8023);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.Cast(bird, (uint)AID.WingsOfWoe, 4, target: other, interruptible: true);
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(20, 0).ToVec4()));
        var hints = e.Hints(bird, AIHints.Enemy.PriorityUndesirable);
        var zone = hints.ForbiddenZones.Single();
        Check(zone.shapeDistance.Contains(new(20, 5.9f)) && !zone.shapeDistance.Contains(new(20, 6.1f)) &&
            !zone.shapeDistance.Contains(default), "Wings of Woe lost its moving target");
        Check(hints.FindEnemy(bird) is { ShouldBeInterrupted: false, Priority: AIHints.Enemy.PriorityUndesirable },
            "Called for an interrupt on behalf of another party");
        e.Stop(bird);
        e.Cast(bird, (uint)AID.WingsOfWoe, 4, e.Player.Position, target: e.Player, interruptible: true);
        var mine = e.Hints(bird);
        Check(mine.FindEnemy(bird)!.ShouldBeInterrupted && mine.PredictedDamage.Single().Players[0],
            "No interrupt or prediction for a party target");
        e.Stop(bird);
        e.CheckClear();
    }

    static void CheckNullchu()
    {
        using var e = Start();
        var mob = e.Spawn(0x26B2, 6, 8031);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        var add = e.Spawn(0x275E, 2.8f, 8071, 1414);
        var root = (uint)AID.Deeproot;
        void Move(Actor actor, WPos position) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, position.ToVec4()));

        Move(other, new(25, 0));
        e.Cast(mob, root, 3, other.Position, target: other);
        var marked = e.Hints(mob, AIHints.Enemy.PriorityUndesirable);
        var first = marked.ForbiddenZones.Single();
        Check(first.activation == e.World.FutureTime(2.5) && first.shapeDistance.Contains(other.Position) &&
            marked.PredictedDamage.Count == 0 && !marked.FindEnemy(mob)!.ShouldBeInterrupted, "Wrong Deeproot warning");
        e.Advance(2.5f);
        e.Stop(mob);
        Move(other, new(3, 0));
        e.Advance(3.2f);
        var zone = e.Hints().ForbiddenZones.Single();
        var rootBait = e.Module.Components.OfType<GenericBaitAway>().Single(c => c.WatchedAction == root).ActiveBaits.Single();
        Check(rootBait.Shape.Check(new(3, 5.9f), other.Position, default) && !rootBait.Shape.Check(new(3, 6.1f), other.Position, default),
            "Deeproot damage radius includes movement clearance");
        Check(zone.shapeDistance.Contains(default) && zone.shapeDistance.Contains(new(3, 6.9f)) &&
            !zone.shapeDistance.Contains(new(3, 7.1f)) && !zone.shapeDistance.Contains(new(25, 0)),
            "Deeproot stopped following its target before impact");
        e.Cast(add, (uint)AID.ZoomIn, 3, new(15, 0), groundTarget: true);
        Check(e.Hints().ForbiddenZones.Count == 2, "Charge lost the pending Deeproot");
        e.Hit(mob, root, other);
        e.CheckArea(add, 3, [new(8, 0)], [new(8, 4.1f)]);
        e.Stop(add);
        e.CheckClear();

        e.Cast(mob, root, 3, target: e.Player);
        var self = e.Hints(mob);
        Check(self.ForbiddenZones.Count == 0 && self.PredictedDamage.Single().Players[0] &&
            !self.FindEnemy(mob)!.ShouldBeInterrupted, "Personal Deeproot treated as a dodge or interrupt");
        e.Stop(mob);
        e.CheckClear();
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.Cast(mob, root, 3, target: other);
        var ally = e.Hints();
        Check(ally.PredictedDamage.Single().Players[1] && !ally.PredictedDamage.Single().Players[0] &&
            ally.ForbiddenZones.Single().shapeDistance.Contains(e.Player.Position), "Lost an ally's Deeproot");
        e.Advance(2.5f);
        e.Stop(mob);
        e.Advance(4);
        e.CheckClear();

        var second = e.Spawn(0x26B2, 6, 8031);
        e.Cast(mob, root, 3, target: other);
        e.Cast(second, root, 3, target: other);
        Check(e.Hints().ForbiddenZones.Count == 2, "Nullchus lost simultaneous casts");
        e.Hit(second, root, other);
        e.Stop(second);
        Check(e.Hints().ForbiddenZones.Count == 1, "One impact cleared another Nullchu's cast");
        e.Advance(2.5f);
        e.Stop(mob);
        e.Cast(mob, (uint)AID.OdiousAir, 4, new(2, 0), 90.Degrees());
        e.CheckArea(mob, 4, [new(9.9f, 0), new(5, 5)], [new(10.1f, 0), new(5, 5.3f), new(1, 0)]);
        e.Stop(mob);
        e.CheckClear();
        e.Cast(mob, root, 3, target: other);
        e.World.Execute(new ActorState.OpDestroy(other.InstanceID));
        e.Advance(0.1f);
        e.CheckClear();
        e.Stop(mob);
        e.Cast(second, root, 3, target: e.Player);
        e.World.Execute(new ActorState.OpDead(second.InstanceID, true));
        e.Advance(0.1f);
        e.CheckClear();
    }

    static void CheckMixedDeeproot(bool selfFirst, bool inParty)
    {
        using var e = Start();
        var mine = e.Spawn(0x26B2, 6, 8031);
        var theirs = e.Spawn(0x26B2, 6, 8031);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        if (inParty)
            e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(12, 0).ToVec4()));

        const uint root = (uint)AID.Deeproot;
        var first = selfFirst ? mine : theirs;
        var second = selfFirst ? theirs : mine;
        var firstAt = e.World.FutureTime(2.5);
        e.Cast(first, root, 3, target: selfFirst ? e.Player : other);
        e.Advance(0.25f);
        var secondAt = e.World.FutureTime(2.5);
        e.Cast(second, root, 3, target: selfFirst ? other : e.Player);
        var myTime = selfFirst ? firstAt : secondAt;
        var theirTime = selfFirst ? secondAt : firstAt;

        void CheckMarks(bool personal, bool foreign)
        {
            var hints = e.Hints();
            var zones = hints.ForbiddenZones;
            var damage = hints.PredictedDamage;
            Check(!zones.Any(z => z.shapeDistance.Contains(e.Player.Position)), "Personal Deeproot forbids its own center");
            Check(zones.Count == (personal && inParty ? 1 : 0) + (foreign ? 1 : 0), "Wrong mixed Deeproot zone count");
            if (foreign)
            {
                var circle = zones.Single(z => z.activation == theirTime).shapeDistance;
                Check(circle.Contains(other.Position + new WDir(0, 6.9f)) && !circle.Contains(other.Position + new WDir(0, 7.1f)),
                    "Mixed Deeproot lost clearance around the other target");
            }
            if (personal && inParty)
            {
                var spread = zones.Single(z => z.activation == myTime).shapeDistance;
                Check(spread.Contains(other.Position + new WDir(0, 5.9f)) && !spread.Contains(other.Position + new WDir(0, 6.1f)),
                    "Personal Deeproot lost its party spread");
            }
            Check(damage.Count == (personal ? 1 : 0) + (foreign && inParty ? 1 : 0) &&
                damage.Any(d => d.Players[0] && !d.Players[1] && d.Activation == myTime) == personal &&
                damage.Any(d => d.Players[1] && !d.Players[0] && d.Activation == theirTime) == (foreign && inParty),
                "Mixed Deeproot damage predictions have the wrong targets or times");
        }

        CheckMarks(true, true);
        e.Advance(2.25f);
        e.Stop(first);
        e.Advance(0.25f);
        e.Stop(second);
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(0, 12).ToVec4()));
        e.Advance(1);
        CheckMarks(true, true);
        e.Hit(first, root, selfFirst ? e.Player : other);
        CheckMarks(!selfFirst, selfFirst);
        e.Hit(second, root, selfFirst ? other : e.Player);
        e.CheckClear();
    }

    static void CheckNullchuPulls()
    {
        using var e = Start();
        var mob = e.Spawn(0x26B2, 6, 8031);
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ActorState.OpMove(mob.InstanceID, new WPos(10, 0).ToVec4()));
        e.World.Execute(new ActorState.OpCombat(mob.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(mob.InstanceID, 100));
        var hints = e.Hints(mob, AIHints.Enemy.PriorityUndesirable);
        var goal = hints.GoalZones.Single();
        Check(goal(new(-0.9f, 0)) < 0 && goal(new(-1.1f, 0)) == 0 && hints.ForbiddenZones.Count == 0 &&
            hints.FindEnemy(mob)?.Priority == AIHints.Enemy.PriorityUndesirable, "Wrong Nullchu splash preference");
        hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 9));
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } dst && !AIHints.TargetInAOECircle(mob, dst, 5) && dst.InCircle(e.Boss.Position, 9),
            "Did not prefer a melee spot outside Nullchu splash range");
        hints.AddForbiddenZone(new SDInvertedCircle(mob.Position, 3), e.World.FutureTime(3));
        path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } safe && safe.InCircle(mob.Position, 3), "Splash preference blocked a dodge");
        e.World.Execute(new ActorState.OpAggroPlayer(mob.InstanceID, true));
        Check(e.Hints().GoalZones.Count == 0, "Nullchu still penalized after aggro");
    }

    static void CheckLastSwing(Encounter e, Actor add)
    {
        var other = e.Spawn(0x275E, 2.8f, 8071, 1414);
        e.Cast(add, (uint)AID.W111TonzeSwingAdds, 3, new(-10, 0));
        e.Advance(0.5f);
        e.Cast(other, (uint)AID.W111TonzeSwingAdds, 3, new(10, 0));
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Count == 2, "Lost staggered swings");
        e.Advance(2);
        e.Hit(add, (uint)AID.W111TonzeSwingAdds, add);
        e.Stop(add);
        e.CheckArea(other, 1, [new(10, 12.9f)], [new(10, 13.1f), new(-10, 0)]);
        e.Stop(other);
        e.CheckClear();

        // An add can start its swing before Molech dies and resolve it after the boss leaves combat.
        e.Cast(add, (uint)AID.W111TonzeSwingAdds, 3, new(4, 0));
        var active = e.Module;
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Combat(false);
        e.Advance(2.5f);
        e.CheckArea(add, 0.5f, [new(4, 12.9f)], [new(4, 13.1f)]);
        e.Advance(0.2f);
        Check(e.Areas().Length == 1 && e.Hints().ForbiddenZones.Count == 1, "Late swing expired before its hit");
        e.Hit(add, (uint)AID.W111TonzeSwingAdds, add);
        e.Stop(add);
        e.Advance(0.1f);
        Check(e.Active == null && active.Components.Count == 0, "Idle Adulators kept the encounter active");
    }

    static void CheckCleanup()
    {
        foreach (var exit in new[] { "cancel", "despawn", "switch", "timeout" })
        {
            using var e = Start();
            var add = e.Spawn(0x275E, 2.8f, 8071, 1414);
            e.Cast(add, (uint)AID.ZoomIn, 3, new(12, 0), groundTarget: true);
            e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
            e.Advance(0.1f);
            Check(e.Areas().Length == 1, "Death lost a pending charge");
            switch (exit)
            {
                case "cancel": e.Stop(add); break;
                case "despawn": e.World.Execute(new ActorState.OpDestroy(add.InstanceID)); break;
                case "switch": e.Fate(1422); break;
                case "timeout": e.Advance(4); break;
            }
            e.Advance(0.1f);
            Check(e.Active == null, $"Molech still active after {exit}");
        }
    }
}
