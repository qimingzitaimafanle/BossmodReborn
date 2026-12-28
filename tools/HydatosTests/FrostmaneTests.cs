using BossMod;
using BossMod.Stormblood.Foray.Hydatos.Frostmane;
using static Encounter;

static class FrostmaneTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2761, 8072, 1416, 4.6f);
        var boss = e.Boss;
        e.Fate(1416);
        Check(e.Active == null, "Idle boss activated");
        e.Fate(0);
        e.Combat(true);
        Check(e.Active == null, "Remote encounter suppressed automatic hints");
        e.Fate(1417);
        Check(e.Active == null, "Another FATE activated Frostmane");

        // A player may cross the boundary in either direction during a cast.
        e.Cast(boss, (uint)AID.RipperClaw, 3.5f);
        e.Fate(1416);
        var first = e.Module;
        Check(first is Frostmane && first.Info is { GroupID: 639, NameID: 1416 }, "Incorrect registration");
        e.CheckArea(boss, 3.5f, [new(0, 9.9f), new(4, 4.1f)], [new(0, 10.1f), new(4, 3.9f), new(0, -5)]);
        e.Fate(0);
        Check(e.Active == null && first.Components.Count == 0, "Leaving the FATE retained a live cast");
        e.Fate(1416);
        Check(e.Areas().Length == 1, "Mid-cast re-entry lost or duplicated a cast");
        e.Stop(boss);
        e.CheckClear();
        Check(e.Hints(boss).FindEnemy(boss)?.Priority == 1, "Missing boss priority");
        foreach (var priority in new[] { AIHints.Enemy.PriorityForbidden, AIHints.Enemy.PriorityInvincible, AIHints.Enemy.PriorityPointless })
            Check(e.Hints(boss, priority).FindEnemy(boss)?.Priority == priority, "Restricted target reprioritized");

        e.Cast(boss, (uint)AID.TailSmash, 3.5f, new(3, 0), 180.Degrees());
        e.CheckArea(boss, 3.5f, [new(3, -11.9f), new(7, -4.1f)], [new(3, -12.1f), new(7, -3.9f), new(3, 5)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.HeadDown, 3.5f, new(18, 0), 180.Degrees(), groundTarget: true);
        e.CheckArea(boss, 3.5f, [new(18, 0), new(6, 4.4f), new(10, -4.4f)], [new(-1, 0), new(18.1f, 0), new(5, 4.6f)]);
        e.Hit(boss, (uint)AID.HeadDown, e.Player);
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.HeadDown, 3.5f, new(-12, 16), groundTarget: true);
        e.Fate(0);
        e.Fate(1416);
        e.CheckArea(boss, 3.5f, [new(-12, 16), new(-6, 8)], [new(-13, 17), new(0, 10), new(10, 0)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.TailSwing, 3.5f, new(2, 0));
        e.CheckArea(boss, 3.5f, [new(2, 12.5f)], [new(2, 12.7f)]);
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.StoolPelt, 3, new(-10, 0), groundTarget: true);
        e.CheckArea(boss, 3, [new(-10, 3.9f)], [new(-10, 4.1f), default]);
        e.Stop(boss);
        e.CheckClear();

        e.Cast(boss, (uint)AID.BuildUp, 4);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing Build Up");
        e.CheckClear();
        e.Hit(boss, (uint)AID.BuildUp, boss);
        e.Stop(boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Build Up hint persisted after cast");
        e.World.Execute(new ActorState.OpSizeChange(boss.InstanceID, 6.6f));
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new((uint)SID.PureMuscle, 0, default, boss.InstanceID)));
        var rangeHint = e.Module.CalculateGlobalHints(e.Player).Single();
        e.Hit(boss, (uint)AID.Bloodboil, boss);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 1, new((uint)SID.DamageUp, 0, e.World.FutureTime(60), boss.InstanceID)));
        e.Hit(boss, (uint)AID.AutoAttack, e.Player);
        e.CheckClear();

        // Aim east with a different facing. The charge ends at its ground target.
        e.Cast(boss, (uint)AID.BrutalBeastCharge, 3.5f, new(20, 0), groundTarget: true);
        e.CheckArea(boss, 3.5f, [new(20, 0), new(19.9f, 6.9f), new(9, -6.9f)], [new(20.1f, 0), new(9, 7.1f), new(-1, 0)]);
        e.Hit(boss, (uint)AID.BrutalBeastCharge, e.Player);
        e.Stop(boss);
        e.CheckClear();

        // Both coordinates round down, shifting the rectangle away from its endpoint.
        e.World.Execute(new ActorState.OpMove(boss.InstanceID, new WPos(0.015f, 0.015f).ToVec4()));
        e.Cast(boss, (uint)AID.BrutalBeastCharge, 3.5f, new(16, 12), groundTarget: true);
        e.CheckArea(boss, 3.5f, [new(16, 12), new(8, 6)], [new(16.08f, 12.06f), new(-1, -1)]);
        e.Stop(boss);
        e.CheckClear();

        e.World.Execute(new ActorState.OpMove(boss.InstanceID, new WPos(20, 0).ToVec4()));
        e.Cast(boss, (uint)AID.HeavyTailSwing, 3.5f, boss.Position);
        e.CheckArea(boss, 3.5f, [new(20, 18.5f)], [new(20, 18.7f), default]);
        e.Fate(1417);
        Check(e.Active == null, "Switching FATE failed to release control");
        e.Fate(1416);
        e.CheckArea(boss, 3.5f, [new(20, 18.5f)], [new(20, 18.7f)]);
        var combinedHint = e.Module.CalculateGlobalHints(e.Player).Single();
        Check(combinedHint != rangeHint, "Lost Damage Up on re-entry");
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.HeavyTailSmash, 3.5f, boss.Position, 180.Degrees());
        e.CheckArea(boss, 3.5f, [new(20, -17.9f), new(28, -8.1f)], [new(20, -18.1f), new(28, -7.9f), new(20, 5)]);
        e.Stop(boss);
        e.CheckClear();

        // Big Ripper Claw uses the cast direction, with no extra hitbox range or rear offset.
        e.Cast(boss, (uint)AID.BigRipperClaw, 3.5f, boss.Position, 90.Degrees());
        e.CheckArea(boss, 3.5f, [new(35.9f, 0), new(28, 7.9f), new(28, -7.9f)],
            [new(36.1f, 0), new(28, 8.1f), new(28, -8.1f), new(15, 0), new(20, 5)]);
        e.Fate(0);
        Check(e.Active == null, "Big Ripper Claw outlived the FATE");
        e.Fate(1416);
        e.CheckArea(boss, 3.5f, [new(35.9f, 0)], [new(36.1f, 0), new(15, 0)]);
        e.Hit(boss, (uint)AID.BigRipperClaw, e.Player);
        e.Stop(boss);
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        var damageHint = e.Module.CalculateGlobalHints(e.Player).Single();
        Check(damageHint != combinedHint && damageHint != rangeHint, "Wrong hint after Pure Muscle expired");
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 1, default));
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Expired status retained");
        e.CheckClear();

        var tiger = e.Spawn(0x26B8, 2.5f);
        e.Cast(tiger, (uint)AID.CatchingClaws, 3);
        e.CheckArea(tiger, 3, [new(0, 7.9f)], [new(0, 8.1f), new(4, 3)]);
        e.Cast(tiger, (uint)AID.FrumiousJaws, 4, target: e.Player);
        Check(e.Hints().PredictedDamage.Single().Players[0], "Lost Northern Tiger target");
        e.Cast(tiger, (uint)AID.FrumiousJaws, 4, target: e.Spawn(0, 0.5f, type: ActorType.Player));
        e.CheckClear();
        e.Cast(tiger, (uint)AID.CatchingClaws, 3);
        e.World.Execute(new ActorState.OpDestroy(tiger.InstanceID));
        e.CheckClear();
        e.Combat(false);
        Check(e.Active == null, "Combat reset failed");
        CheckInterruptedSwing();
        Console.WriteLine("Frostmane checks passed");
    }

    static void CheckInterruptedSwing()
    {
        using var e = new Encounter(0x2761, 8072, 1416, 4.6f);
        e.Fate(1416);
        e.Combat(true);
        e.Cast(e.Boss, (uint)AID.TailSwing, 3.5f);
        e.Advance(1);
        var module = e.Module;
        Check(e.Hints().ForbiddenZones.Count == 1, "Tail Swing missing during cast");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Stop(e.Boss);
        e.Advance(0.1f);
        Check(e.Active == null && module.Components.Count == 0, "Interrupted Tail Swing outlived Frostmane");
    }
}
