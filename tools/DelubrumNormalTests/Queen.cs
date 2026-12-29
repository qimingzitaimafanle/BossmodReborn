using BossMod;
using BossMod.Components;
using static Encounter;

static class Queen
{
    static readonly WPos Center = new(-272, -415);

    static Encounter New(bool chess = true)
    {
        var e = new Encounter(0x310B, 9863, Center, 7.92f);
        e.Combat(true);
        e.World.Execute(new WorldState.OpMapEffect(0x19, chess ? 0x00200010u : 0x00020001u));
        return e;
    }

    public static void Edict()
    {
        using var e = New();
        var start = new WPos(-282, -415);
        e.Move(e.Player, start);
        for (uint distance = 2; distance <= 4; ++distance)
        {
            e.Status(e.Player, 2472 + distance, seconds: 12);
            Check(e.Areas().Length > 0 && e.Areas().All(a => !a.Risky), "No edict preview");
            Check(e.Hints().ForbiddenZones.Count == 0, "Preview emitted an empty intersection");
            e.Advance(12);
            e.Status(e.Player, 2478 + distance, seconds: 10, index: 1);
            e.Status(e.Player, 0);
            var safe = e.Areas();
            var zone = e.Hints().ForbiddenZones.Single();
            Check(zone.activation == e.World.FutureTime(10), "Edict deadline not synchronized");
            for (var i = -2; i <= 2; ++i)
            {
                for (var j = -2; j <= 2; ++j)
                {
                    var pos = Center + new WDir(10 * i, 10 * j);
                    bool valid = Math.Abs(i + 1) + Math.Abs(j) == distance;
                    Check(safe.Any(a => a.Check(pos)) == valid && zone.shapeDistance.Contains(pos) != valid, "Wrong tile distance");
                }
            }
            e.Move(e.Player, Center);
            e.Status(e.Player, 2478 + distance, seconds: 8, index: 1);
            Check(e.Areas().Select(a => a.Origin).SequenceEqual(safe.Select(a => a.Origin)), "Movement or duplicate status changed the locked origin");
            e.Status(e.Player, 0, index: 1);
            e.CheckClear();
            e.Move(e.Player, start);
        }
        e.Status(e.Player, 2480, seconds: 7);
        Check(e.Hints().ForbiddenZones.Single().activation == e.World.FutureTime(7), "Late join required a pending status");
        e.Advance(7.1f);
        e.CheckClear();
        e.Status(e.Player, 0);
        e.End();
    }

    public static void Guards()
    {
        using var e = New();
        var knight = e.Spawn(0x310C, new(-262, -425), rotation: -90f.Degrees());
        var warrior = e.Spawn(0x310D, new(-282, -405), rotation: 90f.Degrees());
        e.Cast(e.Boss, 22969, 5, Center);
        e.Stop(e.Boss);
        e.Status(knight, 2056, 0xE3);
        e.Status(warrior, 2056, 0xE2);
        e.Move(knight, new(-265.55f, -425), -90f.Degrees());
        e.Status(knight, 2056, 0xE2);
        Check(e.Areas().Length == 2 && e.Areas().Any(a => a.Origin.AlmostEqual(new(-282, -425), 0.1f)), "Decreasing counter changed cross endpoint");
        e.Cast(knight, 22970, 1, new(-282, -425), -90f.Degrees());
        e.Cast(warrior, 22971, 1, new(-272, -405), 90f.Degrees());
        e.Stop(knight);
        Check(e.Areas().Single().ActorID == warrior.InstanceID, "One cross removed the other");
        e.Stop(warrior);
        e.CheckClear();

        e.Cast(e.Boss, 22974, 5, Center);
        e.Stop(e.Boss);
        e.Move(knight, new(-262, -425), -90f.Degrees());
        e.Status(knight, 2056, 0xE3);
        e.Status(e.Player, 2474, seconds: 12);
        Check(e.Hints().ForbiddenZones.Count == 0, "Edict forced an early move");
        e.Status(e.Player, 2480, seconds: 10);
        var safe = e.Areas().Where(a => a.Shape is AOEShapeRect).ToArray();
        Check(safe.Length > 0 && safe.All(a => a.Origin.X != -282 && a.Origin.Z != -425), "Single guard not excluded");
        var cross = e.Module.Components.OfType<GenericAOEs>().Single(c => c.GetType().Name == "MeansEnds");
        Check(cross.ActiveAOEs(0, e.Player)[0].Risky && !cross.ActiveAOEs(1, e.Player)[0].Risky, "Slot lock leaked");
        e.Status(e.Player, 0);
        e.Advance(23.5f);
        e.CheckClear();
        e.Cast(warrior, 22971, 1, Center);
        Check(e.Areas().Single().Risky, "Real cross without indicator");
        e.Stop(warrior);
        e.CheckClear();
        e.End();
    }

