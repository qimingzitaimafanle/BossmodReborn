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
        e.CheckArea(first, 2, [new(7.1f, 0), new(29.9f, 0)], [default, new(6.9f, 0), new(30.1f, 0)]);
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
}
