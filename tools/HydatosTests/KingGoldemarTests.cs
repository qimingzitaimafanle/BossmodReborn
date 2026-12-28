using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.KingGoldemar;
using static Encounter;

static class KingGoldemarTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2745, 7966, 1418, 2.6f);
        e.Fate(1418);
        Check(e.Active == null, "Idle King Goldemar activated");
        e.Fate(0);
        e.Combat(true);
        Check(e.Active == null, "Remote Goldemar suppressed automatic hints");
        e.Fate(1418);
        var boss = e.Boss;
        Check(e.Module is KingGoldemar && e.Module.Info is { GroupType: BossModuleInfo.GroupType.EurekaNM, GroupID: 639, NameID: 1418 },
            "Incorrect King Goldemar registration");
        Check(e.Hints(boss).FindEnemy(boss)?.Priority == 1, "Missing King Goldemar priority");
        foreach (var priority in new[] { AIHints.Enemy.PriorityForbidden, AIHints.Enemy.PriorityInvincible, AIHints.Enemy.PriorityPointless })
            Check(e.Hints(boss, priority).FindEnemy(boss)?.Priority == priority, "Restricted target reprioritized");

        e.Hit(boss, (uint)AID.AutoAttack, e.Player);
        e.Cast(boss, (uint)AID.Necromancy, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing summon warning");
        e.CheckClear();
        e.Hit(boss, (uint)AID.Necromancy, boss);
        e.Stop(boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Summon warning persisted");

        CheckKnights(e);
        CheckHellclap(e);
        CheckDunurStrike(e);
        CheckThundrisShriek();
        CheckThorCasts();
        CheckWildCasts();
        CheckSimultaneousDodges();

        var active = e.Module;
        e.World.Execute(new ActorState.OpDead(boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null && active.Components.Count == 0, "Goldemar's death left active mechanics");
        Console.WriteLine("King Goldemar checks passed");
    }

    static void CheckKnights(Encounter e)
    {
        var first = e.Spawn(0x2771, 0.9f, 7962, 1418);
        var second = e.Spawn(0x2771, 0.9f, 7962, 1418);
        e.World.Execute(new ActorState.OpMove(second.InstanceID, new WPos(10, 0).ToVec4()));
        e.Hit(first, (uint)AID.AutoAttackKnight, e.Player);
        e.CheckClear();

        // A solo player's Hellclap avoidance must coexist with the first knight's safe center.
        var tank = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, tank.InstanceID));
        e.Cast(e.Boss, (uint)AID.Hellclap, 4, tank.Position, target: tank);
        var bait = e.Module.Components.OfType<GenericBaitAway>().Single().ActiveBaits.Single();
        var solo = e.Hints();
        Check(bait.Target == tank && bait.Activation == e.World.FutureTime(3.5) && solo.PredictedDamage.Count == 0,
            "Hellclap on a non-party target was lost or attributed to the party");
        var zone = solo.ForbiddenZones.Single();
        Check(zone.activation == bait.Activation && zone.shapeDistance.Contains(new(4.9f, 0)) &&
            !zone.shapeDistance.Contains(new(5.1f, 0)), "Incorrect Hellclap radius or timing");
        e.World.Execute(new ActorState.OpMove(e.Player.InstanceID, new WPos(-6, 0).ToVec4()));
        e.Advance(1.5f);
        e.Cast(first, (uint)AID.DeadOrUndead, 4, first.Position);
        var overlap = e.Hints();
        Check(overlap.ForbiddenZones.Count == 2 && overlap.ForbiddenZones.All(z => !z.shapeDistance.Contains(e.Player.Position)),
            "Lost safe space beside Hellclap");
        Check(NavigationDecision.Build(new(), e.World.CurrentTime, overlap, e.Player).Destination == null,
            "Pathfinding pushed a safe player out of the first donut");
        e.Advance(2);
        e.Hit(e.Boss, (uint)AID.Hellclap, tank);
        e.Stop(e.Boss);
        e.CheckArea(first, 2, [new(8.1f, 0), new(29.9f, 0)], [default, new(7.9f, 0), new(30.1f, 0)]);
        e.Cast(second, (uint)AID.DeadOrUndead, 4, second.Position);
        var both = e.Hints();
        both.Normalize();
        var rings = both.ForbiddenZones;
        Check(rings.Count == 2 && rings[0].activation == e.World.FutureTime(1.5) && rings[1].activation == e.World.FutureTime(3.5),
            "Staggered knight timings collapsed");
        Check(rings.All(z => !z.shapeDistance.Contains(new(5, 0))) && rings[0].shapeDistance.Contains(second.Position) &&
            rings[1].shapeDistance.Contains(first.Position), "Incorrect overlapping donut centers");
        var path = NavigationDecision.Build(new(), e.World.CurrentTime, both, e.Player);
        Check(path.Destination is { } dest && path.TimeToGoal < 3.5f && rings.All(z => !z.shapeDistance.Contains(dest)),
            "Pathfinding missed the shared safe center");

        e.Advance(1.5f);
        // Each knight dies in the same frame as its own spell, before the action event.
        e.World.Execute(new ActorState.OpDead(first.InstanceID, true));
        Check(e.Areas().Length == 2, "Self-destruct removed a pending hit");
        e.Hit(first, (uint)AID.DeadOrUndead, first);
        e.Stop(first);
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(202, 1, e.World.FutureTime(90), first.InstanceID)));
        e.CheckArea(second, 2.5f, [default, new(39.9f, 0)], [new(5, 0), new(40.1f, 0)]);
        e.Advance(2);
        e.World.Execute(new ActorState.OpDead(second.InstanceID, true));
        e.Hit(second, (uint)AID.DeadOrUndead, second);
        e.Stop(second);
        e.CheckClear();
    }

    static void CheckHellclap(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.Hellclap, 4, e.Player.Position, target: e.Player);
        var self = e.Hints();
        Check(self.PredictedDamage.Single().Players[0] && self.ForbiddenZones.Count == 0, "Trying to dodge one's own Hellclap");
        e.Stop(e.Boss);
        e.CheckClear();

        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(12, 0).ToVec4()));
        e.Cast(e.Boss, (uint)AID.Hellclap, 4, other.Position, target: other);
        var party = e.Hints();
        var hit = party.PredictedDamage.Single();
        Check(!hit.Players[0] && hit.Players[1] && party.ForbiddenZones.Single().shapeDistance.Contains(other.Position),
            "Missing party member's Hellclap");
        e.Stop(e.Boss);
        e.CheckClear();
    }

    static void CheckDunurStrike(Encounter e)
    {
        e.Cast(e.Boss, (uint)AID.DunurStrike, 4);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing Dunur Strike warning");
        e.CheckClear();
        var left = e.Spawn(0x276F, 0.5f, 7966, 1418);
        var right = e.Spawn(0x276F, 0.5f, 7966, 1418);
        e.World.Execute(new ActorState.OpTargetable(left.InstanceID, false));
        e.World.Execute(new ActorState.OpTargetable(right.InstanceID, false));
        e.Advance(1);
        e.Cast(left, (uint)AID.DunurStrikeAOE, 4, new(-12, 0), groundTarget: true);
        e.Cast(right, (uint)AID.DunurStrikeAOE, 4, new(12, 0), groundTarget: true);
        var active = e.Module;
        e.Fate(1416);
        Check(e.Active == null && active.Components.Count == 0, "Leaving the FATE retained ground circles");
        e.Fate(1418);
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Count == 2, "Lost simultaneous casts on re-entry");
        e.Advance(2.5f);
        e.Hit(e.Boss, (uint)AID.DunurStrike, e.Boss);
        e.Stop(e.Boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0 && e.Areas().Length == 2 &&
            e.Hints().ForbiddenZones.All(z => z.activation == e.World.FutureTime(1)), "Visual resolved the helpers too soon");
        e.Advance(1);
        // Finish in reverse order and verify each circle is removed by caster.
        e.World.Execute(new ActorState.OpDead(right.InstanceID, true));
        e.Hit(right, (uint)AID.DunurStrikeAOE, e.Player);
        e.Stop(right);
        e.CheckArea(left, 0.5f, [new(-12, 7.9f)], [new(-12, 8.1f), new(12, 0), default]);
        e.World.Execute(new ActorState.OpDestroy(left.InstanceID));
        e.CheckClear();
    }

    static void Move(Encounter e, Actor actor, WPos pos) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, pos.ToVec4()));

    static void CheckThundrisShriek()
    {
        using var e = new Encounter(0x2745, 7966, 1418, 2.6f);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.Combat(true);
        Move(e, e.Boss, new(6, 0));
        Move(e, e.Player, new(55.9f, 0));
        Move(e, other, new(56.1f, 0));
        e.Cast(e.Boss, (uint)AID.ThundrisShriek, 4, e.Boss.Position);
        e.Advance(1);
        e.Fate(1418);
        var hints = e.Hints();
        Check(hints.PredictedDamage.Count == 1 && hints.ForbiddenZones.Count == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1,
            "Thundris Shriek should warn and predict damage without forcing an arena exit");
        var hit = hints.PredictedDamage.Single();
        Check(hit.Type == AIHints.PredictedDamageType.Raidwide && hit.Players[0] && !hit.Players[1] &&
            hit.Activation == e.World.FutureTime(2.5), "Incorrect Shriek range or timing on entry");
        Move(e, e.Player, new(56.1f, 0));
        e.CheckClear();
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Shriek warning outside its range");
        Move(e, other, default);
        var moved = e.Hints().PredictedDamage.Single();
        Check(!moved.Players[0] && moved.Players[1], "Shriek did not update the affected party members");
        e.Stop(e.Boss);
        e.CheckClear();
        Move(e, e.Player, default);
        e.Cast(e.Boss, (uint)AID.ThundrisShriek, 4, e.Boss.Position);
        var resolution = e.World.FutureTime(3.5);
        Check(e.Hints().PredictedDamage.Single().Players[0], "Missing close-range Shriek warning");
        e.Advance(3.3f);
        Check(e.Hints().PredictedDamage.Single().Activation == resolution, "Shriek timing drifted at the end of the cast bar");
        e.Advance(0.2f);
        e.Hit(e.Boss, (uint)AID.ThundrisShriek, e.Boss);
        e.Stop(e.Boss);
        e.CheckClear();
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Shriek warning persisted after resolution");
    }

    static void CheckThorCasts()
    {
        using var e = new Encounter(0x2745, 7966, 1418, 2.6f);
        var first = e.Spawn(0x26BE, 1.2f);
        var second = e.Spawn(0x26BE, 1.2f);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, first, new(2, 0));
        Move(e, second, new(50, 0));
        Move(e, other, new(-10, 0));
        e.Fate(1418);
        e.Hit(first, (uint)AID.ThorAutoAttack, other);
        e.Cast(first, (uint)AID.SpinningKick, 3, first.Position);
        Check(e.Active == null, "Spinning Kick activated an idle boss");
        e.Combat(true);
        e.CheckArea(first, 3, [new(4.9f, 0)], [new(5.1f, 0)]);
        e.Stop(first);
        e.Cast(e.Boss, (uint)AID.Hellclap, 4, other.Position, target: other);
        e.Cast(first, (uint)AID.LightningBolt, 3, new(0, 4), groundTarget: true);
        e.Advance(0.5f);
        e.Cast(second, (uint)AID.LightningBolt, 3, new(0, 4), groundTarget: true);
        Move(e, other, new(-2, -5));
        var zones = e.Hints().ForbiddenZones;
        Check(zones.Count == 3 && zones.Count(z => z.shapeDistance.Contains(default)) == 2 &&
            zones.Count(z => z.shapeDistance.Contains(other.Position)) == 1, "Lightning Bolts obscured a moving Hellclap");
        e.Hit(first, (uint)AID.LightningBolt, e.Player);
        e.Stop(first);
        e.Stop(e.Boss);
        e.CheckArea(second, 3, [new(0, 8.9f)], [new(0, 9.1f), second.Position]);
        e.Stop(second);
        e.Cast(second, (uint)AID.SpinningKick, 3, second.Position);
        e.Cast(e.Spawn((uint)OID.HydatosWraith, 2), (uint)AID.LightningBolt, 3, default, groundTarget: true);
        e.CheckClear();
        Move(e, e.Player, second.Position);
        e.CheckArea(second, 3, [second.Position], [default]);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null, "Spinning Kick kept the module alive after Goldemar died");
    }

    static void CheckWildCasts()
    {
        using var e = new Encounter(0x2745, 7966, 1418, 2.6f);
        var wraith = e.Spawn((uint)OID.HydatosWraith, 2);
        var grenade = e.Spawn((uint)OID.HydatosGrenade, 1.2f);
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new ActorState.OpCombat(grenade.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(grenade.InstanceID, other.InstanceID));
        e.World.Execute(new ActorState.OpCombat(wraith.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(wraith.InstanceID, other.InstanceID));
        Move(e, wraith, new(42, 0));
        Move(e, grenade, new(0, 4));
        e.Fate(1418);
        e.Cast(grenade, (uint)AID.Burst, 3, grenade.Position);
        Check(e.Active == null, "An ambient cast activated Goldemar");
        e.Combat(true);
        e.CheckArea(grenade, 3, [new(0, 9.9f)], [new(0, 10.1f)]);
        e.Stop(grenade);
        e.Cast(grenade, (uint)AID.Mutation, 5);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing grenade mutation");
        e.CheckClear();
        e.Stop(grenade);
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var prefer = e.Hints().GoalZones.Single();
        Check(prefer(new(6.1f, 4)) < 0 && prefer(new(6.3f, 4)) == 0, "Incorrect incidental hit range");
        e.World.Execute(new ActorState.OpSizeChange(grenade.InstanceID, 1.5f));
        var after = e.Hints().GoalZones.Single();
        Check(after(new(6.3f, 4)) < 0 && after(new(6.6f, 4)) == 0 && prefer(new(6.3f, 4)) == 0,
            "Mutation changed a previous frame's positioning snapshot");
        e.World.Execute(new ActorState.OpAggroPlayer(grenade.InstanceID, true));
        e.Cast(grenade, (uint)AID.BurstMutated, 2, grenade.Position);
        e.CheckArea(grenade, 2, [new(0, 9.9f)], [new(0, 10.1f)]);
        Check(e.Hints().GoalZones.Count == 0, "Avoided pulling an already engaged grenade");
        e.Stop(grenade);
        e.Cast(wraith, (uint)AID.AccursedPox, 3.5f, new(2, 0), groundTarget: true, interruptible: true);
        e.CheckArea(wraith, 3.5f, [default, new(9.9f, 0)], [new(10.1f, 0), wraith.Position]);
        Check(!e.Hints(wraith).FindEnemy(wraith)!.ShouldBeInterrupted, "Attempted to engage a stranger's wraith");
        e.World.Execute(new ActorState.OpTarget(wraith.InstanceID, e.Player.InstanceID));
        Check(e.Hints(wraith).FindEnemy(wraith)!.ShouldBeInterrupted &&
            !e.Hints(wraith, AIHints.Enemy.PriorityForbidden).FindEnemy(wraith)!.ShouldBeInterrupted,
            "Accursed Pox interrupt ignored aggro or exclusions");
        e.Advance(1);
        e.Fate(0);
        Check(e.Active == null, "Accursed Pox retained Goldemar on exit");
        e.Fate(1418);
        e.CheckArea(wraith, 2.5f, [new(-5.9f, 0)], [new(-6.1f, 0)]);
        e.Stop(wraith);
        e.CheckClear();
        e.Cast(wraith, (uint)AID.AccursedPox, 3.5f, new(-60, 0), groundTarget: true, interruptible: true);
        Check(!e.Hints(wraith).FindEnemy(wraith)!.ShouldBeInterrupted, "Interrupt outside the arena");
        e.CheckClear();
        Move(e, e.Player, new(-55, 0));
        e.CheckArea(wraith, 3.5f, [new(-55, 0)], [new(-51, 0)]);
        e.Stop(wraith);
        Move(e, e.Player, default);
        e.Cast(wraith, (uint)AID.AccursedPox, 3.5f, default, groundTarget: true);
        Check(!e.Hints(wraith).FindEnemy(wraith)!.ShouldBeInterrupted, "Uninterruptible cast marked for interrupt");
        e.Hit(wraith, (uint)AID.AccursedPox, e.Player);
        e.Stop(wraith);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(1511, 0, e.World.FutureTime(10), wraith.InstanceID)));
        var marked = e.Hints();
        Check(marked.ShouldCleanse[0] && !marked.ShouldCleanse[1] && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1,
            "Petrification cleanse missing or misattributed");
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, default));
        Check(e.Hints().ShouldCleanse == default, "Petrification prompt survived status loss");
        e.CheckClear();
    }

    static void CheckSimultaneousDodges()
    {
        using var e = new Encounter(0x2745, 7966, 1418, 2.6f);
        e.Combat(true);
        e.Fate(1418);
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        var knight = e.Spawn((uint)OID.KingsKnight, 0.9f, fate: 1418);
        var wraith = e.Spawn((uint)OID.HydatosWraith, 2);
        var grenade = e.Spawn((uint)OID.HydatosGrenade, 1.5f);
        Move(e, knight, new(8, 0));
        Move(e, wraith, new(-24, 0));
        Move(e, grenade, new(1, -4));
        Move(e, e.Player, new(3, 0));
        e.Cast(knight, (uint)AID.DeadOrUndead, 4, knight.Position);
        e.Advance(1);
        e.Cast(wraith, (uint)AID.AccursedPox, 3.5f, new(0, -4), groundTarget: true, interruptible: true);
        e.Cast(grenade, (uint)AID.BurstMutated, 2, grenade.Position);
        var hints = e.Hints();
        Check(hints.ForbiddenZones.Count == 3 && hints.ForbiddenZones.Count(z => z.shapeDistance.Contains(e.Player.Position)) == 2,
            "Missing overlapping ground circle, Burst or knight's donut");
        for (var i = 0; i < 27; ++i)
        {
            hints = e.Hints();
            hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 5.6f));
            hints.Normalize();
            var nav = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
            if (nav.Destination is { } dst)
            {
                var delta = dst - e.Player.Position;
                Move(e, e.Player, delta.Length() > 0.6f ? e.Player.Position + 0.6f * delta.Normalized() : dst);
            }
            e.Advance(0.1f);
            if (i == 14)
            {
                Check(!e.Player.Position.InCircle(grenade.Position, 6), "Did not escape the faster Burst");
                e.Stop(grenade);
            }
            if (i == 24)
            {
                Check(e.Player.Position.InCircle(knight.Position, 8), "Left the safe center to dodge Accursed Pox");
                e.Stop(knight);
            }
        }
        Check(!e.Player.Position.InCircle(new(0, -4), 8), "Failed to dodge Accursed Pox");
        e.Stop(wraith);
        e.CheckClear();
    }
}
