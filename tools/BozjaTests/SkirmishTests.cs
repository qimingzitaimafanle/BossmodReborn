using BossMod;
using BossMod.Pathfinding;
using static Fight;

static class SkirmishTests
{
    public static void Daguza()
    {
        WPos center = new(-56.2f, -245.4f);
        using var f = new Fight(0x3339, 1735, 1735, center, 975, 778);
        var daguza = f.Spawn(0x3338, 1735);
        var bird = f.Spawn(0x33DD, 1735);
        f.Engage(daguza);
        f.Engage(bird);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == f.Boss, "Duplicate Daguza modules");
        var impact = center + new WDir(5, 0);
        f.Cast(f.Boss, 24769, 7, 0, impact);
        var hints = f.Hints();
        var meteor = f.Areas().Single();
        Check(meteor.Origin.AlmostEqual(impact, 0.01f) && meteor.Shape is AOEShapeCircle { Radius: 22 }, "Meteor center or proximity radius");
        Check(hints.ForbiddenZones.Count == 1 && hints.PredictedDamage.Any(d => d.Players[0] && d.Activation == meteor.Activation), "Meteor damage");
        Check(!hints.ForbiddenZones[0].Item1.Contains(impact + new WDir(23, 0)), "Forbids the entire arena");
        hints.GoalZones.Add(AIHints.GoalSingleTarget(center, 8f));
        hints.Normalize();
        var nav = NavigationDecision.Build(new(), f.World.CurrentTime, hints, f.Player);
        Check(nav.Destination != null && nav.TimeToGoal < 6, "Cannot escape the first meteor in time");
        f.Step(7);
        f.Strike(24769, 0);
        f.Empty();
        f.Stop(f.Boss);
        f.Cast(f.Boss, 24769, 7, 0, center + new WDir(-31, 0));
        Check(f.Hints().PredictedDamage.Any(d => d.Players[0]) && !f.Areas()[0].Check(center), "Falloff damage outside the avoidance zone");
        f.Stop(f.Boss);
        f.Empty();

        f.Cast(f.Spawn(0x33DD, 1738), 24768, 3, 0);
        f.Empty();
        f.Cast(daguza, 24765, 3, 0);
        f.Cast(bird, 24768, 3, 0);
        f.Cast(f.Boss, 24770, 3, 0);
        Check(f.Areas().Length == 3 && f.Hints().ForbiddenZones.Count == 3, "Missing overlapping strikes");
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(0.1f);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == daguza && f.Areas().Length == 2, "Daguza takeover");
        f.Stop(daguza);
        f.World.Execute(new ActorState.OpTargetable(daguza.InstanceID, false));
        f.Step(0.1f);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == bird && f.Areas().Length == 1, "Red chocobo takeover");
        f.Step(4);
        f.Empty();
        f.World.Execute(new ClientState.OpActiveFateChange(new(1738, center.ToVec3(), 50, 0, 0, 0)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Wrong FATE at the same location");

        using var pack = new Fight(0x33DD, 1735, 1735, center, 975, 778);
        var second = pack.Spawn(0x33DD, 1735);
        pack.Engage(second);
        pack.World.Execute(new ActorState.OpCombat(pack.Boss.InstanceID, false));
        pack.Step(0.1f);
        pack.Cast(second, 24768, 3, 0);
        Check(pack.ActiveCount == 1 && pack.Areas().Length == 1, "Idle member masked the active pack");
    }

    public static void LovroRematch()
    {
        WPos center = new(-345.1f, -552.8f);
        using var f = new Fight(0x33A1, 1741, 1741, center, 975, 778);
        var black = f.Spawn(0x3384, 1741);
        var white = f.Spawn(0x3383, 1741);
        var second = f.Spawn(0x3383, 1741);
        f.Cast(black, 24986, 5, 0);
        f.Cast(white, 24985, 4.5f, 90);
        f.Cast(second, 24985, 4.5f, 0);
        var zones = f.Hints().ForbiddenZones;
        Check(zones.Count == 3 && f.Areas().Length == 3, "Overlapping white and black mana");
        foreach (var (offset, hazard) in new (WDir, bool)[] { (new(6, 6), false), (new(8, 8), true), (new(15, 15), false),
            (new(39, 1), true), (new(1, 39), true), (new(39, 3), false), (new(1, 41), false) })
        {
            var point = center + offset;
            Check(zones.Any(z => z.Item1.Contains(point)) == hazard && f.Areas().Any(a => a.Check(point)) == hazard, "Wrong mana geometry");
        }
        f.Stop(white);
        Check(f.Areas().Length == 2, "Lost second mana line on cancel");
        f.Stop(black);
        f.Stop(second);
        f.Empty();
        f.Cast(f.Boss, 24943, 2.5f, 0, center + new WDir(9, 0));
        Check(!f.Areas().Single().Check(center), "Puncture followed the boss");
        f.Stop(f.Boss);
        f.Cast(f.Boss, 24935, 10, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 15 }, "Late cataclysm");
        f.Stop(f.Boss);
        f.Empty();
    }

    public static void Lyuba()
    {
        WPos center = new(-345.09f, -552.77f);
        using var f = new Fight(0x33CA, 1734, 1734, center, 975, 778);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == f.Boss, "No Clarricie on late arrival");
        var trainer = f.Spawn(0x339A, 1734);
        f.World.Execute(new ActorState.OpAlly(trainer.InstanceID, true));
        f.World.Execute(new ActorState.OpTargetable(trainer.InstanceID, false));
        f.Cast(f.Boss, 24834, 6, 90);
        var cone = f.Areas().Single();
        Check(f.ActiveCount == 1 && f.Hints().ForbiddenZones.Count == 1 && cone.Check(center + 119.Degrees().ToDirection() * 59f)
            && !cone.Check(center + 121.Degrees().ToDirection() * 10f), "Friendly trainer or wrong pull angle");
        f.Stop(f.Boss);
        f.Cast(f.Boss, 24855, 4, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 20 }, "Stomp after pull");
        f.Stop(f.Boss);
        foreach (var distance in new[] { 3f, 14f, 23f })
        {
            f.Cast(f.Boss, 25027, 4, -90, center + new WDir(distance, 0));
            var zone = f.Hints().ForbiddenZones.Single().Item1;
            Check(zone.Contains(center + new WDir(distance - 0.2f, 9.8f)) && !zone.Contains(center + new WDir(distance + 0.2f, 0))
                && !zone.Contains(center + new WDir(1f, 10.2f)), "Charge must stop at its ground target");
            f.Strike(25027, 90);
            f.Empty();
            f.Stop(f.Boss);
        }
        f.Cast(f.Spawn(0x33CA, 1741), 25027, 4, 90, center + new WDir(10, 0));
        f.Empty();
        f.World.Execute(new ActorState.OpCombat(f.Boss.InstanceID, false));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Kept Lyuba after combat");
    }
}
