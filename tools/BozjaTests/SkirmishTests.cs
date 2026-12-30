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
}
