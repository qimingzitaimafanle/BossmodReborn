using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Daphne;
using static Encounter;

static class DaphneTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2744, 7967, 1417, 6.875f);
        e.Fate(1417);
        e.Combat(true);
        Check(e.Module is Daphne, "Wrong module for Daphne");
        var mob = e.Spawn(0x26BA, 1);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new ActorState.OpCombat(mob.InstanceID, true));
        bool Interrupt() => e.Hints(mob).FindEnemy(mob)!.ShouldBeInterrupted;
        int Notices() => e.Module.CalculateGlobalHints(e.Player).Count;

        // Keep the ambient cone visible even when another party owns the mob.
        e.World.Execute(new ActorState.OpTarget(mob.InstanceID, other.InstanceID));
        e.Cast(mob, (uint)AID.Spiritus, 3, interruptible: true);
        e.CheckArea(mob, 3, [new(0, 4.9f), new(2, 3.6f)], [new(0, 5.1f), new(2, 3.3f)]);
        Check(!Interrupt() && Notices() == 0, "Interrupt requested for a different party");
        e.Cast(mob, (uint)AID.Mutation, 5);
        Check(Notices() == 0, "Unrelated mutation announced");
        e.Cast(mob, (uint)AID.BullersDrop, 3, target: other);
        e.CheckClear();
        Check(Notices() == 0, "Unrelated single-target damage announced");

        e.World.Execute(new ActorState.OpTarget(mob.InstanceID, e.Player.InstanceID));
        e.Cast(mob, (uint)AID.Spiritus, 3, interruptible: true);
        Check(Interrupt() && Notices() == 1, "Missing Spiritus interrupt");
        e.Stop(mob);
        Check(!Interrupt() && Notices() == 0, "Interrupt hint persisted after cancellation");
        e.CheckClear();
        e.Cast(mob, (uint)AID.Spiritus, 3);
        Check(!Interrupt() && e.Areas().Length == 1, "Ignored interruptibility flag or lost cone");

        e.Cast(mob, (uint)AID.Mutation, 5);
        Check(Notices() == 1 && !Interrupt(), "Incorrect Mutation hint");
        e.CheckClear();
        e.Hit(mob, (uint)AID.Mutation, mob);
        e.Stop(mob);
        e.World.Execute(new ActorState.OpSizeChange(mob.InstanceID, 3));
        e.Hit(mob, (uint)AID.AutoAttackMutated, e.Player);
        Check(Notices() == 0, "Mutation or auto-attack left a notice");
        e.CheckClear();

        var member = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, member.InstanceID, false)));
        e.Cast(mob, (uint)AID.BullersDrop, 3, target: member);
        var damage = e.Hints().PredictedDamage.Single();
        Check(damage.Players[1] && damage.Players.NumSetBits() == 1 && damage.Type == AIHints.PredictedDamageType.None &&
            damage.Activation == e.World.FutureTime(2.5), "Wrong Buller's Drop prediction");
        Check(Notices() == 1 && !Interrupt() && e.Areas().Length == 0, "Incorrect Buller's Drop hint");
        e.Cast(e.Boss, (uint)AID.RoilingReach, 4.5f);
        Check(e.Areas().Single().ActorID == e.Boss.InstanceID, "Lost simultaneous boss AOE");
        e.Stop(mob);
        Check(e.Hints().PredictedDamage.Count == 0 && e.Areas().Length == 1, "Clearing add also cleared boss");
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.BullersDrop, 3, target: e.Player);
        e.CheckClear();
        CheckEncounter();
        CheckWildCasts();
        CheckMolePositioning();
        Console.WriteLine("Daphne checks passed");
    }
    static void CheckEncounter()
    {
        using var e = new Encounter(0x2744, 7967, 1417, 6.875f);
        var boss = e.Boss;
        e.Combat(true);
        Check(e.Active == null, "Remote Daphne activated");
        e.Cast(boss, (uint)AID.SpellwindCast, 4);
        e.Fate(1417);
        var helper = e.Spawn(0x276A, 0.5f, 7967, 1417);
        Move(e, e.Player, new(39, 0));
        Check(e.Hints().PredictedDamage.Single().Players[0] && e.Hints().ForbiddenZones.Count == 0,
            "Spellwind should be mitigated in range");
        Move(e, e.Player, new(41, 0));
        e.CheckClear();
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Spellwind warning beyond the helper's range");
        e.Hit(helper, (uint)AID.SpellwindAOE, e.Player);
        e.Stop(boss);
        e.Hit(boss, (uint)AID.AutoAttack1, e.Player);
        e.CheckClear();

        var tentacles = Enumerable.Range(0, 4).Select(_ => e.Spawn(0x276E, 7.2f, 7967, 1417)).ToArray();
        foreach (var arm in tentacles)
            e.Cast(arm, (uint)AID.Upburst, 3.5f, new(10, 0));
        e.Cast(boss, (uint)AID.ChillingGlare, 4);
        Check(e.Hints().ForbiddenDirections.Count == 0, "Gaze beyond its 40y range");
        Move(e, e.Player, new(39, 0));
        var glare = e.Hints();
        Check(glare.ForbiddenDirections.Single().activation == e.World.FutureTime(3.5) && glare.ForbiddenZones.Count == 4 &&
            glare.ForbiddenZones.All(z => z.shapeDistance.Contains(new(10, 7.9f)) && !z.shapeDistance.Contains(new(10, 8.1f))),
            "Gaze and Upburst should coexist");
        foreach (var arm in tentacles)
            e.Stop(arm);
        Check(e.Hints().ForbiddenDirections.Count == 1, "Clearing tentacles cleared the gaze");
        e.Stop(boss);
        Check(e.Hints().ForbiddenDirections.Count == 0, "Stale gaze");

        e.Cast(boss, (uint)AID.RoilingReach, 4.5f, facing: 45.Degrees());
        foreach (var arm in tentacles)
            e.Cast(arm, (uint)AID.Wallop, 4);
        Check(e.Areas().Length == 5 && e.Hints().ForbiddenZones.Count == 5, "Overlapping Wallop and cross lost");
        foreach (var arm in tentacles)
        {
            var lane = e.Areas().Single(a => a.ActorID == arm.InstanceID);
            Check(lane.Check(new(3.4f, 49.9f)) && !lane.Check(new(3.6f, 2)) && !lane.Check(new(0, 50.1f)), "Incorrect Wallop");
            e.Stop(arm);
        }
        e.CheckArea(boss, 4.5f, [new(22, 22), new(-22, 22), new(5, -5)], [new(23, 23), new(12, 0)]);
        e.Stop(boss);
        Move(e, e.Player, default);
        CheckStack(e, tentacles[0]);
        CheckAmbient(e);
        e.Fate(1418);
        Check(e.Active == null, "Daphne continued after a FATE change");
    }
    static void Move(Encounter e, Actor a, WPos p) => e.World.Execute(new ActorState.OpMove(a.InstanceID, p.ToVec4()));
    static void CheckStack(Encounter e, Actor tentacle)
    {
        var outsider = e.Spawn(0, 0.5f, type: ActorType.Player);
        var helper = e.Spawn(0x276B, 0.5f, 7967, 1417);
        var stack = e.Module.Components.OfType<GenericStackSpread>().Single();
        void Mark(Actor a) => e.World.Execute(new ActorState.OpIcon(a.InstanceID, (uint)IconID.Stackmarker, a.InstanceID));

        Move(e, outsider, new(14, 0));
        e.Cast(e.Boss, (uint)AID.NetherwaterVisual, 6);
        e.Advance(0.5f);
        Mark(outsider);
        var initial = e.Hints();
        var zone = initial.ForbiddenZones.Single();
        var route = NavigationDecision.Build(new(), e.World.CurrentTime, initial, e.Player);
        Check(stack.Stacks.Single().Target == outsider && zone.activation == e.World.FutureTime(5.9) &&
            initial.PredictedDamage.Single().Activation == zone.activation && zone.shapeDistance.Contains(new(7.9f, 0)) &&
            !zone.shapeDistance.Contains(new(8.1f, 0)) && route.Destination is { } p && p.InCircle(outsider.Position, 6),
            "Missing reachable solo stack with a non-party player");
        e.Cast(tentacle, (uint)AID.Upburst, 3.5f, outsider.Position);
        Check(e.Hints().ForbiddenZones.Single().shapeDistance.Contains(outsider.Position), "Stack overrode an earlier Upburst");
        e.Stop(tentacle);
        Move(e, outsider, new(50, 0));
        e.CheckClear();
        Move(e, outsider, new(14, 0));
        Move(e, e.Player, new(12, 0));
        e.Advance(5);
        e.Hit(e.Boss, (uint)AID.NetherwaterVisual, e.Boss);
        e.Stop(e.Boss);
        e.Cast(tentacle, (uint)AID.Wallop, 4, new(-10, 0));
        Check(e.Hints().ForbiddenZones.Count == 2 && stack.Stacks.Count == 1, "Netherwater lost before the helper hit");
        e.Advance(0.95f);
        e.Hit(helper, (uint)AID.Netherwater, outsider);
        Check(stack.Stacks.Count == 0 && e.Hints().ForbiddenZones.Count == 1, "Helper removed the wrong hazard");
        e.Stop(tentacle);
        e.CheckClear();

        Mark(e.Player);
        Check(e.Hints().PredictedDamage.Single().Players[0] && e.Hints().ForbiddenZones.Count == 0, "Incorrect own stack");
        e.Advance(7);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.NetherwaterVisual, 6);
        Mark(outsider);
        e.Stop(e.Boss);
        Check(stack.Stacks.Count == 0, "Interrupted Netherwater persisted");
        Mark(outsider);
        e.World.Execute(new ActorState.OpDead(outsider.InstanceID, true));
        e.Advance(0.1f);
        Check(stack.Stacks.Count == 0, "Dead stack target retained");
        e.CheckClear();
    }
    static void CheckWildCasts()
    {
        using var e = new Encounter(0x2744, 7967, 1417, 6.875f);
        var first = e.Spawn(0x26BD, 1.4f, 8042);
        var second = e.Spawn(0x26BD, 1.4f, 8042);
        var mantis = e.Spawn(0x26BB, 1.8f, 8040);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        int Notices() => e.Module.CalculateGlobalHints(e.Player).Count;
        e.Fate(1417);
        e.Combat(true);
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, other.InstanceID));
        Move(e, first, new(8, 0));
        e.Cast(first, (uint)AID.MoleAWhack, 3, new(5, 0));
        Move(e, first, new(11, 0));
        e.CheckArea(first, 3, [new(-0.9f, 0), new(5, 5.9f)], [new(-1.1f, 0), new(5, 6.1f)]);
        e.Cast(second, (uint)AID.MoleAWhack, 3, new(-5, 0));
        var arms = Enumerable.Range(0, 4).Select(_ => e.Spawn(0x276E, 7.2f, 7967, 1417)).ToArray();
        for (var i = 0; i < arms.Length; ++i)
            e.Cast(arms[i], (uint)(i < 2 ? AID.Upburst : AID.Wallop), i < 2 ? 3.5f : 4);
        Check(e.Areas().Length == 6 && e.Hints().ForbiddenZones.Count == 6, "Overlapping wild casts or tentacles lost");
        e.Stop(first);
        Check(e.Areas().Length == 5 && e.Areas().Any(z => z.ActorID == second.InstanceID), "Cancelled the wrong mole");
        foreach (var arm in arms)
            e.Stop(arm);
        Move(e, e.Player, new(31.1f, 0));
        e.CheckClear();
        Move(e, e.Player, new(30.9f, 0));
        e.CheckArea(second, 3, [default], [new(1.1f, 0)]);
        e.Hit(second, (uint)AID.MoleAWhack, second);
        e.Stop(second);
        e.CheckClear();

        e.Cast(first, (uint)AID.HeadButt, 3, facing: 90.Degrees());
        Check(e.Areas().Length == 1, "Cone crossing the arena edge hidden");
        Move(e, e.Player, new(-31, 0));
        e.CheckClear();
        Move(e, e.Player, default);
        e.CheckArea(first, 3, [new(5.9f, 0), new(2, 3.4f)], [new(6.1f, 0), new(2, 3.6f), new(-1, 0)]);
        e.Stop(first);
        e.Cast(first, (uint)AID.MoleMutation, 5);
        Check(Notices() == 0, "Unrelated mole mutation announced");
        e.Stop(first);
        e.World.Execute(new ActorState.OpTarget(first.InstanceID, e.Player.InstanceID));
        e.Cast(first, (uint)AID.MoleMutation, 5);
        Check(Notices() == 1, "Missing mole mutation");
        e.Stop(first);
        e.World.Execute(new ActorState.OpSizeChange(first.InstanceID, 8.7f));
        e.Cast(first, (uint)AID.Trounce, 3.5f);
        e.CheckArea(first, 3.5f, [new(0, 19.9f), new(2, 3.6f)], [new(0, 20.1f), new(2, 3.4f), new(0, -1)]);
        e.Stop(first);
        e.World.Execute(new ActorState.OpTarget(mantis.InstanceID, e.Player.InstanceID));
        e.Cast(mantis, (uint)AID.MantisMutation, 5);
        Check(Notices() == 1, "Missing mantis mutation");
        e.Stop(mantis);
        e.World.Execute(new ActorState.OpSizeChange(mantis.InstanceID, 3.3f));
        e.Cast(mantis, (uint)AID.StandingChineMutated, 3, target: other);
        e.CheckClear();
        e.Cast(mantis, (uint)AID.StandingChineMutated, 3, target: e.Player);
        Check(e.Hints().PredictedDamage.Single().Activation == e.World.FutureTime(2.5), "Wrong mutated Standing Chine timing");
        e.Cast(mantis, (uint)AID.Puncture, 3, facing: 90.Degrees());
        e.CheckArea(mantis, 3, [new(6.9f, 1.4f)], [new(7.1f, 0), new(2, 1.6f), new(-1, 0)]);
        e.Stop(mantis);
        e.CheckClear();
    }

    static void CheckMolePositioning()
    {
        using var e = new Encounter(0x2744, 7967, 1417, 6.875f);
        e.Fate(1417);
        e.Combat(true);
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        var helper = e.Spawn(0x276B, 0.5f, 7967, 1417);
        var arm = e.Spawn(0x276E, 7.2f, 7967, 1417);
        var small = e.Spawn(0x26BD, 1.4f, 8042);
        var large = e.Spawn(0x26BD, 8.7f, 8042);
        Move(e, small, new(5, 0));
        Move(e, large, new(13, 0));
        foreach (var mole in new[] { small, large })
        {
            e.World.Execute(new ActorState.OpCombat(mole.InstanceID, true));
            e.World.Execute(new ActorState.OpTarget(mole.InstanceID, other.InstanceID));
        }
        var hints = e.Hints(small);
        var cost = hints.GoalZones.Single();
        Check(hints.ForbiddenZones.Count == 0 && hints.FindEnemy(small)!.Priority == AIHints.Enemy.PriorityUndesirable &&
            cost(default) == -0.5f && cost(new(-1.3f, 0)) < 0 && cost(new(-1.5f, 0)) == 0 && cost(new(26.6f, 0)) < 0 &&
            cost(new(26.8f, 0)) == 0, "Wrong splash cost, range or target priority");
        hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 9.875f));
        var route = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(route.Destination is { } melee && melee.InCircle(default, 9.875f) && cost(melee) == 0, "No clear melee alternative");
        e.Cast(arm, (uint)AID.Upburst, 3.5f, new(-4, 0));
        var dodge = e.Hints();
        dodge.AddForbiddenZone(new SDInvertedCircle(new(7, 0), 1.5f), e.World.FutureTime(3));
        route = NavigationDecision.Build(new(), e.World.CurrentTime, dodge, e.Player);
        Check(route.Destination is { } only && only.InCircle(new(7, 0), 1.5f) && cost(only) < 0, "Splash cost blocked the only escape");
        e.Stop(arm);
        Move(e, other, new(12, 0));
        e.World.Execute(new ActorState.OpIcon(other.InstanceID, (uint)IconID.Stackmarker, other.InstanceID));
        var stack = e.Hints();
        Check(stack.GoalZones.Count == 0 && stack.ForbiddenZones.Single().shapeDistance.Contains(default), "Moles competed with Netherwater");
        e.Cast(small, (uint)AID.MoleAWhack, 3, other.Position);
        Check(e.Hints().ForbiddenZones.Single().shapeDistance.Contains(other.Position), "Stack overrode an earlier Mole-a-whack");
        e.Stop(small);
        e.Hit(helper, (uint)AID.Netherwater, other);
        Check(e.Hints().GoalZones.Count == 1, "Mole preference did not resume after Netherwater");
        e.World.Execute(new ActorState.OpIcon(e.Player.InstanceID, (uint)IconID.Stackmarker, e.Player.InstanceID));
        Check(e.Hints().GoalZones.Count == 0, "Own stack still affected by mole positioning");
        e.Hit(helper, (uint)AID.Netherwater, e.Player);
        e.World.Execute(new ActorState.OpAggroPlayer(large.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(small.InstanceID, e.Player.InstanceID));
        Check(e.Hints().GoalZones.Count == 0, "Already engaged moles still affected positioning");
        e.CheckClear();
    }

    static void CheckAmbient(Encounter e)
    {
        var mantis = e.Spawn(0x26BB, 1.8f, 8040);
        var squib = e.Spawn(0x26BC, 1.32f, 8041);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new ActorState.OpCombat(mantis.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(mantis.InstanceID, other.InstanceID));
        e.Cast(mantis, (uint)AID.StandingChine, 2, target: other);
        Check(e.Hints(mantis).FindEnemy(mantis)?.Priority == AIHints.Enemy.PriorityUndesirable &&
            e.Hints(e.Boss, AIHints.Enemy.PriorityForbidden).FindEnemy(e.Boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Daphne promoted an unrelated or forbidden enemy");
        e.CheckClear();
        e.Stop(mantis);
        e.World.Execute(new ActorState.OpTarget(mantis.InstanceID, e.Player.InstanceID));
        e.Cast(mantis, (uint)AID.StandingChine, 2, target: e.Player);
        Check(e.Hints(mantis).FindEnemy(mantis)?.Priority == 0 && e.Hints().PredictedDamage.Single().Players[0],
            "Missing personal Standing Chine");
        e.Stop(mantis);
        Move(e, e.Player, new(45, 0));
        e.Cast(squib, (uint)AID.Rush, 2.5f, facing: 90.Degrees());
        e.CheckClear();
        Move(e, e.Player, new(38, 16));
        e.CheckClear();
        Move(e, e.Player, new(38, 10));
        Check(e.Areas().Length == 1, "Rush clipping the edge of the arena was hidden");
        Move(e, e.Player, new(8, 0));
        e.CheckArea(squib, 2.5f, [new(9.9f, 1.4f)], [new(10.1f, 0), new(4, 1.6f), new(-1, 0)]);
        e.Stop(squib);
        e.CheckClear();
    }
}
