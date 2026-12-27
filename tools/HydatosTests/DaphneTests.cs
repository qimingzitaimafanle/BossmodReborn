using BossMod;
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
        Console.WriteLine("Daphne Gorpokkur checks passed");
    }
}
