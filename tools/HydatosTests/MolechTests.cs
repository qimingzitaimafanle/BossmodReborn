using BossMod;
using BossMod.Components;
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
