using BossMod;
using BossMod.Stormblood.Foray.Hydatos.Leuke;
using static Encounter;
static class LeukeTests
{
    public static void Run()
    {
        using var e = new Encounter(0x273C, 8068, 1419, 6);
        var boss = e.Boss;
        e.Combat(true);
        e.Cast(boss, (uint)AID.MeanThrash, 3, facing: 180.Degrees());
        Check(e.Active == null, "Remote Leuke activated");
        e.Fate(1419);
        Check(e.Module is Leuke && e.Module.Info is { GroupID: 639, NameID: 1419 }, "Wrong Leuke registration");
        Check(e.Hints(boss).FindEnemy(boss)?.Priority == 1 &&
            e.Hints(boss, AIHints.Enemy.PriorityForbidden).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Leuke overrides a restricted target");
        e.CheckArea(boss, 3, [new(0, -11.9f), new(8, -5)], [new(0, -12.1f), new(9, -5), new(0, 6)]);
        e.Hit(boss, (uint)AID.MeanThrash, boss);
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.SweetNectarFront, 3);
        e.CheckArea(boss, 3, [new(0, 35.9f), new(17, 10)], [new(0, 36.1f), new(18, 10), new(0, -4)]);
        e.Stop(boss);
        e.CheckClear();
        // Side casts point behind and to one side, independent of the boss's facing.
        foreach (var (aid, sign) in new[] { (AID.SweetNectarSide1, 1), (AID.SweetNectarSide2, -1) })
        {
            e.Cast(boss, (uint)aid, 3, facing: (sign * 135).Degrees());
            e.CheckArea(boss, 3, [new(sign * 35, 0), new(sign * 10, 9.8f), new(0, -10)],
                [new(sign * 37, 0), new(sign * 10, 10.2f), new(-sign * 10, 0), new(0, 5)]);
            e.Hit(boss, (uint)aid, boss);
            e.Stop(boss);
            e.CheckClear();
        }
        var outsider = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.Cast(boss, (uint)AID.MainTrap, 3, target: outsider);
        e.CheckClear();
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Unrelated Main Trap announced");
        e.Stop(boss);
        e.Cast(boss, (uint)AID.MainTrap, 3, target: e.Player);
        e.World.Execute(new ActorState.OpTarget(boss.InstanceID, outsider.InstanceID));
        var hints = e.Hints();
        var damage = hints.PredictedDamage.Single();
        Check(damage.Players[0] && damage.Activation == e.World.FutureTime(2.5) && hints.ForbiddenZones.Count == 0,
            "Main Trap should keep its original target without a dodge zone");
        e.Stop(boss);
        e.Hit(boss, (uint)AID.MainTrap, e.Player);
        e.Hit(boss, (uint)AID.AutoAttack, e.Player);
        e.CheckClear();
        e.Cast(boss, (uint)AID.SweetNectarSide2, 3, facing: 90.Degrees());
        e.Fate(1418);
        Check(e.Active == null, "Leuke persisted into a different FATE");
        e.Fate(1419);
        e.CheckArea(boss, 3, [new(31, 0)], [new(-3, 0)]);
        e.World.Execute(new ActorState.OpDead(boss.InstanceID, true));
        e.Stop(boss);
        e.Advance(0.1f);
        Check(e.Active == null, "Leuke stayed active after death");
        Console.WriteLine("Leuke checks passed");
    }
}
