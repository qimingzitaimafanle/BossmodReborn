using BossMod;
using static Encounter;

static class EarlyEncounters
{
    public static void Mercy()
    {
        var center = new WPos(0, 278);
        using var e = new Encounter(0x3131, 9834, center, 4);
        e.Combat(true);
        var helper = e.Spawn(0x233C, center, type: ActorType.Helper);
        ushort[] directions = [0xF7, 0xFA, 0xF8, 0xF9];
        float[] angles = [-45, 135, -135, 45];
        for (var round = 0; round < 2; ++round)
        {
            var first = e.World.FutureTime(15);
            foreach (var extra in directions)
            {
                e.Status(e.Boss, 2056, extra);
                e.Advance(3.2f);
            }
            e.Status(e.Boss, 0);
            var preview = e.Areas();
            Check(preview.Length == 2 && preview[0].Risky && !preview[1].Risky, "Opposite cuts forced simultaneously");
            Check(preview[0].Activation == first && preview[1].Activation == first.AddSeconds(1.9), "Mercy prediction drift");
            Check(e.Hints().ForbiddenZones.Count == 1, "Opposite cleaves leave no safe half");
            e.Advance(0.5f);
            foreach (var angle in angles)
            {
                var facing = angle.Degrees();
                e.Cast(helper, 23348, 2.2f, center, facing);
                var next = e.Areas()[0];
                Check(next.Risky && next.Rotation.AlmostEqual(facing, 0.01f) && next.ActorID == helper.InstanceID &&
                    Math.Abs((next.Activation - e.World.FutureTime(1.7)).TotalMilliseconds) <= 1, "Helper cast not synchronized");
                Check(e.Hints().ForbiddenZones.Any(z => z.activation == next.Activation && z.shapeDistance.Contains(center + 10 * facing.ToDirection())
                    && !z.shapeDistance.Contains(center - 10 * facing.ToDirection())), "Wrong half-plane");
                e.Advance(1.7f);
                e.Hit(helper, 23348, helper);
                e.Stop(helper);
                e.Advance(0.2f);
            }
            e.CheckClear();
        }
        e.Cast(helper, 23348, 1.7f, center);
        Check(e.Areas().Length == 1, "Missing status must not hide the helper");
        e.Stop(helper);
        e.CheckClear();
        foreach (uint id in new uint[] { 23201, 23202 })
        {
            e.Cast(e.Boss, id, 8, center);
            var zone = e.Hints().ForbiddenZones.Single().shapeDistance;
            var dir = 45f.Degrees().ToDirection();
            Check(zone.Contains(center + 23 * dir) == (id == 23202) && zone.Contains(center + 12 * dir) == (id == 23201),
                "Barricade side reversed");
            e.Stop(e.Boss);
            e.CheckClear();
        }
        foreach (var offset in new[] { 2f, 6f, 10f, 14f, 18f, 22f })
        {
            var pos = center + new WDir(offset, 0);
            e.Cast(e.Boss, 23203, 5f, pos);
            var tile = offset is 2 or 10 or 18;
            Check(e.Areas().Length == 3 && e.Areas().Any(a => a.Check(pos)) && e.Areas().Any(a => a.Check(center)) == tile, "Wrong ring material after teleport");
            e.Advance(4.5f);
            e.Hit(e.Boss, 23203, e.Boss);
            e.Stop(e.Boss);
            Check(e.Areas().Length == 3, "Rings vanished before helpers hit");
            e.Hit(helper, tile ? 23204u : 23207u, helper);
            e.CheckClear();
        }
        var orb = e.Spawn(0x3132, center + new WDir(10, 0));
        Check(e.Hints().ForbiddenDirections.Count == 1, "Missing early gaze");
        e.Cast(orb, 23212, 4, orb.Position);
        Check(e.Hints().ForbiddenDirections.Single().activation == e.World.FutureTime(3.5), "Gaze clock not corrected");
        e.World.Execute(new ActorState.OpDestroy(orb.InstanceID));
        Check(e.Hints().ForbiddenDirections.Count == 0, "Gaze survives orb");
        e.End();
    }

    public static void Howl()
    {
        var center = new WPos(82, 138);
        using var e = new Encounter(0x30A6, 9751, center, 4.6f);
        e.Combat(true);
        var claw = e.Spawn(0x30A7, center);
        e.Cast(e.Boss, 22357, 5, center);
        e.Cast(claw, 22359, 8.5f, center);
        Check(e.Hints().ForbiddenZones.Count == 1, "Coincident claw should not create a tangent cone");
        e.Stop(claw);
        e.Cast(claw, 22359, 8.5f, new(102, 138));
        var zones = e.Hints().ForbiddenZones;
        Check(zones.Count == 2 && zones.Any(z => z.shapeDistance.Contains(new(86, 138)) && !z.shapeDistance.Contains(new(78, 138))), "Howl unsafe direction");
        e.Stop(e.Boss);
        e.Stop(claw);
        e.CheckClear();
        e.End();
    }

    public static void Dahu()
    {
        var center = new WPos(82, 138);
        using var e = new Encounter(0x30A6, 9751, center, 4.6f);
        e.Combat(true);
        e.Cast(e.Boss, 22368, 3, center, -90f.Degrees());
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Count == 1, "Shockwave preview");
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, 22371, 1, center, 90f.Degrees());
        Check(e.Areas().Single().Risky && e.Hints().ForbiddenZones.Count == 1, "Missed standalone second shockwave");
        e.Stop(e.Boss);
        foreach (var clockwise in new[] { true, false })
        {
            void Icon() => e.World.Execute(new ActorState.OpIcon(e.Boss.InstanceID, clockwise ? 167u : 168u, e.Boss.InstanceID));
            if (clockwise)
                Icon();
            e.Cast(e.Boss, 22361, 5, center);
            if (!clockwise)
                Icon();
            e.Advance(0.1f);
            Check(e.Areas().Length == 2 && e.Areas()[1].Rotation == default, "Rotation lost at heading zero");
            Check(e.Hints().GoalZones.Count == 1 && e.Hints().ForbiddenZones.Count == 2, "Rotation should prefer melee range without forcing it");
            e.Advance(4.4f);
            e.Hit(e.Boss, 22361, e.Boss);
            e.Stop(e.Boss);
            for (var i = 0; i < 5; ++i)
            {
                var rot = ((clockwise ? -90f : 90f) * i).Degrees();
                e.Cast(e.Boss, 22362, 1f, center, rot);
                e.Advance(0.05f);
                Check(e.Areas()[^1].Rotation.AlmostEqual(rot, 0.01f), "Wrong rotation direction");
                e.Advance(0.45f);
                e.Hit(e.Boss, 22362, e.Boss);
                e.Stop(e.Boss);
                e.Advance(1.5f);
            }
            e.CheckClear();
        }
        e.Cast(e.Boss, 22362, 1, center);
        e.Advance(0.05f);
        Check(e.Areas().Length == 1, "Missing icon must not hide a real cone");
        e.Stop(e.Boss);
        e.Advance(0.1f);
        e.CheckClear();
        e.End();
    }
}
