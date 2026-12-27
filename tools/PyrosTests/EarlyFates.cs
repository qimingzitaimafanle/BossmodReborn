using BossMod;
using BossMod.Components;
using static Encounter;

static partial class PyrosTests
{
    private static void Leucosia()
    {
        using var e = new Encounter(0x2491);
        var helper = e.Spawn(0x254F);
        var march = e.Module.FindComponent<GenericForcedMarch>()!;
        // The player travels ~14y by the spout snapshot. The end of the full 18y march is safe.
        e.Cast(13253, 6.9f, helper, origin: new(0, 8));
        e.Cast(13254, 4);
        var forward = march.ForcedMovements(e.Player).Single();
        var avoid = e.AI().ForbiddenDirections.Single();
        Check(forward.to.Z > 17 && !e.AOEs().Single().Check(forward.to)
            && march.DestinationUnsafe(0, e.Player, forward.to) && Math.Abs(avoid.center.Rad) < 0.01f, "Spout during march");
        e.Finish();
        Check(!march.HasForcedMovements(e.Player), "Interrupted march");
        e.Cast(13255, 4);
        Check(march.ForcedMovements(e.Player).Single().to.Z < -17 && Math.Abs(e.AI().ForbiddenDirections.Single().center.Rad) > 3,
            "Retreat reverses the forbidden facing");
        e.Advance(4);
        e.Hit(13255);
        e.Finish();
        e.Advance(0.55);
        e.Status(1257, 3, 2);
        e.Status(1257, 2.95, 2);
        Check(march.NumActiveForcedMarches == 1 && march.ForcedMovements(e.Player).Count == 1
            && e.AI().ForbiddenDirections.Count == 0, "Status replaces prediction even on refresh");
        // The model still faces forward while the first retreat steps already move backward.
        e.World.Execute(new ActorState.OpMove(e.Player.InstanceID, new(0, 0, -0.25f, 0)));
        var hints = new BossComponent.TextHints();
        march.AddHints(0, e.Player, hints);
        Check(hints.Count == 0, "Retreat moves away from the forward spout during the turn");
        e.Finish(helper);
        e.Cast(13253, 2.3f, helper, origin: new(0, -14));
        march.AddHints(0, e.Player, hints);
        Check(hints.Count == 1, "Retreat into a spout is dangerous before the model turns");
        e.Status(0);
        e.Finish(helper);
        Check(!march.HasForcedMovements(e.Player), "March status loss");
        e.Cast(13254, 4);
        e.Hit(13254);
        e.Finish();
        e.Advance(6);
        Check(!march.HasForcedMovements(e.Player), "Resisted march");
        e.Cast(13264, 8, helper, e.Player);
        Check(e.Module.FindComponent<GenericStackSpread>()!.Stacks.Single().Radius == 6, "Bad Water stack");
    }

    private static void Flauros()
    {
        using var e = new Encounter(0x248E);
        e.Cast(13410, 4);
        Check(e.AI().ForbiddenDirections.Count == 1, "Erratic Blaster gaze");
        e.Finish();
        e.Cast(13409, 3, rotation: 90.Degrees());
        Check(e.Knockback() is { Distance: 12, Kind: GenericKnockback.Kind.DirForward }
            && e.AOEs().Single().Check(new(31, 0)) && !e.AOEs().Single().Check(new(31, 6)), "Wild Charge");
        e.Finish();
        e.Cast(13407, 5, target: e.Player);
        Check(e.Module.FindComponent<GenericStackSpread>()!.Stacks.Single().Target == e.Player, "Electrification");
    }