    public static void Knockback()
    {
        using var e = New(false);
        var helper = e.Spawn(0x233C, Center, type: ActorType.Helper);
        foreach (var facing in new[] { 0f, 90f, 180f, -90f })
        {
            var rotation = facing.Degrees();
            var dir = rotation.ToDirection();
            var normal = dir.OrthoL();
            var anchor = Center + 10f * normal;
            e.Cast(helper, 22983, 7f, anchor - 30f * dir, rotation);
            var sources = e.Module.Components.OfType<GenericKnockback>().Single().ActiveKnockbacks(0, e.Player);
            Check(sources.Length == 2 && sources[0].Origin.AlmostEqual(anchor, 0.01f), "Knockback line origin");
            var zones = e.Hints().ForbiddenZones;
            Check(zones.Count == 2, "Missing knockback or central line");
            for (var i = -24; i <= 24; ++i)
            {
                for (var j = -24; j <= 24; ++j)
                {
                    var p = Center + new WDir(i + 0.25f, j + 0.25f);
                    if (!e.Module.Arena.InBounds(p))
                        continue;
                    var side = (p - anchor).Dot(normal);
                    var expected = Math.Abs(side) < 5 || !e.Module.Arena.InBounds(p + Math.Sign(side) * 20f * normal);
                    Check(zones.Any(z => z.shapeDistance.Contains(p)) == expected, $"Knockback side {facing} at {p}");
                }
            }
            e.Stop(helper);
            e.CheckClear();
        }
        e.End();
    }

    public static void Combinations()
    {
        using var e = New(false);
        var warrior = e.Spawn(0x310D, new(-282, -415));
        var small = e.Spawn(0x310E, new(-275, -424));
        var large = e.Spawn(0x310F, new(-281, -411));
        Check(e.Areas().Single().ActorID == small.InstanceID, "Initial bomb type");
        e.Cast(warrior, 22996, 4, warrior.Position);
        var late = e.Spawn(0x310F, new(-272, -436));
        Check(e.Areas().Length == 2 && e.Areas().All(a => a.ActorID != small.InstanceID), "Reversal or late bomb");
        e.Hit(warrior, 22996, warrior);
        e.Stop(warrior);
        e.Cast(warrior, 22993, 6, warrior.Position);
        e.Hit(large, 22994, large);
        Check(e.Areas().Single().ActorID == late.InstanceID, "Reversed bombs cleared early");
        e.Hit(late, 22994, late);
        e.Stop(warrior);
        e.CheckClear();

        var soldier = e.Spawn(0x3110, new(-282, -415));
        var pawn = e.Spawn(0x3111, new(-282, -425));
        var helper = e.Spawn(0x233C, Center, type: ActorType.Helper);
        e.World.Execute(new ActorState.OpTether(pawn.InstanceID, new(30, soldier.InstanceID)));
        e.Hit(pawn, 23436, pawn);
        e.Cast(helper, 22980, 10, Center);
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Count == 1, "Pawn preview hid a real circle");
        e.Cast(pawn, 23002, 5, pawn.Position);
        Check(e.Hints().ForbiddenZones.Count == 2, "Overlapping real attacks");
        e.Stop(pawn);
        e.Stop(helper);
        e.CheckClear();
        e.End();
    }
}
