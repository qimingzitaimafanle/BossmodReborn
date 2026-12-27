using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Ovni;
using static Encounter;

static class OvniTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2685, 8060, 1424, 16);
        var boss = e.Boss;
        var marked = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.Fate(1424);
        e.Combat(true);
        Check(e.Module is Ovni, "Wrong module for Ovni");
        var shower = e.Module.Components.OfType<GenericStackSpread>().Single();
        void CheckStorm(float delay)
        {
            var spread = shower.Spreads.Single();
            var zone = e.Hints().ForbiddenZones.Single();
            Check(spread.Target == marked && spread.Radius == 20 && zone.activation == spread.Activation, "Wrong Ion Storm target or radius");
            Check(Math.Abs((zone.activation - e.World.FutureTime(delay)).TotalMilliseconds) < 1, "Wrong Ion Storm timing");
            Check(zone.shapeDistance.Contains(marked.Position + new WDir(19.9f, 0)) &&
                !zone.shapeDistance.Contains(marked.Position + new WDir(22, 0)), "Wrong Ion Storm center");
        }

        // The player may be solo and the marker may belong to someone outside the party.
        e.Cast(boss, (uint)AID.IonShower, 5, target: marked);
        e.World.Execute(new ActorState.OpIcon(marked.InstanceID, (uint)IconID.IonShower, marked.InstanceID));
        Check(e.Hints().ForbiddenZones.Count == 1, "Solo player missing Ion Storm avoidance");
        Check(e.Hints().PredictedDamage.Count == 0, "Other player's Ion Shower predicted on the party");
        CheckStorm(10.7f);
        e.Advance(4.5f);
        e.Hit(boss, (uint)AID.IonShower, marked);
        e.Stop(boss);
        e.World.Execute(new ActorState.OpMove(marked.InstanceID, new WPos(25, 0).ToVec4()));
        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, new(562, 0, e.World.FutureTime(12), boss.InstanceID)));
        CheckStorm(6.2f);
        e.Hit(boss, (uint)AID.AutoAttack1, e.Player);
        e.Hit(boss, (uint)AID.IonStorm, e.Player);
        CheckStorm(6.2f);
        e.Advance(6.2f);
        e.Hit(boss, (uint)AID.IonStorm, marked);
        CheckStorm(2.1f);
        e.Advance(2);
        e.Hit(boss, (uint)AID.IonStorm, marked);
        CheckStorm(2.1f);
        e.Advance(2.2f);
        e.Hit(boss, (uint)AID.IonStorm, marked);
        e.CheckClear();
        Check(shower.Spreads.Count == 0, "Third Ion Storm left a marker");
        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, default));

        // Recover in-flight casts on module activation, even without a new icon.
        e.Combat(false);
        e.Cast(boss, (uint)AID.IonShower, 5, target: e.Player);
        e.Combat(true);
        shower = e.Module.Components.OfType<GenericStackSpread>().Single();
        var targeted = e.Hints();
        var damage = targeted.PredictedDamage.Single();
        Check(damage.Players[0] && damage.Activation == e.World.FutureTime(4.5), "Missing initial Ion Shower hit");
        Check(targeted.GoalZones.Count > 0 && targeted.ForbiddenZones.Count == 0, "Marked player must bait before the stun");
        e.Stop(boss);
        Check(shower.Spreads.Count == 0 && e.Hints().GoalZones.Count == 0, "Cancelled Ion Shower retained the bait");
        e.CheckClear();

        e.Cast(boss, (uint)AID.IonShower, 5, target: e.Player);
        e.Hit(boss, (uint)AID.IonShower, e.Player);
        e.Stop(boss);
        Check(e.Hints().GoalZones.Count == 0 && shower.Spreads.Count == 1, "Bait should end at the stun");
        e.Advance(13);
        Check(shower.Spreads.Count == 0, "Lost storm events left a permanent spread");

        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, new(562, 0, e.World.FutureTime(5), boss.InstanceID)));
        CheckStorm(1.3f);
        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, default));
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, new(562, 0, e.World.FutureTime(12), e.Player.InstanceID)));
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(marked.InstanceID, 0, default));

        var ogre = e.Spawn((uint)OID.UnfoundOgre, 1.3f);
        e.Hit(ogre, (uint)AID.AutoAttack2, e.Player);
        e.Hit(ogre, (uint)AID.StraightPunch, e.Player);
        e.CheckClear();
        e.Cast(ogre, (uint)AID.PlainPound, 3);
        e.CheckArea(ogre, 3, [new(0, 5.9f)], [new(0, 6.1f)]);
        e.Cast(boss, (uint)AID.PullOfTheVoid, 3);
        Check(e.Areas().Single().ActorID == ogre.InstanceID, "Pull cleared an overlapping ogre cast");
        e.Stop(ogre);
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.ConcussiveOscillation, 5);
        e.CheckArea(boss, 5, [new(23.9f, 0)], [new(24.1f, 0)]);
        e.Cast(boss, (uint)AID.TorrentialTorment, 5);
        e.CheckArea(boss, 5, [new(0, 55.9f), new(4, 10)], [new(0, 56.1f), new(4.3f, 10)]);
        e.Cast(boss, (uint)AID.RockHard, 3, new(12, 0), groundTarget: true);
        e.CheckArea(boss, 3, [new(12, 7.9f)], [new(12, 8.1f), default]);
        e.Cast(boss, (uint)AID.PullOfTheVoid, 3);
        var pull = e.Module.Components.OfType<GenericKnockback>().Single();
        var kb = pull.ActiveKnockbacks(0, e.Player)[0];
        Check(kb.Kind == GenericKnockback.Kind.TowardsOrigin && kb.Distance == 30 && kb.MinDistance == 16.5f, "Wrong pull");
        e.World.Execute(new ActorState.OpMove(e.Player.InstanceID, new WPos(25, 0).ToVec4()));
        Check(pull.CalculateMovements(0, e.Player).Single().to == new WPos(16.5f, 0), "Pull through hitbox");
        e.Cast(boss, (uint)AID.Megastorm, 5);
        Check(pull.ActiveKnockbacks(0, e.Player).Length == 0, "Pull survived into Megastorm");
        e.CheckArea(boss, 5, [new(5.1f, 0), new(39.9f, 0)], [new(4.9f, 0), new(40.1f, 0)]);
        e.Stop(boss);
        e.CheckClear();

        e.Cast(boss, (uint)AID.Fluorescence, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0 && !e.Hints(boss).FindEnemy(boss)!.ShouldBeDispelled, "Dispel timing");
        e.Stop(boss);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new((uint)SID.DamageUp, 1, default, boss.InstanceID)));
        Check(e.Hints(boss).FindEnemy(boss)!.ShouldBeDispelled, "Missing dispel");
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        Check(!e.Hints(boss).FindEnemy(boss)!.ShouldBeDispelled, "Stale dispel");
        e.Cast(boss, (uint)AID.VitriolicBarrage, 4);
        e.World.Execute(new PartyState.OpModify(1, new(2, marked.InstanceID, false)));
        e.World.Execute(new ActorState.OpMove(marked.InstanceID, new WPos(41.1f, 0).ToVec4()));
        var barrage = e.Hints().PredictedDamage.Single();
        Check(barrage.Players[0] && !barrage.Players[1] && barrage.Activation == e.World.FutureTime(3.5) &&
            e.Hints().ForbiddenZones.Count == 0, "Wrong Barrage mitigation or range");
        e.World.Execute(new ActorState.OpMove(marked.InstanceID, new WPos(40.9f, 0).ToVec4()));
        Check(e.Hints().PredictedDamage.Single().Players[1], "Missing Barrage damage at the edge");
        e.Stop(boss);
        e.CheckClear();
        e.Cast(boss, (uint)AID.IonShower, 5, target: marked);
        e.World.Execute(new ActorState.OpDead(boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null, "Ovni still active after death");
        CheckPersonalBait();
        Console.WriteLine("Ovni checks passed");
    }

    static void CheckPersonalBait()
    {
        using var e = new Encounter(0x2685, 8060, 1424, 16);
        var party = new List<Actor>();
        foreach (var p in new WPos[] { new(0, 0), new(6, 0), new(-6, 0), new(0, -6) })
        {
            var other = e.Spawn(0, 0.5f, type: ActorType.Player);
            e.World.Execute(new ActorState.OpMove(other.InstanceID, p.ToVec4()));
            party.Add(other);
        }
        e.Combat(true);
        e.Cast(e.Boss, (uint)AID.IonShower, 5, target: e.Player);
        Check(e.Active == null, "Remote Ovni activated");
        e.Fate(1424);
        var hints = e.Hints();
        var bait = hints.GoalZones.Single();
        Check(bait(new(0, 22)) > bait(new(0, -22)) && bait(new(0, -22)) > bait(default) && bait(new(0, 27)) == 0,
            "Bait should prefer exposing fewer players within the remaining run distance");
        hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 19, 1));
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
        Check(path.Destination is { } dst && path.TimeToGoal < 4.5f && party.All(p => !p.Position.InCircle(dst, 20)),
            "Melee goal pinned Ion Shower in the crowd");
        var ogre = e.Spawn(0x26BF, 1.3f, 8044);
        e.Cast(ogre, (uint)AID.PlainPound, 3, path.Destination!.Value);
        var avoid = e.Hints();
        var detour = NavigationDecision.Build(new(), e.World.CurrentTime, avoid, e.Player);
        Check(detour.Destination is { } alt && !avoid.ForbiddenZones.Single().shapeDistance.Contains(alt),
            "Bait overrode an active hazard");
        e.Stop(ogre);
        var oldScore = bait(new(0, 22));
        e.World.Execute(new ActorState.OpMove(party[0].InstanceID, new WPos(0, 15).ToVec4()));
        Check(bait(new(0, 22)) == oldScore && e.Hints().GoalZones.Single()(new(0, 22)) < oldScore, "Stale or mutable player snapshot");
        e.World.Execute(new ClientState.OpActiveFateChange(new(1424, new WPos(0, -14).ToVec3(), 25, 0, 0, 0)));
        var bounded = e.Hints().GoalZones.Single();
        Check(bounded(new(0, 22)) == 0 && bounded(new(0, -22)) > 0, "Bait steered out of the active FATE");
        e.Advance(3);
        Check(e.Hints().GoalZones.Single()(new(0, -22)) == 0, "Late bait retained an unreachable destination");
        e.Hit(e.Boss, (uint)AID.IonShower, e.Player);
        e.Stop(e.Boss);
        for (var i = 0; i < 3; ++i)
        {
            Check(e.Hints().GoalZones.Count == 0, "Marked player kept baiting after stun");
            e.CheckClear();
            e.Hit(e.Boss, (uint)AID.IonStorm, e.Player);
        }
        Check(e.Module.Components.OfType<GenericStackSpread>().Single().Spreads.Count == 0, "Personal Ion Storm persisted");
        e.Fate(1419);
        Check(e.Active == null, "Ovni retained control in a different FATE");
    }
}
