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
        e.Cast(13836, 5, e.Spawn(0x259C, pos: new(0, 15)));
        Check(e.Module.FindComponent<GenericStackSpread>()!.Stacks.Single().Radius == 6
            && e.AOEs().Single().Check(new(0, 8)), "Levinspitter stack and Thunderhead");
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
    }

    private static void LamebrixStrikebocks()
    {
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
    }
}
