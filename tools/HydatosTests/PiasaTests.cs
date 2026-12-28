using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Piasa;
using static Encounter;

static class PiasaTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2762, 8073, 1415, 3.36f);
        var boss = e.Boss;
        e.Combat(true);
        Check(e.Active == null, "Distant Piasa activated");
        e.Fate(1415);
        Check(e.Module is Piasa && e.Module.Info is { GroupID: 639, NameID: 1415 }, "Incorrect Piasa registration");
        Check(e.Hints(boss).FindEnemy(boss)?.Priority == 1 &&
            e.Hints(boss, AIHints.Enemy.PriorityForbidden).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Unexpected Piasa priority");
        e.Hit(boss, (uint)AID.AutoAttack, e.Player);
        e.CheckClear();

        var inert = e.Spawn(0x2763, 0.5f, 8074, 1415);
        Move(e, inert, new(0, 4));
        e.Cast(boss, (uint)AID.FeathercutFirst, 2.5f);
        e.CheckArea(boss, 2.5f, [new(1.9f, 9.9f)], [new(2.1f, 8), new(0, 10.1f), new(0, -1)]);
        e.Stop(boss);
        e.CheckClear();
        WindUnbound();
        e.Cast(boss, (uint)AID.Molt, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Molt missing plume warning");
        e.Stop(boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Molt warning left after cast");

        Plumes(e);
        Wingbeat(e);
        Gastornis(e);
        var plumes = e.Module.Enemies((uint)OID.PlumePortentious);
        MovingPlumes(e, plumes[0], plumes[1]);
        e.Fate(0);
        Check(e.Active == null, "Piasa active after exit");
        e.Fate(1415);
        FeatherBreeze(e);
        Console.WriteLine("Piasa checks passed");
    }

    static void Move(Encounter e, Actor actor, WPos p) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, p.ToVec4()));

    static void WindUnbound()
    {
        using var e = new Encounter(0x2762, 8073, 1415, 3.36f);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.Combat(true);
        e.Cast(e.Boss, (uint)AID.WindUnbound, 3);
        var resolution = e.World.FutureTime(2.5);
        e.Advance(1);
        e.Fate(1415);
        Move(e, e.Player, new(43.3f, 0));
        Move(e, other, new(43.4f, 0));
        var hints = e.Hints();
        var wind = hints.PredictedDamage.Single();
        Check(wind.Players[0] && !wind.Players[1] && wind.Activation == resolution && wind.Type == AIHints.PredictedDamageType.Raidwide,
            "Missing Wind Unbound hitbox or timing on entry");
        Check(hints.ForbiddenZones.Count == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Expected a mitigation warning");
        e.Advance(1.3f);
        Check(e.Hints().PredictedDamage.Single().Activation == resolution, "Wind Unbound timing drifted at the end of the cast bar");
        Move(e, e.Player, new(43.4f, 0));
        e.CheckClear();
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Wind Unbound warning out of range");
        Move(e, other, default);
        var moved = e.Hints().PredictedDamage.Single();
        Check(!moved.Players[0] && moved.Players[1], "Wind Unbound ignored a party member moving into range");
        e.Hit(e.Boss, (uint)AID.WindUnbound, e.Boss);
        e.Stop(e.Boss);
        e.CheckClear();
        Move(e, e.Player, default);
        e.Cast(e.Boss, (uint)AID.WindUnbound, 3);
        Check(e.Hints().PredictedDamage.Single().Players[0], "Missing second Wind Unbound");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null, "Wind Unbound survived the boss's death");
    }

    static void FeathercutHit(Encounter e, Actor target)
    {
        var hit = new ActorCastEvent(new(ActionType.Spell, (uint)AID.Feathercut), e.Boss.InstanceID, 0, 1, default, 0, 0, default);
        hit.Targets.Add(new(target.InstanceID, default));
        e.World.Execute(new ActorState.OpCastEvent(e.Boss.InstanceID, hit));
    }

    static void Plumes(Encounter e)
    {
        var plume = e.Spawn(0x2764, 0.5f, 8075, 1415);
        var other = e.Spawn(0x2764, 0.5f, 8075, 1415);
        Move(e, e.Player, new(4, 0));
        Move(e, plume, new(6, 8));
        Move(e, other, new(0, 8));
        e.Cast(e.Boss, (uint)AID.Feathercut, 2.5f, new(6, 0));
        var aoes = e.Areas();
        var burst = aoes.Single(z => z.ActorID == plume.InstanceID);
        Check(burst.Activation == e.World.FutureTime(2.95), "Predicted sleep too late for an early burst");
        Check(aoes.Length == 2 && burst.Origin.AlmostEqual(plume.Position, 0.05f) &&
            burst.Check(new(6, 27.9f)) && !burst.Check(new(6, 28.1f)), "Wrong cast origin, plume or sleep radius");
        e.Stop(e.Boss);
        e.CheckClear();

        EscapePlume(e, plume);

        Move(e, plume, new(0, 14));
        e.Cast(e.Boss, (uint)AID.Feathercut, 2.5f, new(6, 0));
        e.CheckArea(e.Boss, 2.5f, [new(6, 5)], [new(0, 8), new(6, 11)]);
        e.Advance(2);
        FeathercutHit(e, other);
        e.Stop(e.Boss);
        var actual = e.Areas().Single();
        Check(actual.ActorID == other.InstanceID && actual.Activation == e.World.FutureTime(0.95),
            "Feathercut hit did not correct the sleep source");
        e.Hit(plume, (uint)AID.ThermalTumult, plume);
        Check(e.Areas().Length == 1, "Unrelated plume cleared the pending sleep");
        e.Advance(1);
        Check(e.Hints().ForbiddenZones.Single().activation <= e.World.CurrentTime, "The early burst was still marked as future damage");
        e.Hit(other, (uint)AID.ThermalTumult, other);
        e.CheckClear();
        FeathercutHit(e, plume);
        e.Advance(3.8f);
        Check(e.Areas().Single().ActorID == plume.InstanceID, "Earlier burst prediction shortened the fallback timeout");
        e.Advance(0.1f);
        e.CheckClear();
    }

    static void EscapePlume(Encounter e, Actor plume)
    {
        e.Cast(e.Boss, (uint)AID.Feathercut, 2.5f, new(6, 0));
        var path = new NavigationDecision.Context();
        // Destination can be an intermediate waypoint. Replan at walking speed through both deadlines.
        for (var i = 0; i < 29; ++i)
        {
            var hints = e.Hints();
            hints.Normalize();
            path.Invalidate();
            var route = NavigationDecision.Build(path, e.World.CurrentTime, hints, e.Player);
            if (route.Destination is { } dest)
            {
                var step = dest - e.Player.Position;
                Move(e, e.Player, step.Length() > 0.6f ? e.Player.Position + 0.6f * step.Normalized() : dest);
            }
            e.Advance(0.1f);
            if (i == 19)
            {
                Check(!e.Areas().Single(a => a.ActorID == e.Boss.InstanceID).Check(e.Player.Position), "Walked into Feathercut");
                FeathercutHit(e, plume);
                e.Stop(e.Boss);
            }
        }
        var burst = e.Areas().Single();
        Check(burst.Activation > e.World.CurrentTime && !burst.Check(e.Player.Position) && !e.Player.Position.InCircle(plume.Position, 20),
            "No escape before early sleep");
        e.Hit(plume, (uint)AID.ThermalTumult, plume);
        e.CheckClear();
    }

    static void MovingPlumes(Encounter e, Actor plume, Actor other)
    {
        const uint cut = (uint)AID.Feathercut;
        const uint sleep = (uint)AID.ThermalTumult;
        Move(e, plume, new(0, 7));
        Move(e, other, new(8, 7));
        e.Cast(e.Boss, cut, 2.5f);
        Move(e, plume, new(0, -1));
        e.Advance(2);
        Check(e.Areas().Single(a => a.ActorID == plume.InstanceID).Origin.AlmostEqual(plume.Position, 0.05f),
            "Moving plume left a stationary sleep warning");
        e.Hit(e.Boss, cut, e.Boss);
        e.Stop(e.Boss);
        e.CheckClear();

        // A confirmed hit must survive the end of the cast and a late resolution.
        Move(e, plume, new(0, 7));
        e.Cast(e.Boss, cut, 2.5f);
        e.Advance(2);
        FeathercutHit(e, plume);
        e.Stop(e.Boss);
        e.Advance(2.8f);
        Check(e.Areas().Single().ActorID == plume.InstanceID && e.Hints().ForbiddenZones.Single().shapeDistance.Contains(plume.Position),
            "Late sleep lost after the earliest burst time");
        e.Hit(plume, sleep, plume);
        e.CheckClear();

        // Molt can trigger surviving plumes before the next set appears.
        e.Cast(e.Boss, (uint)AID.Molt, 3);
        var fresh = e.Spawn(0x2764, 0.5f, 8075, 1415);
        Move(e, fresh, new(50, 0));
        e.Advance(0.1f);
        var old = e.Areas();
        Check(old.Length == 2 && old.All(a => a.Activation == default &&
            (a.ActorID == plume.InstanceID || a.ActorID == other.InstanceID)) &&
            e.Hints().ForbiddenZones.All(z => !z.shapeDistance.Contains(fresh.Position)), "Wrong plumes during Molt");
        e.Hit(plume, sleep, plume);
        Check(e.Areas().Single().ActorID == other.InstanceID, "One sleep cleared the other plume");
        e.Stop(e.Boss);
        e.CheckClear();

        e.World.Execute(new ActorState.OpDead(plume.InstanceID, true));
        e.World.Execute(new ActorState.OpDestroy(fresh.InstanceID));
        e.Cast(e.Boss, (uint)AID.Molt, 3);
        Check(e.Areas().Single().ActorID == other.InstanceID, "Molt included a missing or dead plume");
        e.World.Execute(new ActorState.OpDestroy(other.InstanceID));
        e.Advance(0.1f);
        e.CheckClear();
        e.Stop(e.Boss);
    }

    static void FeatherBreeze(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.FeatherBreeze, 4.5f, new(3, -2), 90.Degrees());
        e.CheckArea(e.Boss, 4.5f, [new(42.9f, -2), new(23, 17.9f), new(23, -21.9f)],
            [new(43.1f, -2), new(23, 18.1f), new(23, -22.1f), new(2, -2)]);
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.FeatherBreeze, 4.5f);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null, "Feather Breeze survived Piasa's death");
    }

    static void Wingbeat(Encounter e)
    {
        Move(e, e.Player, new(0, 5));
        e.Cast(e.Boss, (uint)AID.Wingbeat, 3);
        e.CheckArea(e.Boss, 3, [new(0, 11.9f), new(5, 9)], [new(0, 12.1f), new(6, 9), new(0, -1)]);
        Check(e.Hints().PredictedDamage.Count == 0, "Ordinary Wingbeat should be avoidable");
        var plume = e.Module.Enemies(0x2764)[0];
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(1510, 0, e.World.FutureTime(10), plume.InstanceID)));
        Check(e.Hints().PredictedDamage.Single().Players[0], "Missing damage for sleeping player in cone");
        Move(e, e.Player, new(5, 0));
        Check(e.Hints().PredictedDamage.Count == 0, "Predicted Wingbeat outside cone");
        Move(e, e.Player, new(0, 5));
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, default));
        Check(e.Hints().PredictedDamage.Count == 0, "Sleep prediction persisted after waking");
        e.Stop(e.Boss);
        e.CheckClear();
    }

    static void Gastornis(Encounter e)
    {
        Move(e, e.Player, default);
        var mob = e.Spawn(0x26B3, 0.9f, 8032);
        Move(e, mob, new(4, 0));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(mob.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(mob.InstanceID, 100));
        var soft = e.Hints(mob, AIHints.Enemy.PriorityUndesirable);
        var goal = soft.GoalZones.Single();
        Check(soft.ForbiddenZones.Count == 0 && soft.FindEnemy(mob)?.Priority == AIHints.Enemy.PriorityUndesirable &&
            goal(new(-1.8f, 0)) < 0 && goal(new(-2, 0)) == 0, "Wrong Gastornis splash preference");
        e.World.Execute(new ActorState.OpAggroPlayer(mob.InstanceID, true));
        Check(e.Hints().GoalZones.Count == 0, "Aggroed Gastornis affected positioning");
        e.Hit(mob, (uint)AID.GastornisAutoAttack, e.Player);
        e.Hit(mob, (uint)AID.Peck, e.Player);
        e.CheckClear();
    }
}
