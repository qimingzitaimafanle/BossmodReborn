using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.ProvenanceWatcher;
using static Encounter;

static class ProvenanceWatcherTests
{
    public static void Run()
    {
        Flight();
        using var e = new Encounter(0x2686, 8061, 1423, 12);
        e.Fate(1423);
        e.Combat(true);
        Check(e.Module is ProvenanceWatcher && e.Module.Info is { NameID: 1423, GroupID: 639 }, "Wrong Provenance Watcher registration");
        e.Hit(e.Boss, (uint)AID.AutoAttack, e.Player);
        e.Cast(e.Boss, (uint)AID.Reforge, 5);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing Reforge warning");
        e.CheckClear();
        e.Stop(e.Boss);
        e.Cast(e.Boss, (uint)AID.DiffractiveBreak, 4, new(6, 0));
        Move(e, e.Player, new(45.9f, 0));
        var raidwide = e.Hints().PredictedDamage.Single();
        Check(raidwide.Players[0] && raidwide.Type == AIHints.PredictedDamageType.Raidwide &&
            raidwide.Activation == e.World.FutureTime(3.5) && e.Module.CalculateGlobalHints(e.Player).Count == 1,
            "Missing Diffractive Break mitigation timing");
        Move(e, e.Player, new(46.1f, 0));
        e.CheckClear();
        e.Stop(e.Boss);
        Move(e, e.Player, default);
        e.CheckClear();
        Ice(e);
        Wind(e);
        Tail(e);
        AkhMorn(e);
        e.Cast(e.Boss, (uint)AID.TheScarletWhisper, 4);
        e.CheckArea(e.Boss, 4, [new(5, 3), new(0, 21.9f)], [new(6, 3), new(0, 22.1f)]);
        e.Stop(e.Boss);
        var marked = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.Cast(e.Boss, (uint)AID.TheScarletPrice, 5, target: marked);
        Move(e, marked, new(8, 0));
        var zone = e.Hints().ForbiddenZones.Single();
        Check(zone.shapeDistance.Contains(new(8, 2.9f)) && !zone.shapeDistance.Contains(new(8, 3.1f)), "Incorrect Scarlet Price target");
        var module = e.Module;
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null && module.Components.Count == 0, "Boss death left an unfinished cast active");
        Console.WriteLine("Provenance Watcher checks passed");
    }

    static void Move(Encounter e, Actor actor, WPos p) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, p.ToVec4()));

    static void Flight()
    {
        using var e = new Encounter(0x2686, 8061, 1423, 12);
        e.Fate(1413);
        e.Combat(true);
        Check(e.Active == null, "Distant Watcher took over a different FATE");
        var boss = e.Boss;
        Move(e, boss, new(10, 0));
        e.World.Execute(new ActorState.OpTargetable(boss.InstanceID, false));
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(1829, 0, default, boss.InstanceID)));
        var helpers = new[] { 8f, 24f, 48f }.Select(x =>
        {
            var helper = e.Spawn(0x277E, 12, 8061, 1423);
            e.Cast(helper, (uint)AID.EuhedralSwat, 6, new(x, -40));
            return helper;
        }).ToArray();
        e.Fate(1423);
        var hints = e.Hints();
        Check(!boss.IsTargetable && hints.PotentialTargets.Count == 0 && hints.ForbiddenZones.Count == 3 &&
            hints.ForbiddenZones.Count(z => z.shapeDistance.Contains(e.Player.Position)) == 1, "Missed swats on airborne entry");
        var lane = e.Areas().Single(z => z.ActorID == helpers[0].InstanceID);
        Check(lane.Check(new(-4.9f, 59.9f)) && !lane.Check(new(-5.1f, 0)) && !lane.Check(new(8, 60.1f)), "Incorrect Euhedral Swat bounds");
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } dest && path.TimeToGoal < 5 && hints.ForbiddenZones.All(z => !z.shapeDistance.Contains(dest)),
            "Could not escape without a targetable boss");
        e.Advance(5.5f);
        foreach (var helper in helpers)
        {
            e.Hit(helper, (uint)AID.EuhedralSwat, helper);
            e.Stop(helper);
        }
        Move(e, e.Player, new(-49, 0));
        var touchdown = e.Hints().PredictedDamage.Single();
        Check(touchdown.Players[0] && touchdown.Activation == e.World.FutureTime(3.1), "Missing or duplicate Touchdown");
        Move(e, e.Player, new(51, 0));
        e.CheckClear();
        Move(e, e.Player, default);
        e.Advance(3.1f);
        e.Hit(boss, (uint)AID.Touchdown, boss);
        e.CheckClear();
        e.World.Execute(new ActorState.OpTargetable(boss.InstanceID, true));
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        e.Advance(0.1f);
        Check(e.Active != null, "Landing reset the encounter");
        e.Fate(0);
        Check(e.Active == null, "Airborne encounter retained after exit");
    }

    static void Ice(Encounter e)
    {
        var pillar = e.Spawn(0x2769, 2.5f, 8061, 1423);
        var helper = e.Spawn(0x277B, 0.5f, 8061, 1423);
        e.Cast(pillar, (uint)AID.PillarImpact, 2.5f);
        e.CheckArea(pillar, 2.5f, [new(6.4f, 0)], [new(6.6f, 0)]);
        e.Stop(pillar);
        e.Cast(pillar, (uint)AID.PillarPierce, 4);
        e.CheckArea(pillar, 4, [new(4.9f, 52.4f)], [new(5.1f, 1), new(0, 52.6f), new(0, -1)]);
        e.Stop(pillar);
        e.Cast(e.Boss, (uint)AID.IceAndLevin, 5);
        var donut = e.Areas().Single();
        Check(donut.Activation == e.World.FutureTime(5.5) && donut.Check(new(10.05f, 0)) && donut.Check(new(39.9f, 0)) &&
            !donut.Check(new(9.9f, 0)) && !donut.Check(new(40.1f, 0)), "Unsafe Chillstorm inner edge");
        e.Cast(helper, (uint)AID.Thunderstorm, 3, new(0, 3), groundTarget: true);
        var zones = e.Hints().ForbiddenZones;
        Check(zones.Count == 2 && zones.Any(z => z.activation == e.World.FutureTime(2.5) && z.shapeDistance.Contains(default)) &&
            zones.Any(z => z.activation == donut.Activation && z.shapeDistance.Contains(new(10.05f, 0))), "Lost overlapping ice and lightning");
        e.Stop(helper);
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.IceAndLevin, 5);
        e.Advance(4.5f);
        e.Hit(e.Boss, (uint)AID.IceAndLevin, e.Boss);
        e.Stop(e.Boss);
        Check(e.Areas().Single().Activation == e.World.FutureTime(1), "Chillstorm cleared before instant damage");
        e.Hit(helper, (uint)AID.Chillstorm, helper);
        e.CheckClear();

        // A late confirmation should update the origin without extending the safe movement window.
        e.Cast(e.Boss, (uint)AID.IceAndLevin, 5, new(2, 0));
        var planned = e.Areas().Single().Activation;
        e.Advance(4.75f);
        e.Hit(e.Boss, (uint)AID.IceAndLevin, e.Boss);
        e.Stop(e.Boss);
        var confirmed = e.Areas().Single();
        var zone = e.Hints().ForbiddenZones.Single();
        Check(confirmed.Activation == planned && zone.activation == planned, "Late Ice and Levin postponed Chillstorm");
        Check(confirmed.Origin == e.Boss.Position && zone.shapeDistance.Contains(new(11, 0)), "Chillstorm kept the cast's old center");
        e.Hit(helper, (uint)AID.Chillstorm, helper);
        e.CheckClear();

        e.Cast(e.Boss, (uint)AID.IceAndLevin, 5);
        e.Advance(4.25f);
        e.Hit(e.Boss, (uint)AID.IceAndLevin, e.Boss);
        e.Stop(e.Boss);
        Check(e.Areas().Single().Activation == e.World.FutureTime(1), "Early Ice and Levin did not advance Chillstorm");
        e.Advance(2.25f);
        e.CheckClear();
        e.Hit(e.Boss, (uint)AID.IceAndLevin, e.Boss);
        Check(e.Areas().Single().Activation == e.World.FutureTime(1), "Late entry reused an expired Chillstorm");
        e.Hit(helper, (uint)AID.Chillstorm, helper);
        e.CheckClear();

        e.Cast(e.Boss, (uint)AID.IceAndLevin, 5);
        e.Advance(5.75f);
        e.Hit(e.Boss, (uint)AID.IceAndLevin, e.Boss);
        e.Stop(e.Boss);
        Check(e.Hints().ForbiddenZones.Single().activation == e.World.CurrentTime, "Overdue Chillstorm should be immediate");
        e.Hit(helper, (uint)AID.Chillstorm, helper);
        e.CheckClear();
    }

    static void Wind(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.IceAndWind, 5);
        var a = e.Spawn(0x2768, 1, 8061, 1423);
        var b = e.Spawn(0x2768, 1, 8061, 1423);
        var c = e.Spawn(0x2768, 1, 8061, 1423);
        var fields = e.Areas();
        Check(fields.Length == 3 && fields.All(z => z.Activation == e.World.FutureTime(5.5) &&
            z.Check(new(5.9f, 0)) && !z.Check(new(6.1f, 0))), "Wind field startup, size or count incorrect");
        e.Advance(4.5f);
        e.Hit(e.Boss, (uint)AID.IceAndWind, e.Boss);
        e.Stop(e.Boss);
        e.Advance(1);
        for (var i = 0; i < 18; ++i)
        {
            e.Hit(a, (uint)AID.Charybdis, a);
            e.Advance(1.05f);
        }
        Check(e.Hints().ForbiddenZones.Count == 3, "Wind field disappeared early");
        e.Hit(a, (uint)AID.Charybdis, a);
        Check(e.Areas().Length == 2 && e.Areas().All(z => z.ActorID != a.InstanceID), "Final pulse removed wrong field");
        e.World.Execute(new ActorState.OpDead(b.InstanceID, true));
        Check(e.Areas().Single().ActorID == c.InstanceID, "Dead field persisted");
        e.World.Execute(new ActorState.OpDestroy(c.InstanceID));
        e.CheckClear();
        var existing = e.Spawn(0x2768, 1, 8061, 1423);
        Check(e.Areas().Single().Activation == e.World.CurrentTime, "Existing field delayed on late entry");
        e.World.Execute(new ActorState.OpDestroy(existing.InstanceID));
        e.CheckClear();
    }

    static void Tail(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.HotTailFirst, 5, new(0, -40));
        e.CheckArea(e.Boss, 5, [new(7.9f, -35), new(0, 36.9f)], [new(8.1f, 0), new(0, 37.1f)]);
        e.Hit(e.Boss, (uint)AID.HotTailFirst, e.Boss);
        e.Stop(e.Boss);
        var last = e.Areas().Single();
        Check(last.Activation == e.World.FutureTime(3.1) && last.Check(new(0, -10)) && last.Check(new(0, 25)) &&
            !last.Check(new(8.1f, 0)), "Hot Tail follow-up lost one side");
        e.Hit(e.Boss, (uint)AID.HotTailSecond, e.Boss);
        e.CheckClear();
        e.Hit(e.Boss, (uint)AID.HotTailFirst, e.Boss);
        e.Advance(5);
        e.CheckClear();
    }

    static void AkhMorn(Encounter e)
    {
        var boss = e.Boss;
        var ally = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, ally, new(18, 0));
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: ally);
        var first = e.Hints();
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, first, e.Player);
        Check(first.ForbiddenZones.Single().shapeDistance.Contains(default) &&
            path.Destination is { } dest && dest.InCircle(ally.Position, 6) && path.TimeToGoal < 4.5f,
            "Solo player should be able to join a nearby non-party stack");
        e.Stop(boss);
        e.CheckClear();
        Move(e, ally, new(50, 0));
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: ally);
        e.CheckClear();
        e.Stop(boss);
        Move(e, ally, new(4, 0));
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: ally);
        e.Advance(4.5f);
        e.Stop(boss);
        e.Advance(0.15f);
        Check(e.Hints().ForbiddenZones.Count == 1, "Cast end cleared the stack before the first hit");
        e.Hit(boss, (uint)AID.AkhMornFirst, ally);
        foreach (var delay in new[] { 2.1, 1.1, 1.1 })
        {
            var hints = e.Hints();
            var prediction = hints.PredictedDamage.Single();
            Check(prediction.Type == AIHints.PredictedDamageType.Shared && prediction.Activation == e.World.FutureTime(delay) &&
                hints.ForbiddenZones.Single().activation == prediction.Activation, "Incorrect Akh Morn interval");
            e.Advance((float)delay);
            e.Hit(boss, (uint)AID.AkhMornRest, ally);
        }
        e.CheckClear();
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: ally);
        e.Advance(5.5f);
        e.CheckClear();
        e.Stop(boss);
        e.World.Execute(new PartyState.OpModify(1, new(2, ally.InstanceID, false)));
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: e.Player);
        var party = e.Hints();
        Check(party.PredictedDamage.Single().Players[1] && party.ForbiddenZones.Count == 1, "Party stack duplicated or lost");
        e.Stop(boss);
        e.World.Execute(new PartyState.OpModify(1, default));
        e.World.Execute(new ActorState.OpDestroy(ally.InstanceID));
        e.Cast(boss, (uint)AID.AkhMornFirst, 5, target: ally);
        e.CheckClear();
        e.Stop(boss);
    }
}
