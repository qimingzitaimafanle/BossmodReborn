using BossMod;
using static Encounter;

static class Avowed
{
    static readonly WPos Center = new(-272, -82);

    static Encounter New()
    {
        var e = new Encounter(0x30E6, 9853, Center, 3.4f);
        e.Combat(true);
        e.World.Execute(new WorldState.OpMapEffect(0x11, 0x00020001));
        return e;
    }

    public static void Arrows()
    {
        using var e = New();
        int[] forward = [2, 0, 4, 1, 3];
        int[] reverse = [1, 3, 0, 4, 2];
        for (var pattern = 0; pattern < 4; ++pattern)
        {
            var index = (byte)(pattern < 2 ? 0x14 : 0x15);
            var state = pattern % 2 == 0 ? 0x00200010u : 0x00020001u;
            var east = pattern < 2;
            var rows = pattern is 0 or 3 ? forward : reverse;
            e.World.Execute(new WorldState.OpMapEffect((byte)(east ? 0x12 : 0x13), 0x00020001));
            for (var row = 0; row < 5; ++row)
            {
                // Some clients receive the actor first. An unrelated animation must
                // not erase the path and a late temperature must pick the same arrow.
                if (row % 2 == 0)
                {
                    e.World.Execute(new WorldState.OpMapEffect(index, state));
                    e.World.Execute(new WorldState.OpMapEffect(0x23, 0x00010004));
                }
                var arrow = e.Spawn(0x30E7, new(east ? -247 : -297, -102 + row * 10));
                if (row % 2 != 0)
                {
                    e.CheckClear();
                    e.World.Execute(new WorldState.OpMapEffect(index, state));
                }
                e.Status(e.Player, 2268);
                var dest = new WPos(east ? -292 : -252, -102 + rows[row] * 10);
                var area = e.Areas().Single();
                Check(area.Origin == dest && area.Color == Colors.SafeFromAOE && area.Shape.InvertForbiddenZone, "Arrow permutation or late status");
                var zone = e.Hints().ForbiddenZones.Single().shapeDistance;
                Check(!zone.Contains(dest) && zone.Contains(Center), "Arrow AI tile reversed");
                e.Hit(arrow, 22889, arrow);
                e.CheckClear();
                e.Status(e.Player, 0);
                e.World.Execute(new ActorState.OpDestroy(arrow.InstanceID));
                e.World.Execute(new WorldState.OpMapEffect(index, 0x00080004));
            }
            e.World.Execute(new WorldState.OpMapEffect((byte)(east ? 0x12 : 0x13), 0x00080004));
            Check(e.Module.Center == Center, "Arena did not recover after arrows");
        }
        e.End();
    }

    public static void Elements()
    {
        using var e = New();
        WPos[] positions = [new(-292, -62), new(-252, -62), new(-292, -102), new(-252, -102)];
        var orbs = positions.Select((p, i) => e.Spawn(i % 2 == 0 ? 0x30EBu : 0x30EDu, p)).ToArray();
        for (var i = 0; i < 4; ++i)
            e.Cast(orbs[i], i % 2 == 0 ? 22880u : 22882u, 5, positions[i]);
        e.Advance(4.5f);
        for (var i = 0; i < 4; ++i)
        {
            var helper = e.Spawn(0x233C, positions[i], type: ActorType.Helper);
            e.Stop(orbs[i]);
            e.Hit(helper, i % 2 == 0 ? 20309u : 20377u, helper);
            Check(e.Areas().Length == 3 - i, "Proximity hits must resolve individually");
        }
        for (var i = 0; i < 4; ++i)
            e.Cast(orbs[i], i % 2 == 0 ? 22884u : 22886u, 6, positions[i]);
        e.Status(e.Player, 2205);
        var safe = e.Areas().Single();
        Check(safe.Shape.InvertForbiddenZone && safe.Check(positions[0]) && safe.Check(positions[2]) &&
            !safe.Check(new(-292, -82)) && !safe.Check(positions[1]), "Take exactly one cold orb");
        var ai = e.Hints().ForbiddenZones.Single().shapeDistance;
        Check(!ai.Contains(positions[0]) && ai.Contains(new(-292, -82)) && ai.Contains(positions[1]), "Orb AI disagrees with drawing");
        e.Status(e.Player, 2268, index: 1);
        e.Status(e.Player, 0);
        Check(e.Areas().Single().Check(positions[1]), "Losing old status erased new temperature");
        e.Status(e.Player, 2212, index: 1);
        Check(e.Areas().All(a => !a.Shape.InvertForbiddenZone) && e.Hints().ForbiddenZones.All(z => !z.shapeDistance.Contains(Center)), "No match inverted an empty area");
        foreach (var orb in orbs)
            e.Stop(orb);
        e.CheckClear();
        e.End();
    }

    public static void Arsenal()
    {
        using var e = New();
        e.Cast(e.Boss, 22917, 3, Center, 180f.Degrees());
        Check(e.Areas().Single().Rotation.AlmostEqual(default, 0.01f), "Sword preview facing");
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, 22898, 3, Center, -90f.Degrees());
        Check(e.Areas().Single().Activation == e.World.FutureTime(2.5), "Late join weapon timing");
        e.Stop(e.Boss);
        foreach (var (id, sid) in new (uint, uint)[] { (22894, 2205), (22895, 2268), (23400, 2212), (23399, 2274) })
        {
            e.Cast(e.Boss, id, 5, Center);
            Check(!e.Areas().Single().Shape.InvertForbiddenZone, "Unmarked player directed into blade");
            e.Status(e.Player, sid);
            Check(e.Areas().Single().Shape.InvertForbiddenZone && e.Hints().ForbiddenZones.Single().shapeDistance.Contains(new(-272, -92)), "Temperature change ignored by blade");
            e.Status(e.Player, 0);
            Check(!e.Areas().Single().Shape.InvertForbiddenZone, "Cleansed temperature persisted");
            e.Stop(e.Boss);
        }
        e.CheckClear();
        e.End();
    }
}
