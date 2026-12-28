using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using BossMod.Stormblood.Foray.Hydatos.Barong;
using static Encounter;

static class BarongTests
{
    public static void Run()
    {
        using var e = new Encounter(0x2746, 7965, 1420, 7);
        var boss = e.Boss;
        e.Combat(true);
        e.Cast(boss, (uint)AID.BlisteringRoar, 3.5f, facing: 90.Degrees());
        Check(e.Active == null, "Remote Barong activated");
        e.Fate(1420);
        Check(e.Module is Barong && e.Module.Info is { GroupID: 639, NameID: 1420 }, "Wrong Barong registration");
        e.CheckArea(boss, 3.5f, [new(39.9f, 9.9f), new(1, -9.9f)], [new(40.1f, 0), new(-1, 0), new(5, 10.1f)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.MarkOfTheBeast, 3);
        e.CheckArea(boss, 3, [new(0, 11.9f), new(-8, 5)], [new(0, 12.1f), new(9, 5), new(0, -1)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.LavaDome, 3);
        e.CheckArea(boss, 3, [new(-17.9f, 0)], [new(0, 18.1f)]);
        e.Stop(boss);
        e.CheckClear();

        CheckSurge(e);
        CheckEncinder(e);
        CheckSpikes(e);
        CheckFirespit(e);
        CheckVolcanicGlow();
        CheckFires(e);
        Console.WriteLine("Barong checks passed");
    }

    static void CheckSurge(Encounter e)
    {
        var boss = e.Boss;
        var ally = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, ally.InstanceID, false)));
        Move(e, ally, new(40.1f, 0));
        e.Cast(boss, (uint)AID.PyroclasticSurge, 3);
        var damage = e.Hints().PredictedDamage.Single();
        Check(damage.Activation == e.World.FutureTime(2.5) && damage.Players[0] && !damage.Players[1] &&
            e.Hints().ForbiddenZones.Count == 0, "Wrong surge timing, mask or movement");
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && e.Module.CalculateGlobalHints(ally).Count == 0,
            "Surge warning ignored range");
        Move(e, ally, new(39.9f, 0));
        Check(e.Hints().PredictedDamage.Single().Players[1], "Surge did not update for a moving ally");
        e.Hit(boss, (uint)AID.PyroclasticSurge, boss);
        e.Stop(boss);
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, new(267, 0, e.World.FutureTime(30), ally.InstanceID)));
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(267, 0, e.World.FutureTime(30), boss.InstanceID)));
        var cleanse = e.Hints().ShouldCleanse;
        Check(cleanse[0] && !cleanse[1] && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1, "Wrong Burns source");
        e.CheckClear();
        e.Hit(boss, (uint)AID.PyroclasticSurgeRepeat, boss);
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, new(267, 0, e.World.FutureTime(30), boss.InstanceID)));
        Check(e.Hints().ShouldCleanse[1], "No cleanse on the instant surge");
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, default));
        e.World.Execute(new ActorState.OpStatus(ally.InstanceID, 0, default));
        Check(e.Hints().ShouldCleanse == default && e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0,
            "Burns hint remained after cleanse");
        e.CheckClear();
    }

    static void CheckEncinder(Encounter e)
    {
        var ally = e.World.Party[1]!;
        Move(e, ally, new(50.1f, 0));
        e.Cast(e.Boss, (uint)AID.Encinder, 4);
        e.Advance(1);
        e.Fate(0);
        e.Fate(1420);
        var hints = e.Hints();
        var raidwide = hints.PredictedDamage.Single();
        Check(raidwide.Players[0] && !raidwide.Players[1] && raidwide.Activation == e.World.FutureTime(2.5) &&
            hints.ForbiddenZones.Count == 0, "Encinder range, timing or movement incorrect");
        Check(e.Module.CalculateGlobalHints(ally).Count == 0, "Encinder warned a distant player");
        Move(e, ally, new(49.9f, 0));
        Check(e.Module.CalculateGlobalHints(ally).Count == 1 && e.Hints().PredictedDamage.Single().Players[1],
            "Encinder did not follow the party into range");
        e.Stop(e.Boss);
        e.CheckClear();
    }

    static void CheckFirespit(Encounter e)
    {
        var helper = e.Spawn((uint)OID.FirespitHelper, 0.5f, 7965, 1420);
        e.World.Execute(new ActorState.OpTargetable(helper.InstanceID, false));
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, other, new(-8, 0));
        void Mark(Actor actor) => e.World.Execute(new ActorState.OpIcon(actor.InstanceID, (uint)IconID.Firespit, actor.InstanceID));
        Mark(other);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.Firespit, 5);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && e.Hints().ForbiddenZones.Count == 0,
            "Firespit guessed a target before the marker");
        e.Advance(1);
        Mark(other);
        var due = e.World.FutureTime(5);
        e.Advance(0.2f);
        Mark(other);
        var mark = e.Module.Components.OfType<GenericBaitAway>().Single().ActiveBaits.Single();
        Check(mark.Target == other && mark.Activation == due, "Duplicate icon delayed Firespit");
        Move(e, other, new(9, 0));
        e.Advance(3.3f);
        e.Hit(e.Boss, (uint)AID.Firespit, e.Boss);
        e.Stop(e.Boss);
        var hints = e.Hints();
        var zone = hints.ForbiddenZones.Single();
        Check(zone.activation == due && hints.PredictedDamage.Count == 0 && zone.shapeDistance.Contains(new(14.9f, 0)) &&
            !zone.shapeDistance.Contains(new(15.1f, 0)) && !zone.shapeDistance.Contains(new(-8, 0)),
            "Firespit did not follow a non-party target beyond the visual");
        e.Hit(helper, (uint)AID.FirespitAOE, e.Player);
        Check(e.Hints().ForbiddenZones.Count == 1, "Different target removed the marker");
        e.Hit(helper, (uint)AID.FirespitAOE, other);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.Firespit, 5);
        Mark(e.Player);
        var self = e.Hints();
        Check(self.PredictedDamage.Single().Players[0] && !self.ForbiddenZones.Any(z => z.shapeDistance.Contains(e.Player.Position)),
            "Personal Firespit became a circle chasing the player");
        e.Stop(e.Boss);
        e.CheckClear();
        e.Cast(e.Boss, (uint)AID.Firespit, 5);
        Mark(other);
        e.Hit(e.Boss, (uint)AID.Firespit, e.Boss);
        e.Stop(e.Boss);
        e.Advance(5.6f);
        e.CheckClear();
    }

    static void CheckVolcanicGlow()
    {
        using var e = new Encounter(0x2746, 7965, 1420, 7);
        e.Fate(1420);
        e.Combat(true);
        var glow = e.Spawn((uint)OID.VolcanicGlowHelper, 0.5f, 7965, 1420);
        Move(e, glow, new(24, 0));
        e.World.Execute(new ActorState.OpTargetable(glow.InstanceID, false));
        e.Cast(e.Boss, (uint)AID.VolcanicGlow, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Missing Volcanic Glow warning");
        e.CheckClear();
        e.Hit(e.Boss, (uint)AID.VolcanicGlow, e.Boss);
        e.Stop(e.Boss);
        e.Cast(glow, (uint)AID.VolcanicGlowAOE, 7, glow.Position);
        e.Fate(0);
        e.Fate(1420);
        e.CheckArea(glow, 7, [new(-7.4f, 0), new(24, 31.4f)], [new(-7.6f, 0), new(24, 31.6f)]);
        var fire = e.Spawn((uint)OID.BarongsFire, 1.5f, 7959, 1420);
        Move(e, fire, new(-9, 6));
        e.World.Execute(new ActorState.OpTargetable(fire.InstanceID, false));
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        Move(e, other, new(-9, -9));
        e.Advance(1);
        e.Cast(e.Boss, (uint)AID.Firespit, 5);
        e.Advance(0.8f);
        e.World.Execute(new ActorState.OpIcon(other.InstanceID, (uint)IconID.Firespit, other.InstanceID));
        var all = e.Hints();
        Check(all.ForbiddenZones.Count == 3 && all.TemporaryObstacles.Count == 1, "Overlapping marks replaced a fire or the blast");
        all.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 10));
        all.Normalize();
        var nav = NavigationDecision.Build(new(), e.World.CurrentTime, all, e.Player);
        Check(nav.Destination is { } dst && nav.TimeToGoal < 4.7f && !all.ForbiddenZones.Any(z => z.shapeDistance.Contains(dst)),
            "No escape from the blast between the two smaller circles");
        e.Stop(glow);
        Check(e.Hints().ForbiddenZones.Count == 2, "Cancelling the blast also cleared a fire or a bait");
        e.Fate(0);
        Check(e.Active == null, "FATE exit retained the blast");
        e.Fate(1420);
        Check(e.Hints().ForbiddenZones.Count == 1 && e.Module.CalculateGlobalHints(e.Player).Count == 1,
            "Late entry invented an unseen Firespit target");
        e.Stop(e.Boss);
        e.Cast(e.Boss, (uint)AID.Encinder, 4);
        var module = e.Module;
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null && module.Components.Count == 0, "Death left Encinder active");
    }

    static void CheckSpikes(Encounter e)
    {
        var boss = e.Boss;
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, boss.InstanceID));
        e.Cast(boss, (uint)AID.BlazeSpikes, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && !e.Hints(boss).FindEnemy(boss)!.Spikes,
            "Missing Blaze Spikes cast hint or premature retaliation");
        e.Stop(boss);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(197, 0, e.World.FutureTime(60), boss.InstanceID)));
        e.Fate(0);
        Check(e.Active == null, "Leaving the event retained Barong");
        e.Fate(1420);
        Check(e.Hints(boss).FindEnemy(boss) is { Priority: 1, Spikes: true } &&
            e.Hints(boss, AIHints.Enemy.PriorityForbidden).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Joining during spikes lost the warning or overrode a restricted target");
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1, "No warning while targeting Barong");
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, 0));
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0, "Warning applied to an unrelated target");
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        Check(!e.Hints(boss).FindEnemy(boss)!.Spikes, "Retaliation lingered after status loss");
        e.CheckClear();
    }

    static void CheckFires(Encounter e)
    {
        Actor SpawnFire(WPos pos, uint fate = 1420)
        {
            var fire = e.Spawn(0x2775, 1.5f, 7959, fate);
            Move(e, fire, pos);
            e.World.Execute(new ActorState.OpTargetable(fire.InstanceID, false));
            return fire;
        }
        var first = SpawnFire(new(16, 0));
        var second = SpawnFire(new(-14, 0));
        SpawnFire(default, 0);
        e.Fate(0);
        e.Fate(1420);
        var fires = e.Areas();
        var zone = fires.Single(z => z.ActorID == first.InstanceID);
        Check(fires.Length == 2 && zone.Check(new(20.9f, 0)) && !zone.Check(new(21.1f, 0)),
            "Wrong fire range or source after late entry");
        Move(e, e.Player, first.Position);
        var inside = e.Hints();
        Check(inside.TemporaryObstacles.Count == 1 && inside.ForbiddenZones.Any(z => z.shapeDistance.Contains(e.Player.Position)) &&
            NavigationDecision.Build(new(), e.World.CurrentTime, inside, e.Player).Destination is { } exit && !zone.Check(exit),
            "A fire underneath the player must allow an escape");

        Move(e, e.Player, new(6, 0));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        Check(e.Hints().GoalZones.Count == 0, "Positioning without targeting Barong");
        e.World.Execute(new ActorState.OpTarget(e.Player.InstanceID, e.Boss.InstanceID));
        var edge = e.Hints().GoalZones.Single();
        Check(edge(new(8, 0)) > edge(default) && edge(new(11, 0)) == 0, "Positioning must preserve melee range");
        Check(edge(new(9, 0)) > edge(new(8, 0)) && edge(new(9, 0)) < 1, "Did not prefer a head start within melee range");
        Move(e, e.Player, new(8, 0));
        Check(e.Hints().GoalZones.Count == 1, "Lost the preference just beyond the hitbox");
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, e.Player.InstanceID));
        Check(e.Hints().GoalZones.Count == 0, "Moved the boss's target between casts");
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, 0));
        Move(e, e.Player, new(9, 0));
        Check(e.Hints().GoalZones.Count == 0, "Unnecessary goal near the edge of melee range");
        Move(e, e.Player, new(6, 0));
        e.Cast(e.Boss, (uint)AID.LavaDome, 3);
        var hints = e.Hints();
        Check(hints.ForbiddenZones.Count == 3 && hints.TemporaryObstacles.Count == 2 && hints.GoalZones.Count == 0 &&
            e.Areas().Length == 3, "Missing hazard or stale positioning goal during Lava Dome");
        // Destination is a waypoint. Follow each turn around the fire until the cast finishes.
        for (var step = 0; step < 25; ++step)
        {
            hints = e.Hints();
            hints.GoalZones.Add(AIHints.GoalSingleTarget(e.Boss.Position, 10, 1));
            var nav = NavigationDecision.Build(new(), e.World.CurrentTime, hints, e.Player);
            if (nav.Destination is { } waypoint)
            {
                var to = waypoint - e.Player.Position;
                Move(e, e.Player, e.Player.Position + (to.LengthSq() > 0.36f ? 0.6f * to.Normalized() : to));
            }
            Check(fires.All(fire => !fire.Check(e.Player.Position)), "Lava Dome path crossed a fire");
            e.Advance(0.1f);
        }
        Check(e.Areas().All(z => !z.Check(e.Player.Position)), "Did not escape Lava Dome in time");
        e.Stop(e.Boss);
        e.World.Execute(new ActorState.OpDead(first.InstanceID, true));
        e.Hit(first, (uint)AID.Burn, first);
        Check(e.Areas().Single().ActorID == second.InstanceID && e.Hints().ForbiddenZones.Count == 1,
            "Explosion did not clear exactly one fire");
        e.World.Execute(new ActorState.OpDestroy(second.InstanceID));
        e.CheckClear();
        Move(e, e.Player, default);
        Check(e.Hints().GoalZones.Count == 0 && e.Hints().TemporaryObstacles.Count == 0, "Fire hints survived despawn");
        SpawnFire(new(5, 5));
        e.Cast(e.Boss, (uint)AID.VolcanicGlow, 3);
        Check(e.Areas().Length == 1, "Speculative follow-up on visual cast");
        var active = e.Module;
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null && active.Components.Count == 0, "Fire persisted after Barong's death");
    }

    static void Move(Encounter e, Actor actor, WPos pos) => e.World.Execute(new ActorState.OpMove(actor.InstanceID, pos.ToVec4()));
}