    private static void Sophist()
    {
        using var e = new Encounter(0x2489);
        var add = e.Spawn(0x2595);
        e.Cast(13727, 3);
        var claw = e.AOEs().Single();
        Check(claw.Check(new(4, 5)) && !claw.Check(new(5, 4)), "Ripper Claw arc");
        e.Cast(13731, 3, add, origin: new(-12, 0));
        e.Finish();
        Check(e.AOEs().Single().Check(new(-7, 0)), "Audience ground circle");
        var second = e.Spawn(0x2595);
        e.Cast(13729, 3, second, rotation: 90.Degrees());
        e.Cast(13728, 4);
        var finish = e.World.FutureTime(3);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.25);
        Check(e.AI().PredictedDamage.Count == 0 && e.AOEs().Length == 2 && e.AOEs().All(a => a.Activation == finish),
            "Fireball and Head Down keep their deadlines, the dead boss's Bone Shaker is dropped");
        e.World.Execute(new ActorState.OpDead(add.InstanceID, true));
        e.Advance(0.1);
        Check(e.AOEs().Single().Check(new(10, 0)), "Dead Audience drops only its own lingering cast");
        e.Hit(13729, second);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Resolved casts cannot keep Sophist active even if the cast bar remains");
    }

    private static void Graffiacane()
    {
        using var e = new Encounter(0x2487);
        e.Cast(13558, 5, target: e.Player);
        Check(e.AI().ForbiddenZones.Single().shapeDistance.Contains(new(0, 5)), "Tag target kites");
        e.Finish();
        e.Status(562, 15);
        Check(e.AI().ForbiddenZones.Count == 1, "Prey after Tag");
        e.Status(0);
        Check(e.AI().ForbiddenZones.Count == 0, "Prey removed");
        e.Hit(13559, target: e.Player);
        for (var i = 0; i < 8; ++i)
        {
            var delay = i == 0 ? 2 : 1.56;
            Check(e.AI().PredictedDamage.Single().Activation == e.World.FutureTime(delay), $"Slapstick {i + 1}");
            e.Advance(delay);
            e.Hit(13557);
        }
        Check(e.AI().PredictedDamage.Count == 0, "Slapstick resolved");
        e.Hit(13559, target: e.Player);
        e.Advance(4);
        Check(e.AI().PredictedDamage.Count == 0, "Slapstick timeout");
        Valkings();
        LingeringHeatGaze();
    }

    private static void Valkings()
    {
        using var e = new Encounter(0x2487);
        var first = e.Spawn(0x24E8, pos: new(5.4f, 0));
        first.HitboxRadius = 0.5f;
        var second = e.Spawn(0x24E8, pos: new(-8, 0));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        Check(e.AI().GoalZones.Count == 0, "No steering outside the FATE");
        e.World.Execute(new ClientState.OpActiveFateChange(new(1391, default, 30, 0, 0, 0)));
        var hints = e.AI();
        Check(hints.ForbiddenZones.Count == 0 && hints.ForcedDestination == null && hints.ForcedMovement == null && hints.ForcedTarget == null,
            "Nearby Valkings must not block movement or force targeting");
        Check(hints.GoalZones.Sum(g => g(default)) < hints.GoalZones.Sum(g => g(new(-1, 0)))
            && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1, "Avoid 5y splash including the enemy hitbox");
        var route = BossMod.Pathfinding.NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(route.Destination is { } dest && !AIHints.TargetInAOECircle(first, dest, 5) && !AIHints.TargetInAOECircle(second, dest, 5),
            "A nearby splash-free position is reachable");
        hints.AddForbiddenZone(new SDInvertedCircle(first.Position, 2f), e.World.FutureTime(3));
        route = BossMod.Pathfinding.NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(route.Destination is { } escape && escape.InCircle(first.Position, 2f), "A real hazard takes priority over avoiding splash");
        e.World.Execute(new ActorState.OpCombat(first.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, 100));
        Check(e.AI().GoalZones.Sum(g => g(default)) < 0, "Fighting another group does not make a Valking safe to hit");
        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, e.Player.InstanceID));
        e.World.Execute(new ActorState.OpDead(second.InstanceID, true));
        Check(e.AI().GoalZones.Count == 0 && e.Module.CalculateHintsForRaidMember(0, e.Player).Single().Item1.Contains("mitigate"),
            "Warn for actual attackers without kiting them or dead mobs");
        e.World.Execute(new ActorState.OpDead(second.InstanceID, false));
        e.Cast(13796, 3, first, origin: new(3, 0));
        var axe = e.AOEs().Single();
        Check(axe.Origin == new WPos(3, 0) && axe.Check(new(3, 4.4f)) && !axe.Check(new(3, 4.6f))
            && axe.Check(new(4.9f, 2)) && !axe.Check(new(5.1f, 2)), "Raging Axe uses the cast location and 4.5y 90-degree cone");
        e.Cast(13796, 3.6f, second);
        e.Cast(13558, 5, target: e.Player);
        var zones = e.AI().ForbiddenZones;
        Check(zones.Count == 3 && zones.Any(z => z.activation == e.World.FutureTime(3))
            && zones.Any(z => Math.Abs((z.activation - e.World.FutureTime(3.6)).TotalSeconds) < 0.001),
            "Both Raging Axes and Tag remain hard hazards");
        e.Finish(first);
        e.World.Execute(new ActorState.OpDestroy(second.InstanceID));
        Check(e.AI().ForbiddenZones.Count == 1 && e.AOEs().Length == 0, "Cancelled and despawned axes clear independently");
    }

    private static void LingeringHeatGaze()
    {
        using var e = new Encounter(0x2487);
        var a = e.Spawn(0x258C);
        var b = e.Spawn(0x258D);
        e.Cast(13553, 3, a);
        e.Advance(0.5);
        e.Cast(13553, 3, b);
        var expected = e.AOEs().Select(c => c.Activation).ToArray();
        e.Cast(13554, 3);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(e.Boss.InstanceID, false));
        e.Advance(1);
        Check(e.Manager.ActiveModule == e.Module && e.AI().ForbiddenZones.Select(z => z.activation).SequenceEqual(expected),
            "Only the two add casts survive boss death, without restarting their timers");
        e.Finish(a);
        e.Advance(0.1);
        Check(e.AOEs().Single().ActorID == b.InstanceID, "Second cone survives the first cast end");
        e.Finish(b);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Return to generic avoidance after the last cone");

        using var timeout = new Encounter(0x2487);
        timeout.Cast(13648, 3, timeout.Spawn(0x258C));
        timeout.World.Execute(new ActorState.OpDead(timeout.Boss.InstanceID, true));
        timeout.Advance(0.1);
        Check(timeout.AOEs().Single().Check(new(0, 7)), "An add donut can also linger");
        timeout.Advance(4);
        Check(timeout.Module.StateMachine.ActiveState == null, "Lost add cast end cannot keep the module alive");
    }

    private static void Askalaphos()
    {
        using var e = new Encounter(0x248A);
        var wind = e.Spawn(0x2568);
        var water = e.Spawn(0x2560);
        e.Cast(13330, 4.5f, target: e.Player);
        e.Cast(13339, 3, water, e.Player);
        e.Cast(13333, 3.5f, wind, rotation: 90.Degrees());
        var markers = e.Module.Components.OfType<GenericStackSpread>().ToArray();
        Check(markers.SelectMany(c => c.Stacks).Single().Radius == 6 && markers.SelectMany(c => c.Spreads).Single().Radius == 8,
            "Gravity and Water III");
        Check(e.AOEs().Single().Check(new(40, 0)), "Ruffle lane");
    }

    private static void GrandDukeBatym()
    {
        using var e = new Encounter(0x248B);
        e.Cast(13354, 8, target: e.Player);
        e.Cast(13357, 5, e.Spawn(0x2564));
        Check(e.Module.FindComponent<GenericStackSpread>()!.Stacks.Single().Target == e.Player
            && e.AOEs().Single().Check(new(0, 51)), "Gale stack and Dark II cone");
    }

    private static void Aetolus()
    {
        using var e = new Encounter(0x248F);
        e.Cast(13843, 8, target: e.Player);
        var cloud = e.Spawn(0x259C, pos: new(0, 15));
        e.Cast(13836, 5, cloud);
        Check(e.Module.FindComponent<GenericStackSpread>()!.Stacks.Single().Radius == 6
            && e.AOEs().Single().Check(new(0, 8)), "Levinspitter stack and Thunderhead");
        var other = e.Spawn(0x259C, pos: new(0, -15));
        e.Cast(13836, 5, other);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(1);
        Check(e.AI().ForbiddenZones.Count == 2 && e.Module.FindComponent<GenericStackSpread>() == null,
            "Only Thunderheads linger after Aetolus dies");
        e.Finish(cloud);
        e.Advance(0.2);
        Check(e.AOEs().Single().ActorID == other.InstanceID, "Independent Thunderhead cancellation");
        e.World.Execute(new ActorState.OpDestroy(other.InstanceID));
        e.Advance(0.2);
        Check(e.Module.StateMachine.ActiveState == null, "Last Thunderhead despawn ends the phase");
    }

    private static void Lesath()
    {
        using var e = new Encounter(0x2483);
        var helper = e.Spawn(0x25A0);
        e.Cast(13881, 3.8f, helper, origin: new(0, 24));
        e.Cast(13875, 2, origin: new(0, -2));
        var kb = e.Knockback();
        Check(kb.Distance == 18 && kb.Origin == new WPos(0, -2), "Flying Press origin");
        var projected = e.AI().ForbiddenZones.Single(z => z.activation == kb.Activation).shapeDistance;
        Check(projected.Contains(new(0, 6)) && !projected.Contains(new(6, -2)) && !projected.Contains(new(0, 55)), "Magma landing");
        e.Status(1209, 6);
        Check(e.AI().ForbiddenZones.Count == 1, "Arm's Length leaves just the Magma circle");
        e.Finish();
        e.Finish(helper);
        e.Cast(13878, 2.8f, rotation: 180.Degrees());
        Check(e.AOEs().Single().Check(new(0, -10)) && !e.AOEs().Single().Check(new(0, 10)), "Rear Molten Silk");
        BirdEaters();
    }

    private static void BirdEaters()
    {
        using var e = new Encounter(0x2483);
        var first = e.Spawn(0x24F4, pos: new(7, 0));
        first.HitboxRadius = 2.4f;
        e.World.Execute(new ClientState.OpActiveFateChange(new(1395, default, 30, 0, 0, 0)));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var ai = e.AI();
        Check(ai.ForbiddenZones.Count == 0 && ai.GoalZones.Sum(g => g(default)) < ai.GoalZones.Sum(g => g(new(-1, 0))),
            "The bird eater hitbox counts toward incidental damage range without blocking escape");
        e.World.Execute(new ActorState.OpAggroPlayer(first.InstanceID, true));
        Check(e.AI().GoalZones.Count == 0, "No spacing penalty for an engaged bird eater");

        var second = e.Spawn(0x24F4, pos: new(-5, 0));
        e.Cast(13912, 3, first, origin: new(5, 0), rotation: -90.Degrees());
        e.Cast(13912, 3, second, rotation: 90.Degrees());
        var cone = e.AOEs().Single(a => a.ActorID == first.InstanceID);
        Check(cone.Check(new(-7.3f, 0)) && !cone.Check(new(-7.5f, 0))
            && cone.Check(new(0, 4.8f)) && !cone.Check(new(0, 5.4f)), "Deadly Thrust uses the cast direction, origin and 12.4y reach");
        Check(e.AI().ForbiddenZones.Count(z => z.shapeDistance.Contains(default)) == 2, "Overlapping Deadly Thrusts");
        e.Finish(first);
        Check(e.AOEs().Single().ActorID == second.InstanceID, "Interrupted thrust clears independently");
        e.Finish(second);

        e.Cast(14035, 3, first, origin: new(1, 0));
        var web = e.AOEs().Single();
        Check(web.Check(new(2.9f, 17.3f)) && !web.Check(new(3.1f, 8)) && !web.Check(new(1, 17.5f)) && !web.Check(new(1, -1)),
            "Silkscreen is a 17.4y by 4y rectangle starting at the cast location");
        e.Cast(13881, 4, e.Spawn(0x25A0), origin: new(0, 21));
        e.Cast(13875, 2);
        ai = e.AI();
        Check(ai.ForbiddenZones.Count == 3 && ai.PredictedDamage.Count == 1 &&
            ai.ForbiddenZones.Single(z => z.activation == e.Knockback().Activation).shapeDistance.Contains(new(0, 3)),
            "Silkscreen, Magma, and the projected Flying Press landing coexist");
        e.Finish();
        Check(e.AI().ForbiddenZones.Count == 2, "Silkscreen persists after Flying Press");
        e.World.Execute(new ActorState.OpDestroy(first.InstanceID));
        Check(e.AI().ForbiddenZones.Count == 1, "Removing a bird eater leaves the Magma cast intact");
    }

    private static void Eldthurs()
    {
        using var e = new Encounter(0x2484);
        var slime = e.Spawn(0x255A, pos: new(0, 6));
        e.Cast(13303, 4);
        Check(e.Knockback().Distance == 20 && e.AOEs().Length == 1, "Slime predictions do not constrain AI");
        e.Finish();
        e.Cast(13308, 2, slime, origin: new(0, 17));
        Check(e.AOEs().Single().Check(new(0, 10)), "Detonation uses actual landing");
        e.Finish(slime);
        e.Cast(13306, 4);
        Check(e.AI().PredictedDamage.Single().Activation == e.World.FutureTime(5.05), "Fiery Sneeze visual");
        e.Hit(13306);
        e.Finish();
        Check(e.AI().PredictedDamage.Count == 1, "Fiery Sneeze pending");
        e.Hit(13307, e.Spawn(0x2559));
        Check(e.AI().PredictedDamage.Count == 0, "Fiery Sneeze helper");
    }

    private static void Iris()
    {
        using var e = new Encounter(0x2492);
        e.Cast(13653, 4);
        var ring = e.AOEs().Single();
        Check(!ring.Check(new(0, 7)) && ring.Check(new(0, 9)), "Electric Whorl inner safe zone");
        e.Finish();
        e.Cast(13656, 2, e.Spawn(0x2590, pos: new(-5, 0)), origin: new(14, 0));
        var charge = e.AOEs().Single();
        Check(charge.Check(new(13, 0)) && !charge.Check(new(15, 0)) && !charge.Check(new(0, 3)), "Rainbow Drop charge endpoint");
        var swallow = e.Spawn(0x24FA);
        swallow.HitboxRadius = 2;
        e.Cast(13921, 3, swallow, rotation: 90.Degrees());
        var jet = e.AOEs().Single(a => a.ActorID == swallow.InstanceID);
        Check(jet.Check(new(14.9f, 2.9f)) && !jet.Check(new(15.1f, 0)) && !jet.Check(new(8, 3.1f)) && !jet.Check(new(-1, 0)),
            "Northern swallow Hydrocannon is a 15x6 rectangle independent of hitbox size");
        e.Finish(swallow);
        Check(e.AOEs().Length == 1, "Swallow interruption keeps the NM charge");
    }

    private static void Discharge()
    {
        using var e = new Encounter(0x248C);
        var previous = e.Spawn(0x2586);
        e.Cast(13539, 5, previous);
        e.Advance(1);
        var first = e.Spawn(0x2586, pos: new(4, 0));
        var second = e.Spawn(0x2586, pos: new(6, 1));
        e.Hit(13538);
        var impact = e.World.FutureTime(13);
        e.Advance(0.25);
        Check(e.AOEs().Single().ActorID == previous.InstanceID, "No Iron Kiss preview with an incomplete batch");
        var third = e.Spawn(0x2586, pos: new(0, 20));
        Check(e.AOEs().Single().ActorID == previous.InstanceID && e.AI().ForbiddenZones.Count == 1, "A preview never hides an existing cast");
        e.Finish(previous);
        e.Advance(3);
        e.Spawn(0x2586);
        var preview = e.AOEs();
        Check(preview.Length == 3 && preview.All(a => !a.Risky && a.Activation == impact) && e.AI().ForbiddenZones.Count == 0,
            "Only the three Discharge helpers preview circles, without forcing movement");
        Check(preview.Single(a => a.ActorID == third.InstanceID).Check(new(0, 26.9f)) && !preview.Any(a => a.Check(new(0, 27.1f))),
            "Iron Kiss preview location and range");
        e.Advance(4.75);
        e.Cast(13539, 5, first, origin: new(4.02f, 0));
        e.Cast(13539, 5, second);
        e.Cast(13539, 5, third);
        e.Advance(0.1);
        Check(e.AOEs().Length == 3 && e.AI().ForbiddenZones.Count == 3 && e.AOEs().Single(a => a.ActorID == first.InstanceID).Origin == new WPos(4.02f, 0),
            "Actual casts replace all previews and use the recorded ground targets");
        e.Finish(first);
        e.Finish(second);
        e.Finish(third);
        Check(e.AOEs().Length == 0, "No predictions after interrupted casts");

        e.Hit(13538);
        e.Spawn(0x2586);
        e.Spawn(0x2586);
        var lost = e.Spawn(0x2586);
        e.Advance(1);
        e.World.Execute(new ActorState.OpDead(lost.InstanceID, true));
        Check(e.AOEs().Length == 0, "Discard the preview when a helper dies");
        e.Advance(9);
        e.Hit(13538);
        for (var i = 0; i < 3; ++i)
            e.Spawn(0x2586);
        e.Advance(8.6);
        Check(e.AOEs().Length == 0, "Missing casts expire the Discharge preview");

        e.Hit(13538);
        for (var i = 0; i < 3; ++i)
            e.Spawn(0x2586);
        e.Advance(0.1);
        Check(e.AOEs().Length == 3, "A later Discharge starts a new preview");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Discharge previews do not keep the module active");
    }

    private static void LamebrixStrikebocks()
    {
        Discharge();
        using var e = new Encounter(0x248C);
        var helper = e.Spawn(0x2586);
        e.Hit(6841, helper);
        Check(e.AOEs().Length == 0, "Unrelated helper signal");
        foreach (var (signal, damage) in new[] { (6840u, 13534u), (6841u, 13535u) })
        {
            e.Cast(13541, 4);
            e.Advance(1);
            e.Hit(signal, helper);
            var aoe = e.AOEs().Single();
            Check(aoe.Activation == e.World.FutureTime(4.16) && aoe.Check(new(1, 0)) == (signal == 6841)
                && aoe.Check(new(20, 0)) == (signal == 6840) && e.Knockback().Distance == 10, "Plannyplot selection");
            e.Hit(13541);
            e.Finish();
            Check(e.AOEs().Length == 1, "Delayed Plannyplot");
            e.Hit(damage);
            Check(e.AOEs().Length == 0, "Plannyplot resolved");
        }
        e.Cast(13541, 4);
        e.Hit(6841, helper);
        e.Finish();
        Check(e.AOEs().Length == 0, "Plannyplot interruption");
        var mob = e.Spawn(0x24FC, pos: new(8.6f, 0));
        mob.HitboxRadius = 3.7f;
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ClientState.OpActiveFateChange(new(1398, default, 30, 0, 0, 0)));
        Check(e.AI().GoalZones.Sum(g => g(default)) < 0 && e.AI().ForbiddenZones.Count == 0, "Large escapee hitbox extends splash risk");
        mob.FateID = 1398;
        e.Cast(13923, 3, mob);
        Check(e.AOEs().Length == 0 && e.AI().GoalZones.Count == 0, "Ignore a different FATE assignment");
        e.Finish(mob);
        mob.FateID = 0;
        e.Cast(13923, 3, mob, origin: new(-6, -1));
        Check(e.AOEs().Single().Check(new(-6, 3.9f)) && !e.AOEs().Single().Check(new(-6, 4.1f)),
            "Thunder III uses the ground target and 5y radius");
        e.Finish(mob);
        var drill = e.Spawn(0x2587);
        var bomb = e.Spawn(0x2587);
        e.Cast(13544, 3, drill);
        e.Advance(2.5);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        e.Cast(13545, 3, bomb, origin: new(0, 7));
        e.Finish(drill);
        e.Advance(0.5);
        Check(e.AOEs().Single().ActorID == bomb.InstanceID && e.AI().GoalZones.Count == 0,
            "Late Bomb Spread overlaps Drill Cannons after boss death without extending pull avoidance");
        e.Finish(bomb);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Vangob casts completed");
    }
}
