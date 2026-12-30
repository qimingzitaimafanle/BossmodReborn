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

    public static void LunarCry()
    {
        WPos center = new(-830, 190);
        using var f = new Fight(0x319C, 0, 0, center, 975, 778);
        foreach (var side in new[] { 1, -1 })
        {
            var pillar = f.Spawn(0x319E, 0);
            f.World.Execute(new ActorState.OpSizeChange(pillar.InstanceID, 3));
            f.Move(pillar, center + new WDir(-15 * side, 12.5f * side));
        }
        f.Cast(f.Boss, 23588, 14, 0);
        var winds = new List<Actor>();
        foreach (var (x, z) in new[] { (-24, 18), (24, 6), (-24, -6), (24, -18) })
        {
            var wind = f.Spawn(0x319D, 0);
            winds.Add(wind);
            f.Move(wind, center + new WDir(x, z));
            f.Cast(wind, 23586, 9, x < 0 ? 90 : -90);
        }
        var hints = f.Hints();
        bool Danger(float x, float z) => hints.ForbiddenZones.Any(a => a.Item1.Contains(center + new WDir(x, z)));
        Check(hints.ForbiddenZones.Count == 5 && Danger(-16.2f, 12.2f), "Wall-safe wind landing too far from cover");
        Check(!Danger(19, 9) && !Danger(-19, -9) && Danger(14, 9), "Missing feasible wind lanes");
        f.Move(f.Player, center + new WDir(-8.9f, 8.1f));
        hints.Normalize();
        var nav = NavigationDecision.Build(new(), f.World.CurrentTime, hints, f.Player);
        Check(nav.Destination != null && nav.TimeToGoal < 8, "Cannot reach wind setup");
        f.World.Execute(new ActorState.OpStatus(f.Player.InstanceID, 0, new(160, 0, f.World.FutureTime(11), f.Player.InstanceID)));
        hints = f.Hints();
        Check(hints.ForbiddenZones.Count == 1 && !Danger(-19, 15.8f) && Danger(19, 9), "Surecast should go straight to cover");
        f.World.Execute(new ActorState.OpStatus(f.Player.InstanceID, 0, default));
        f.Step(9);
        hints = f.Hints();
        Check(hints.ForbiddenZones.Count == 4, "Late arrival forced an unreachable starting point");
        foreach (var wind in winds)
            f.Stop(wind);
        hints = f.Hints();
        Check(hints.ForbiddenZones.Count == 1 && !Danger(-19, 15.8f) && Danger(-9, 6), "Did not resume line of sight after wind");
        f.Stop(f.Boss);
        f.Empty();
    }

    public static void MagitekPlatoon()
    {
        WPos center = new(-310, -422);
        using var f = new Fight(0x1EB178, 0, 0, center, 975, 778);
        void Hit(Actor source, uint aid)
        {
            f.World.Execute(new ActorState.OpCastEvent(source.InstanceID, new(new(ActionType.Spell, aid), source.InstanceID, 0, 1, default, 0, 0, default)));
            f.Step(0.001f);
        }
        var infantry = f.Spawn(0x31B9, 0);
        f.Engage(infantry);
        f.World.Execute(new ActorState.OpDead(infantry.InstanceID, true));
        f.Step(6);
        Check(f.ActiveCount == 1, "Lost the encounter between waves");
        var satellite = f.Spawn(0x31BD, 0);
        f.Engage(satellite);
        f.Cast(satellite, 23799, 6, 0, center + new WDir(0, -10));
        Check(f.Areas().Single().Check(center + new WDir(9, -9)) && !f.Areas().Single().Check(center + new WDir(0, 11)), "Cubic Ray offset");
        f.Stop(satellite);
        var first = f.Spawn(0x31BE, 0);
        var other = f.Spawn(0x31BE, 0);
        f.World.Execute(new ActorState.OpIcon(first.InstanceID, 157, first.InstanceID));
        f.Cast(first, 22828, 8, 90);
        f.Cast(other, 22828, 8, 0);
        f.World.Execute(new ActorState.OpIcon(other.InstanceID, 156, other.InstanceID));
        f.Step(0.01f);
        Check(f.Areas().Length == 4 && f.Hints().ForbiddenZones.Count == 2, "Preview blocked current safe space");
        f.Step(7.99f);
        Hit(first, 22828);
        f.Stop(first);
        f.Stop(other);
        for (var i = 1; i <= 9; ++i)
        {
            var angle = 90 + i * 10;
            var beam = f.Areas().Single(a => a.Risky);
            Check(beam.ActorID == first.InstanceID && beam.Rotation.AlmostEqual(angle.Degrees(), 0.002f), "Beam desynchronized on cancel");
            f.Step(0.95f);
            f.Cast(first, 23803, 0.48f, angle);
            f.Step(0.48f);
            Hit(first, 23803);
            f.Stop(first);
        }
        f.Empty();
        var kampe = f.Spawn(0x31BF, 0);
        var front = f.Spawn(0x233C, 0);
        var rear = f.Spawn(0x233C, 0);
        f.Engage(kampe);
        f.Cast(kampe, 23806, 5, 0);
        Check(f.Hints().PredictedDamage.Count == 1 && f.Hints().ForbiddenZones.Count == 0, "Electromagnetic Field is raidwide");
        f.Step(5);
        Hit(kampe, 23806);
        f.Stop(kampe);
        Check(f.Hints().PredictedDamage.Count == 1, "Field lost during visual delay");
        f.Step(1.3f);
        Hit(front, 24222);
        Hit(rear, 24222);
        Check(f.Hints().PredictedDamage.Count == 0, "Field lingered");
        f.Cast(front, 23808, 5, 0);
        f.Cast(rear, 23810, 5, 180);
        f.Step(5);
        Hit(front, 23808);
        Hit(rear, 23810);
        f.Stop(front);
        f.Stop(rear);
        for (var i = 0; i < 6; ++i)
        {
            var zones = f.Hints().ForbiddenZones;
            Check(zones.Count == 2 && zones.Any(z => z.Item1.Contains(center + new WDir(0, -21.5f)))
                && !zones.Any(z => z.Item1.Contains(center + new WDir(0, 21.5f))), "Lost rear firing direction or range");
            f.Step(1.065f);
            Hit(front, 23809);
            Hit(rear, 23811);
        }
        f.Empty();
        f.Cast(first, 23803, 0.5f, 45);
        Check(f.Areas().Length == 1, "Late laser should have no speculative sequence");
        f.Step(1.2f);
        f.Empty();
        f.Move(f.Player, center + new WDir(38, 0));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Did not release on exit");
    }

    public static void PagagaReturns()
    {
        WPos center = new(199.6f, -357.9f);
        using var f = new Fight(0x337F, 1733, 1733, center, 975, 778);
        f.Cast(f.Boss, 24895, 4, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 8 }, "First pack missing");
        var trainer = f.Spawn(0x337C, 1733);
        f.Engage(trainer);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == trainer && f.Areas().Length == 1, "Pack-to-Pagaga handoff");
        f.Stop(f.Boss);
        var bird = f.Spawn(0x337D, 1733);
        var second = f.Spawn(0x337E, 1733);
        f.Engage(bird);
        f.Engage(second);
        f.Move(bird, center + new WDir(-8, 0));
        f.Move(second, center + new WDir(8, 0));
        f.Cast(bird, 24893, 4.5f, 0);
        f.Cast(second, 24893, 4.5f, 0);
        var zones = f.Hints().ForbiddenZones;
        Check(zones.Count == 2 && !zones.Any(z => z.Item1.Contains(center))
            && zones.Count(z => z.Item1.Contains(center + new WDir(6, 0))) == 1, "Two Cold Pulse rings");
        f.Stop(second);
        f.Cast(second, 24891, 3, 90);
        Check(f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2, "Different bird attacks are simultaneous");
        f.Stop(bird);
        f.Stop(second);
        f.Cast(trainer, 24886, 3, 0);
        Check(f.Areas().Length == 0 && f.Hints().PredictedDamage.Count == 1, "Raidwide must not forbid the arena");
        f.Stop(trainer);
        var hints = new AIHints();
        foreach (var target in new[] { trainer, bird, second, f.Spawn(0x337D, 1733), f.Spawn(0x337D, 1736) })
            hints.PotentialTargets.Add(new(target, target == second ? AIHints.Enemy.PriorityInvincible : AIHints.Enemy.PriorityUndesirable, false));
        f.Module.CalculateAIHints(0, f.Player, default, hints);
        Check(hints.PotentialTargets.Count(e => e.Priority == 1) == 2 && hints.PotentialTargets[2].Priority == AIHints.Enemy.PriorityInvincible, "Wrong target eligibility");
        f.Move(f.Player, center + new WDir(61, 0));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Birds kept module on exit");
    }

    public static void SiciniusProduction()
    {
        WPos center = new(-467.9f, -395.2f);
        using var f = new Fight(0x338C, 1742, 1742, center, 975, 778);
        f.Cast(f.Boss, 24874, 4, 0);
        var vanguard = f.Spawn(0x338D, 1742);
        f.Engage(vanguard);
        f.Cast(vanguard, 24875, 2.5f, 90);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == vanguard && f.Hints().ForbiddenZones.Count == 2, "Lost a pack during handoff");
        foreach (var (offset, hit) in new (WDir, bool)[] { (new(29, 2), true), (new(31, 2), false), (new(18, 3), false), (new(-3, 0), true), (new(-5, 0), false) })
        {
            var point = center + offset;
            Check(f.Areas().Any(a => a.Check(point)) == hit && f.Hints().ForbiddenZones.Any(z => z.Item1.Contains(point)) == hit, "Drill/Alarm geometry");
        }
        f.Stop(f.Boss);
        f.Stop(vanguard);
        f.Cast(vanguard, 24877, 4, 0);
        var overload = f.Areas().Single();
        Check(overload.Check(center + 59.Degrees().ToDirection() * 7) && !overload.Check(center + 61.Degrees().ToDirection() * 7)
            && !overload.Check(center + new WDir(0, 9)), "Overload bounds");
        f.Stop(vanguard);
        f.Cast(vanguard, 24876, 4, 0);
        var helper = f.Spawn(0x233C, 0);
        f.Cast(helper, 24704, 3, 0, center + new WDir(9, 0));
        f.Cast(f.Spawn(0x233C, 0), 24705, 3, 0, center + new WDir(58, 0));
        f.Cast(f.Spawn(0x233C, 1738), 24703, 3, 0, center);
        Check(f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2, "Air raid not restricted to the encounter");
        f.Stop(vanguard);
        f.Stop(helper);
        f.Empty();
    }

    public static void ForAbsentFriends()
    {
        WPos center = new(-234.1f, 260.1f);
        using var f = new Fight(0x2FAA, 1625, 1625, center);
        var beast = f.Spawn(0x2FAC, 1625);
        var other = f.Spawn(0x2FAC, 1625);
        f.Engage(beast);
        f.Engage(other);
        f.World.Execute(new ActorState.OpCastInfo(f.Boss.InstanceID, new()
        {
            Action = new(ActionType.Spell, 21281),
            TargetID = f.Boss.InstanceID,
            Location = center.ToVec3(),
            Interruptible = true,
            TotalTime = 10 - ActorCastInfo.NPCFinishDelay
        }));
        f.Step(0.1f);
        var hints = new AIHints();
        foreach (var target in new[] { f.Boss, beast })
            hints.PotentialTargets.Add(hints.RentEnemy(target.CharacterSpawnIndex, target, 0, false));
        f.Module.CalculateAIHints(0, f.Player, default, hints);
        Check(hints.PotentialTargets[0].ShouldBeInterrupted && !hints.PotentialTargets[1].ShouldBeInterrupted &&
            hints.PotentialTargets[0].Priority > hints.PotentialTargets[1].Priority, "Interrupt the healer, not its beasts");
        f.Stop(f.Boss);
        hints = new();
        hints.PotentialTargets.Add(hints.RentEnemy(f.Boss.CharacterSpawnIndex, f.Boss, 0, false));
        f.Module.CalculateAIHints(0, f.Player, default, hints);
        Check(!hints.PotentialTargets[0].ShouldBeInterrupted, "Stale interrupt");

        f.Cast(beast, 21197, 3, 0);
        f.Cast(other, 21198, 3, 0, center + new WDir(10, 0));
        f.World.Execute(new ActorState.OpCombat(f.Boss.InstanceID, false));
        f.Step(0.1f);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor.OID == 0x2FAC && f.Areas().Length == 2
            && f.Hints().ForbiddenZones.Count == 2, "Dyunbu departure removed beast casts");
        f.Stop(beast);
        f.Stop(other);
        f.Empty();
        f.World.Execute(new ActorState.OpDead(beast.InstanceID, true));
        f.Step(0.1f);
        Check(f.ActiveCount == 1 && f.Module.GetDefaultTarget(0) == other, "Dead representative masked the live beast");
        f.Cast(other, 21198, 3, 0, center + new WDir(-5, 0));
        Check(f.Areas().Length == 1 && f.Hints().ForbiddenZones.Count == 1, "Missing Fire II before corpse disappears");
        f.Stop(other);
        f.Step(25);
        f.Cast(other, 21197, 3, 90);
        Check(f.Areas().Single().Check(center + new WDir(7, 0)), "Tail cast missing");
        f.World.Execute(new ClientState.OpActiveFateChange(new(1626, center.ToVec3(), 50, 0, 0, 0)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "1625 kept control during the next skirmish");
    }

    public static void RedChocoboAlert()
    {
        WPos center = new(399.4f, 274.4f);
        using var f = new Fight(0x2F97, 1608, 1608, center);
        f.Cast(f.Boss, 21389, 3, 0, center + new WDir(12, 0));
        var daguza = f.Spawn(0x2F55, 1608);
        f.Engage(daguza);
        f.Cast(daguza, 21478, 3, 90);
        Check(f.ActiveCount == 1 && f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2, "Missing overlapping Choco Comet and Lunge");
        f.Stop(daguza);
        f.Stop(f.Boss);
        f.World.Execute(new ActorState.OpCombat(f.Boss.InstanceID, false));
        f.World.Execute(new ActorState.OpCombat(daguza.InstanceID, false));
        f.World.Execute(new ClientState.OpActiveFateChange(default));
        var comet = f.Spawn(0x2F98, 1608);
        f.World.Execute(new ActorState.OpTargetable(comet.InstanceID, false));
        f.Step(8);
        Check(f.ActiveCount == 0, "Inactive Red Comet took control before cast");
        f.Move(f.Player, center + new WDir(-18.8f, -3));
        f.Cast(comet, 21390, 13, 0, center);
        var hints = f.Hints();
        var hazard = f.Areas().Single();
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == comet && hazard.Shape is AOEShapeCircle { Radius: 60 } &&
            hints.ForbiddenZones.Count == 1 && hints.PredictedDamage.Any(d => d.Players[0]), "After-FATE meteor not active");
        Check(hazard.Check(center + new WDir(55, 0)) && !hazard.Check(center + new WDir(61, 0)), "Meteor clipped to old arena");
        hints.Normalize();
        var nav = NavigationDecision.Build(new(), f.World.CurrentTime, hints, f.Player);
        Check(nav.Destination != null && nav.TimeToGoal < 12, "Cannot leave the meteor in time");
        var patrol = f.Spawn(0x2E3F, 0);
        f.Cast(patrol, 21246, 3, 0, f.Player.Position);
        Check(f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2, "Lost Napalm after the FATE ended");
        f.Stop(patrol);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 60 }, "Interrupted the meteor instead of Napalm");
        f.Move(f.Player, center + new WDir(-61, 0));
        f.Step(9);
        Check(f.ActiveCount == 1 && !f.Areas().Single().Check(f.Player.Position), "Lost meteor outside the old boundary");
        f.Stop(comet);
        Check(f.ActiveCount == 0, "Red Comet kept the player after interruption");
        f.Move(f.Player, center);
        f.Cast(comet, 21390, 13, 0);
        f.World.Execute(new ActorState.OpCastEvent(comet.InstanceID, new(new(ActionType.Spell, 21390), 0, 0, 1, center.ToVec3(), 0, 0, default)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0 || f.Areas().Length == 0 && f.Hints().ForbiddenZones.Count == 0, "Stale meteor after impact");
    }

    public static void YamatsumiReturns()
    {
        WPos center = new(199.6f, -357.9f);
        using var f = new Fight(0x3300, 1736, 1736, center, 975, 778);
        var koja = f.Spawn(0x3301, 1736);
        f.Engage(koja);
        f.Cast(f.Boss, 24678, 3, 0);
        f.Cast(koja, 24681, 3, 90);
        foreach (var (offset, hit) in new (WDir, bool)[] { (29.Degrees().ToDirection() * 39, true), (31.Degrees().ToDirection() * 39, false),
            (new(0, 41), false), (new(7, 1), true), (new(7, 2), false), (new(9, 0), false) })
        {
            var point = center + offset;
            Check(f.Areas().Any(a => a.Check(point)) == hit && f.Hints().ForbiddenZones.Any(z => z.Item1.Contains(point)) == hit, "Shikigami or Koja geometry");
        }
        var onmyoji = f.Spawn(0x32FF, 1736);
        f.Engage(onmyoji);
        f.Cast(onmyoji, 24679, 4, 0, center + new WDir(-12, 0));
        Check(f.ActiveCount == 1 && f.Areas().Length == 3 && f.Hints().ForbiddenZones.Count == 3, "Lost a cast at handoff");
        f.Stop(f.Boss);
        f.Stop(koja);
        Check(f.Areas().Single().Check(center + new WDir(-17, 0)) && !f.Areas().Single().Check(center), "Gravity did not keep its ground target");
        f.Stop(onmyoji);
        f.Cast(f.Boss, 24677, 4, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 12 }, "Wheel radius");
        f.Stop(f.Boss);
        f.Cast(koja, 24682, 3, 0);
        Check(f.Areas().Single().Check(center + 59.Degrees().ToDirection() * 4) && !f.Areas().Single().Check(center + new WDir(0, 6)), "Ear Drop");
        f.Stop(koja);
        var roamer = f.Spawn(0x329E, 0);
        f.Cast(roamer, 24436, 4, 0);
        f.Cast(f.Spawn(0x329E, 1735), 24436, 4, 0);
        f.Cast(f.Spawn(0x329C, 0), 24436, 4, 0);
        f.Cast(f.Spawn(0x329E, 0), 24436, 4, 0, center + new WDir(61, 0));
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 8 } && f.Hints().ForbiddenZones.Count == 1, "Local patrol filtering");
        f.Cast(onmyoji, 24679, 4, 0, center + new WDir(19, 0));
        Check(f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2, "Roaming needles suppressed Gravity");
        f.Stop(roamer);
        f.Stop(onmyoji);
        f.Empty();
        f.Cast(f.Spawn(0x335E, 1736), 24680, 3, 0);
        f.Empty();
        f.World.Execute(new ClientState.OpActiveFateChange(new(1733, center.ToVec3(), 50, 0, 0, 0)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Overlapping Pagaga skirmish");
    }

    public static void MageCorpsCounterattack()
    {
        WPos center = new(-56.2f, -245.4f);
        using var f = new Fight(0x3334, 1738, 1738, center, 975, 778);
        int Warnings()
        {
            BossComponent.TextHints hints = [];
            foreach (var component in f.Module.Components)
                component.AddHints(0, f.Player, hints);
            return hints.Count;
        }

        f.World.Execute(new ActorState.OpCastInfo(f.Boss.InstanceID, new()
        {
            Action = new(ActionType.Spell, 21173),
            TargetID = f.Player.InstanceID,
            Location = center.ToVec3(),
            TotalTime = 5 - ActorCastInfo.NPCFinishDelay
        }));
        f.Step(0.1f);
        Check(Warnings() == 1, "Mark target not warned");
        f.Empty();
        f.Stop(f.Boss);
        f.World.Execute(new ActorState.OpStatus(f.Player.InstanceID, 0, new(2645, 0, f.World.FutureTime(11), f.Boss.InstanceID)));
        Check(Warnings() == 1, "Lost warning after the mark");
        foreach (var id in new uint[] { 21171, 21171, 21171, 21169 })
        {
            var locked = f.Player.Position;
            f.Cast(f.Boss, id, id == 21171 ? 2 : 4, 0, locked);
            f.Move(f.Player, locked + new WDir(11, 0));
            var area = f.Areas().Single();
            Check(area.Check(locked) && !area.Check(f.Player.Position) && area.Check(locked + new WDir(8, 0)) == (id == 21169)
                && f.Hints().ForbiddenZones.Count == 1, "Ground cast followed the player or lost the final larger circle");
            f.Stop(f.Boss);
            f.Empty();
        }
        f.World.Execute(new ActorState.OpStatus(f.Player.InstanceID, 0, default));
        Check(Warnings() == 0, "Stale mark");
        f.Cast(f.Boss, 24764, 3, 90);
        Check(f.Areas().Single().Check(center + new WDir(6, 0)) && !f.Areas().Single().Check(center + new WDir(-6, 0)), "Double Smash");
        f.Stop(f.Boss);
        f.Empty();
    }

    public static void MagitekReconnaissance()
    {
        WPos center = new(396.6f, 698.5f);
        using var f = new Fight(0x33C4, 1721, 1721, center, 975, 778);
        var helpers = new[] { f.Spawn(0x33C6, 1721), f.Spawn(0x33C6, 1721), f.Spawn(0x33C6, 1721) };
        f.Move(f.Player, center + new WDir(-65, 0));
        f.Step(0.1f);
        for (var i = 0; i < helpers.Length; ++i)
        {
            f.World.Execute(new ActorState.OpTargetable(helpers[i].InstanceID, false));
            f.Cast(helpers[i], 24990, 4, 0, center + new WDir((i - 1) * 15, 0));
        }
        Check(f.ActiveCount == 0, "Air support pulled the module from outside");
        f.Move(f.Player, center);
        f.Step(2.8f);
        Check(f.ActiveCount == 1 && f.Areas().Length == 3 && f.Areas().All(a => a.Shape is AOEShapeCircle { Radius: 6 }),
            "Late arrival missed simultaneous bombs");
        var ally = f.Spawn(0x33C5, 1721);
        f.World.Execute(new ActorState.OpRename(ally.InstanceID, "", 9380));
        f.World.Execute(new ActorState.OpAlly(ally.InstanceID, true));
        f.Engage(ally);
        var scout = f.Spawn(0x33C5, 1721);
        f.World.Execute(new ActorState.OpRename(scout.InstanceID, "", 9595));
        f.Engage(scout);
        f.Cast(scout, 24993, 4, 0);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == scout && f.Areas().Length == 4 && f.Hints().ForbiddenZones.Count == 4, "Slasher takeover lost air support");
        foreach (var helper in helpers)
            f.Stop(helper);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 4 }, "Incorrect Alarm radius");
        f.Stop(scout);
        var roaming = f.Spawn(0x327A, 0);
        var second = f.Spawn(0x3273, 0);
        var wrong = f.Spawn(0x327A, 1722);
        f.Cast(roaming, 24413, 4, 0);
        f.Cast(second, 24407, 4, 0);
        f.Cast(wrong, 24413, 4, 0);
        Check(f.Areas().Length == 2 && f.Hints().ForbiddenZones.Count == 2
            && f.Areas().Single(a => a.ActorID == roaming.InstanceID).Shape is AOEShapeCircle { Radius: 8 }
            && f.Areas().Single(a => a.ActorID == second.InstanceID).Shape is AOEShapeCircle { Radius: 7 }, "Patrol filtering");
        f.Stop(wrong);
        f.Stop(roaming);
        f.Stop(second);
        f.Empty();
    }

    public static void MagitekSatelliteLasers()
    {
        WPos center = new(-310, -422);
        using var f = new Fight(0x1EB178, 0, 0, center, 975, 778);
        var sat = f.Spawn(0x31BD, 0);
        f.Engage(sat);
        f.Move(f.Player, center + new WDir(7.863f, -0.662f));
        var sources = new[] { sat, f.Spawn(0x31BD, 0), f.Spawn(0x31BD, 0) };
        WDir[] offsets = [new(10, -20), new(-10, 0), new(0, -10)];
        for (var i = 0; i < 3; ++i)
        {
            f.World.Execute(new ActorState.OpTargetable(sources[i].InstanceID, false));
            f.Cast(sources[i], 23799, 6, 0, center + offsets[i]);
        }
        var hints = f.Hints();
        hints.Normalize();
        var nav = NavigationDecision.Build(new(), f.World.CurrentTime, hints, f.Player);
        Check(f.Player.TargetID == 0 && hints.ForbiddenZones.Count == 3 && nav.Destination is WPos safe
            && nav.TimeToGoal < 6 && f.Areas().All(a => !a.Check(safe)), "No targetless route out of the first satellite wave");
        foreach (var source in sources)
            f.Stop(source);
        f.Empty();
        var boss = f.Spawn(0x31BF, 0);
        f.Engage(boss);
        f.Cast(boss, 23812, 4, 0);
        f.Empty();
        WDir[] edges = [new(20.03f, 8), new(-20, 16), new(-20, -16), new(20, -8), new(-20, 0)];
        var helpers = edges.Select(_ => f.Spawn(0x233C, 0)).ToArray();
        for (var i = 0; i < helpers.Length; ++i)
            f.Cast(helpers[i], 23813, 6, 0, center + edges[i]);
        f.Cast(f.Spawn(0x233C, 0), 23813, 6, 0, center + new WDir(39, 0));
        Check(f.Areas().Length == 5 && f.Hints().ForbiddenZones.Count == 5 && f.Areas().All(a => a.Shape is AOEShapeCircle { Radius: 6 })
            && f.Areas().All(a => !a.Check(center)), "Incorrect satellite laser footprint");
        f.Stop(boss);
        f.Stop(helpers[2]);
        Check(f.Areas().Length == 4, "Aborting a single laser cleared the other edges");
        f.World.Execute(new ActorState.OpDead(boss.InstanceID, true));
        foreach (var helper in helpers)
            if (helper.CastInfo != null)
                f.Stop(helper);
        f.Empty();
    }

    public static void FeelingTheBurn()
    {
        WPos center = new(-240, -230);
        using var f = new Fight(0x31A0, 0, 0, center, 975, 778);
        var a = f.Spawn(0x233C, 0);
        var b = f.Spawn(0x233C, 0);
        WPos left = center + new WDir(-12, 12), right = center + new WDir(12, 12);
        WPos lowerLeft = center + new WDir(-12, -12), lowerRight = center + new WDir(12, -12);
        void Mark(Actor helper, WPos position)
        {
            f.Move(helper, position);
            f.World.Execute(new ActorState.OpIcon(helper.InstanceID, 261, 0));
        }
        void Pulse(Actor helper, uint aid, WPos position)
        {
            f.Move(helper, position);
            f.World.Execute(new ActorState.OpCastEvent(helper.InstanceID, new(new(ActionType.Spell, aid), helper.InstanceID, 0, 1, position.ToVec3(), 0, 0, default)));
            f.Step(0.001f);
        }
        void CheckPair(WPos one, WPos two, double seconds)
        {
            var pair = f.Areas();
            Check(pair.Length == 2 && pair.Any(p => p.Origin == one) && pair.Any(p => p.Origin == two)
                && pair.All(p => Math.Abs((p.Activation - f.World.CurrentTime).TotalSeconds - seconds) < 0.08)
                && f.Hints().ForbiddenZones.Count == 2, "Incorrect missile pair or explosion time");
        }

        Mark(a, left);
        Mark(b, right);
        f.Step(0.13f);
        f.Cast(f.Boss, 23609, 10, 0);
        CheckPair(left, right, 12.1);
        f.Step(3);
        Mark(a, lowerLeft);
        Mark(b, lowerRight);
        f.Step(3);
        Mark(a, lowerLeft);
        Mark(b, right);
        CheckPair(left, right, 6.1);
        f.Step(4);
        f.Strike(23609, 0);
        f.Stop(f.Boss);
        f.Step(2.1f);
        Pulse(a, 23610, right);
        Check(f.Areas().Single().Origin == left, "Out-of-order hit advanced both missiles");
        Pulse(b, 23610, left);
        CheckPair(lowerLeft, lowerRight, 2.6);
        f.Step(2.6f);
        Pulse(a, 23610, lowerLeft);
        Pulse(b, 23610, lowerRight);
        Pulse(a, 23610, lowerLeft);
        CheckPair(lowerLeft, right, 2.6);
        f.Step(3.3f);
        f.Empty();
        Mark(a, left);
        Mark(b, right);
        f.Cast(f.Boss, 23618, 12, 0);
        CheckPair(left, right, 14.1);
        f.Stop(f.Boss);
        f.Empty();

        var escort = f.Spawn(0x32FD, 0);
        var other = f.Spawn(0x32FD, 0);
        f.Move(escort, center + new WDir(-20, 0));
        f.Move(other, center + new WDir(20, 0));
        f.World.Execute(new ActorState.OpTarget(escort.InstanceID, f.Player.InstanceID));
        var close = f.Spawn(0, 0);
        var ally = f.Spawn(0, 0);
        f.Move(close, escort.Position);
        f.Move(ally, center + new WDir(0, 10));
        f.World.Execute(new ActorState.OpStatus(escort.InstanceID, 0, new(2056, 135, f.World.CurrentTime, 0)));
        var bait = f.Hints().ForbiddenZones;
        Check(bait.Count == 1 && float.IsFinite(bait[0].Item1.Distance(center)) && bait[0].Item1.Contains(ally.Position), "Missing or non-finite tracking hint");
        f.World.Execute(new ActorState.OpDead(ally.InstanceID, true));
        f.Empty();
        f.Step(6.1f);
        f.Cast(f.Boss, 23614, 3, 0);
        Check(f.Hints().ForbiddenZones.Count == 1, "Tracking did not lock at Surface Missile");
        f.Stop(f.Boss);
        f.Cast(escort, 23612, 1, 90);
        f.Cast(other, 23612, 1, -90);
        Check(f.Areas().Length == 2 && f.Areas().All(q => q.Shape is AOEShapeRect { HalfWidth: 2.5f }
            && Math.Abs((q.Activation - f.World.CurrentTime).TotalSeconds - 1.95) < 0.08), "Escort firing time");
        f.Stop(other);
        f.Step(1);
        Pulse(escort, 23612, escort.Position);
        f.Stop(escort);
        f.Step(0.95f);
        for (var i = 0; i < 6; ++i)
        {
            Check(f.Areas().Single().ActorID == escort.InstanceID && f.Hints().ForbiddenZones.Count == 1, "Cannon expired early");
            Pulse(a, 23613, escort.Position);
            f.Step(1.06f);
        }
        f.Empty();
        f.Cast(other, 23612, 1, 0);
        f.Step(8.1f);
        f.Empty();
        f.Stop(other);
        f.Cast(f.Boss, 24658, 3, 0);
        Check(f.Areas().Single().Shape is AOEShapeRect { HalfWidth: 3 }, "Boss cannon used the escort width");
        f.Stop(f.Boss);
        f.Empty();
    }

    public static void MageCorpsAmbush()
    {
        WPos center = new(273.6f, 729.9f);
        using var f = new Fight(0x2E9D, 1600, 1600, center);
        var caster = f.Spawn(0x2EA0, 1600);
        f.World.Execute(new ActorState.OpTargetable(caster.InstanceID, false));
        f.Engage(caster);
        var flames = new[] { f.Spawn(0x2EA1, 1600), f.Spawn(0x2EA1, 1600), f.Spawn(0x2EA1, 1600) };
        for (var i = 0; i < flames.Length; ++i)
        {
            f.World.Execute(new ActorState.OpTargetable(flames[i].InstanceID, false));
            f.Cast(flames[i], 20927, 3, 60 * (i - 1));
        }
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == f.Boss && f.Hints().ForbiddenZones.Count == 3, "Missing flame lanes");
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(1.2f);
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == caster && f.Module.GetDefaultTarget(0) == null
            && f.Areas().Length == 3 && f.Areas().Count(a => a.Check(center + new WDir(3.9f, 43))) == 1
            && !f.Areas().Any(a => a.Check(center + new WDir(4.1f, 43))), "Lost the last volley or selected an untargetable caster");
        foreach (var helper in flames)
            f.Stop(helper);
        f.Empty();
        var familiar = f.Spawn(0x2F70, 1600);
        f.Engage(familiar);
        f.Cast(familiar, 21328, 3, 0);
        f.Cast(flames[0], 20930, 3, 0, center + new WDir(16, 0));
        f.Cast(flames[1], 20931, 4, 0);
        f.Cast(f.Spawn(0x2EA1, 1605), 20931, 4, 0);
        Check(f.Areas().Select(a => ((AOEShapeCircle)a.Shape).Radius).Order().SequenceEqual(new float[] { 5, 8, 10 })
            && f.Areas().Single(a => a.ActorID == flames[0].InstanceID).Check(center + new WDir(22, 0)), "Wrong flame helpers");
        f.Stop(familiar);
        f.Stop(flames[0]);
        f.Stop(flames[1]);
        f.Empty();
        var patrol = f.Spawn(0x2E19, 0);
        f.Cast(patrol, 21243, 3, 0, center + new WDir(65, 0));
        f.Empty();
        f.Stop(patrol);
        f.Cast(patrol, 21243, 3, 0, center + new WDir(56, 0));
        f.Cast(f.Spawn(0x2E1C, 0), 21241, 3, 90);
        f.Cast(f.Spawn(0x2E3F, 0), 21246, 3, 0, center);
        f.Cast(f.Spawn(0x2E4E, 0), 21247, 3, 0);
        f.Cast(f.Spawn(0x2E28, 0), 21167, 3, 0, center);
        f.Cast(f.Spawn(0x2E19, 1606), 21243, 3, 0, center);
        Check(f.Areas().Length == 5 && f.Hints().ForbiddenZones.Count == 5, "Incorrect Southern Front patrol filtering");
        f.World.Execute(new ClientState.OpActiveFateChange(new(1598, center.ToVec3(), 50, 0, 0, 0)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Same location but different skirmish");
    }

    public static void SiciniusExperiment()
    {
        WPos center = new(-384, 369.6f);
        using var f = new Fight(0x2F9D, 1628, 1628, center);
        var second = f.Spawn(0x2F9D, 1628);
        var ally = f.Spawn(0x2EC9, 1628);
        f.World.Execute(new ActorState.OpAlly(ally.InstanceID, true));
        f.Engage(second);
        f.Cast(f.Boss, 21565, 3, 0);
        f.Cast(second, 21565, 3, 180);
        f.Cast(ally, 21565, 3, 90);
        f.Cast(f.Spawn(0x2F9D, 1625), 21565, 3, 90);
        var danger = f.Areas();
        Check(danger.Length == 2 && f.Hints().ForbiddenZones.Count == 2
            && danger.Any(a => a.Check(center + 59.Degrees().ToDirection() * 5.9f))
            && !danger.Any(a => a.Check(center + 61.Degrees().ToDirection() * 5.9f))
            && !danger.Any(a => a.Check(center + new WDir(0, 6.1f))), "Sword cone boundaries or ally filter");
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(0.1f);
        Check(f.Module.GetDefaultTarget(0) == second && f.Areas().Single().ActorID == second.InstanceID, "Lost surviving colossus");
        f.Stop(second);
        f.Empty();
        f.World.Execute(new ActorState.OpCombat(second.InstanceID, false));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Last colossus left combat");
    }

    public static void UnmannedMagitek()
    {
        WPos center = new(273.6f, 729.9f);
        using var f = new Fight(0x2F0C, 1598, 1598, center);
        var next = f.Spawn(0x2F0C, 1598);
        var idle = f.Spawn(0x2F0C, 1598);
        var nearby = f.Spawn(0x2E1C, 0);
        var other = f.Spawn(0x2F0C, 1600);
        var protectedUnit = f.Spawn(0x2F0C, 1598);
        f.Engage(next);
        f.Engage(other);
        f.Engage(nearby);
        f.Engage(protectedUnit);
        AIHints Targets()
        {
            var hints = new AIHints();
            foreach (var actor in new[] { f.Boss, next, idle, nearby, other, protectedUnit })
                hints.PotentialTargets.Add(new(actor, actor == protectedUnit ? AIHints.Enemy.PriorityInvincible : 0, false));
            f.Module.CalculateAIHints(0, f.Player, default, hints);
            return hints;
        }
        var list = Targets().PotentialTargets;
        Check(f.ActiveCount == 1 && list[0].Priority == 1 && list[1].Priority == 1 && list[2].Priority == 0 && list[3].Priority == 0
            && list[4].Priority == 0 && list[5].Priority == AIHints.Enemy.PriorityInvincible, "Incorrect pack targets");
        f.Strike(21240, 90);
        f.Empty();
        f.Cast(nearby, 21241, 3, 0);
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(0.1f);
        Check(f.Module.GetDefaultTarget(0) == next && f.Areas().Single().ActorID == nearby.InstanceID
            && Targets().ForbiddenZones.Count == 1, "Missing patrol or surviving Slasher");
        f.Stop(nearby);
        f.Empty();
        f.World.Execute(new ClientState.OpActiveFateChange(default));
        f.Step(0.1f);
        Check(Targets().PotentialTargets.All(e => e.Priority <= 0), "Promoted a target after losing sync");
        f.World.Execute(new ClientState.OpActiveFateChange(new(1600, center.ToVec3(), 50, 0, 0, 0)));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Wrong FATE at the same location");
    }

    public static void ARelicUnleashed()
    {
        WPos center = new(199.6f, -357.9f);
        using var f = new Fight(0x334A, 1737, 1737, center, 975, 778);
        var helper = f.Spawn(0x335B, 1737);
        f.Move(f.Player, center + new WDir(58, 0));
        f.Step(0.1f);
        f.Move(f.Player, center + new WDir(61, 0));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Failed to disengage");
        f.Move(f.Player, center + new WDir(36, 0));
        f.Step(0.1f);
        f.Cast(helper, 24830, 4, 0, f.Player.Position);
        Check(f.Areas().Single().Check(f.Player.Position) && f.Hints().ForbiddenZones.Count == 1, "Missed rain outside 30y");
        f.Stop(helper);
        var demon = f.Spawn(0x33AE, 1737);
        f.Engage(demon);
        f.Cast(demon, 24937, 4, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 8 }, "No Dark Holy");
        f.Stop(demon);
        f.Empty();
        f.Move(f.Player, center + new WDir(0, 5));
        var lockPoint = center + new WDir(0, 4);
        f.Cast(f.Boss, 24778, 3.5f, 0, lockPoint);
        f.Stop(f.Boss);
        f.Empty();
        foreach (var (visual, direction) in new[] { (24777u, 0), (24778u, 180) })
        {
            f.Cast(f.Boss, visual, 3.5f, 0, lockPoint);
            var danger = center + direction.Degrees().ToDirection() * 32;
            var opposite = center - direction.Degrees().ToDirection() * 32;
            var kb = f.Module.Components.OfType<BossMod.Components.GenericKnockback>().Single().ActiveKnockbacks(0, f.Player)[0];
            Check(kb.Shape is AOEShapeCircle { Radius: 30 } && f.Areas().Single().Check(danger) && !f.Areas().Single().Check(opposite),
                "Tsunami inferred direction from the shared ground target");
            f.Step(3.5f);
            f.Stop(f.Boss);
            f.Step(0.075f);
            f.Strike(visual, 0);
            f.Step(2.25f);
            f.Strike(24888, 0);
            f.Step(6.05f);
            for (var i = 0; i < 3; ++i)
            {
                Check(f.Areas().Single().Check(danger) && f.Hints().ForbiddenZones.Any(z => z.Item1.Contains(danger))
                    && !f.Hints().ForbiddenZones.Any(z => z.Item1.Contains(opposite)), "Missing or inverted tsunami pulse");
                f.Strike(i == 0 ? 24781u : 24782u, direction);
                f.Step(1.07f);
            }
            f.Empty();
        }
    }

    public static void MoreMachineNowThanMan()
    {
        WPos center = new(443.6f, 814.9f);
        using var f = new Fight(0x2F72, 1601, 1601, center);
        var escort = f.Spawn(0x2F72, 1601);
        f.Engage(escort);
        f.Cast(escort, 21251, 3, 0, center + new WDir(-8, 0));
        var gamma = f.Spawn(0x2F73, 1601);
        f.Engage(gamma);
        f.Cast(gamma, 21336, 2.5f, 0, center + new WDir(8, 0));
        var stray = f.Spawn(0x2E56, 0);
        f.Cast(stray, 21251, 3, 0, center);
        var zones = f.Hints().ForbiddenZones;
        Check(f.ActiveCount == 1 && f.Module.PrimaryActor == gamma && f.Areas().Length == 2 && zones.Count == 2 &&
            zones.All(z => !z.Item1.Contains(center)), "Unrelated laser in the skirmish");
        Check(zones.Any(z => z.Item1.Contains(center + new WDir(12, 0))) && !zones.Any(z => z.Item1.Contains(center + new WDir(14, 0))), "Laser edge");
        f.Stop(gamma);
        f.World.Execute(new ActorState.OpDead(gamma.InstanceID, true));
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(0.1f);
        Check(f.ActiveCount == 1 && f.Module.GetDefaultTarget(0) == escort && f.Areas().Single().Check(center + new WDir(-9, 0)), "No surviving escort");
        f.Stop(escort);
        f.Empty();
        f.World.Execute(new ActorState.OpCombat(escort.InstanceID, false));
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Stale escort");
    }

    public static void LooksToDieFor()
    {
        WPos center = new(-200, -580);
        using var f = new Fight(0x31C9, 0, 0, center, 975, 778);
        var a = f.Spawn(0x31CB, 0);
        var b = f.Spawn(0x31CB, 0);
        var c = f.Spawn(0x31CB, 0);
        f.Move(a, center + new WDir(-11, 0));
        f.Move(b, center + new WDir(11, 0));
        f.Move(c, center + new WDir(0, 11));
        void Mark(Actor ball, byte state = 0)
            => f.World.Execute(new ActorState.OpModelState(ball.InstanceID, new(state, 1, 0)));
        void Resolve(Actor ball)
        {
            f.World.Execute(new ActorState.OpCastEvent(ball.InstanceID, new(new(ActionType.Spell, 23976), ball.InstanceID, 0, 1, default, 0, 0, default)));
            f.Step(0.001f);
        }

        Mark(a);
        Mark(b);
        Mark(b, 1);
        Check(f.Areas().Length == 2, "Missing or duplicated model-state prediction");
        f.Step(2);
        Mark(c);
        Check(f.Areas().Length == 2, "Later wave obscured the active wave");
        f.Step(2);
        f.Cast(a, 23976, 1, 0);
        f.Cast(b, 23976, 1, 0);
        f.Step(1);
        Resolve(b);
        Check(f.Areas().Single().Check(a.Position) && !f.Areas().Single().Check(b.Position)
            && f.Hints().ForbiddenZones.Single().Item1.Contains(a.Position), "Burn removed the wrong ball");
        Resolve(b);
        Check(f.Areas().Single().Check(a.Position), "Duplicate event consumed another ball");
        f.Step(0.039f);
        Resolve(a);
        Check(f.Areas().Single().Check(c.Position), "Missing second wave");
        f.Stop(a);
        f.Stop(b);
        Resolve(c);
        f.Empty();
        f.Cast(a, 23976, 1, 0);
        Check(f.Areas().Single().Shape is AOEShapeCircle { Radius: 8 }, "Missed cast on late join");
        f.Stop(a);
        f.Empty();
        Mark(b, 2);
        f.Step(6.1f);
        f.Empty();
    }

    public static void PatrolDuringGrandSword()
    {
        using var f = new Fight();
        var center = f.Boss.Position;
        var patrol = f.Spawn(0x2E4E, 0);
        f.Move(patrol, center + new WDir(-22, 41));
        f.Cast(f.Boss, 21553, 9, 0);
        f.Step(8.72f);
        f.Cast(patrol, 21247, 4, 0);
        var hints = f.Hints();
        Check(f.Areas().Length == 2 && hints.ForbiddenZones.Count == 2
            && hints.ForbiddenZones.Any(z => z.Item1.Contains(patrol.Position)), "Missing patrol spin during Grand Sword");
        Check(!hints.ForbiddenZones.Any(z => z.Item1.Contains(center + new WDir(6, 0))), "Melee safe corner lost");
        f.Step(0.28f);
        f.Strike(21553, 0);
        f.Stop(f.Boss);
        f.Step(0.85f);
        f.Stop(patrol);
        Check(f.Areas().Single().Check(center + (-120).Degrees().ToDirection() * 6f)
            && f.Hints().ForbiddenZones.Count == 1, "Patrol interruption changed the next slice");
        f.Step(1.91f);
        f.Strike(21555, -120);
        f.Step(2.76f);
        f.Strike(21555, 120);
        f.Empty();
    }

    public static void DaguzaGolemPatrol()
    {
        WPos center = new(-56.2f, -245.4f);
        using var f = new Fight(0x3339, 1735, 1735, center, 975, 778);
        var a = f.Spawn(0x32AA, 0);
        var b = f.Spawn(0x32AA, 0);
        var stray = f.Spawn(0x32AA, 1736);
        f.Move(a, center + new WDir(12, 5));
        f.Move(b, center + new WDir(10, 4));
        f.Cast(a, 24444, 3, 0, center + new WDir(0, 15));
        f.Cast(stray, 24444, 3, 0, center);
        Check(f.Areas().Single().Check(center + new WDir(0, 20.9f)) && !f.Areas().Single().Check(center + new WDir(0, 21.1f)), "Golem ground blast");
        f.Stop(a);
        f.Empty();
        f.Cast(a, 24565, 3, 0);
        f.Step(1.24f);
        f.Cast(b, 24565, 3, 0);
        f.Step(0.98f);
        f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
        f.Step(0.01f);
        Check(f.ActiveCount == 1 && f.Module.GetDefaultTarget(0) == null && f.Areas().Length == 2
            && f.Hints().ForbiddenZones.Count == 2, "Lost golem casts on the last chocobo's death");
        f.Step(0.76f);
        f.Stop(a);
        Check(f.Areas().Single().ActorID == b.InstanceID && f.Areas().Single().Shape is AOEShapeCircle { Radius: 7 },
            "Cleared both slams at the first resolution");
        f.Stop(b);
        f.Step(0.1f);
        Check(f.ActiveCount == 0, "Golem patrol kept the module alive");
    }

    public static void HereComesTheCavalry()
    {
        WPos center = new(-750, 790);
        using var f = new Fight(0x31C7, 0, 0, center, 975, 778);
        f.Move(f.Player, center + new WDir(-15.13f, 0));
        f.World.Execute(new ActorState.OpTether(f.Boss.InstanceID, new(57, f.Player.InstanceID)));
        f.Step(0.085f);
        f.Cast(f.Boss, 23943, 5, 0);
        var hints = f.Hints();
        Check(hints.ForbiddenZones.Any(z => z.Item1.Contains(f.Player.Position)), "Raw Steel stopped pulling at 15y");
        Check(hints.ForbiddenZones.Any(z => z.Item1.Contains(center + new WDir(-19.9f, 0)))
            && !hints.ForbiddenZones.Any(z => z.Item1.Contains(center + new WDir(-20.1f, 0))), "Raw Steel stretch boundary");
        f.Move(f.Player, center + new WDir(-20.2f, 0));
        f.Step(1);
        var charge = f.Module.Components.OfType<BossMod.Components.BaitAwayChargeTether>().Single();
        Check(charge.ActiveBaits.Single().Shape is AOEShapeRect { HalfWidth: 2, LengthFront: > 20f }, "Charge not following bait target");
        f.Step(4);
        f.World.Execute(new ActorState.OpTether(f.Boss.InstanceID, default));
        f.Strike(23943, 0);
        f.Stop(f.Boss);
        Check(charge.ActiveBaits.Count == 0, "Stale Raw Steel tether");
        f.Empty();
    }

    public static void MagitekBarrageAndSweep()
    {
        WPos center = new(-310, -422);
        using var f = new Fight(0x1EB178, 0, 0, center, 975, 778);
        void Hit(Actor source, uint aid, WPos target)
        {
            f.World.Execute(new ActorState.OpCastEvent(source.InstanceID, new(new(ActionType.Spell, aid), source.InstanceID, 0, 1, target.ToVec3(), 0, 0, default)));
            f.Step(0.001f);
        }
        var south = f.Spawn(0x31BE, 0);
        var east = f.Spawn(0x31BE, 0);
        f.Engage(south);
        f.World.Execute(new ActorState.OpIcon(south.InstanceID, 157, south.InstanceID));
        f.World.Execute(new ActorState.OpIcon(east.InstanceID, 156, east.InstanceID));
        f.Cast(south, 22828, 8, 180, center + new WDir(0, 23));
        f.Cast(east, 23802, 8, -90, center + new WDir(23, 0));
        var position = center + new WDir(-6.35f, 0.43f);
        var risky = f.Areas().Where(a => a.Risky).ToArray();
        Check(risky.Length == 2 && f.Hints().ForbiddenZones.Count == 2
            && risky.Single(a => a.Check(position)).ActorID == east.InstanceID, "Missed alternate opener hitting the west side");
        f.Move(f.Player, position);
        var hints = f.Hints();
        hints.Normalize();
        var nav = NavigationDecision.Build(new(), f.World.CurrentTime, hints, f.Player);
        Check(hints.GoalZones.Count == 2 && nav.Destination is WPos safe && safe.X > center.X + 4 && safe.Z > center.Z + 4
            && safe.InCircle(center, 10), "Chased the rotating intersection towards the wall");
        f.Step(8);
        Hit(east, 23802, default);
        f.Stop(east);
        f.Stop(south);
        Check(f.Areas().Single(a => a.Risky).Rotation.AlmostEqual((-100).Degrees(), 0.002f), "Alternate opener lost its negative rotation");
        Check(f.Hints().GoalZones.Count == 0, "Opener preference survived the first shot");
        f.Step(2);
        f.Empty();
        f.Cast(east, 23802, 8, -90, center + new WDir(23, 0));
        f.Stop(east);
        f.Empty();

        var boss = f.Spawn(0x31BF, 0);
        f.Engage(boss);
        var left = f.Spawn(0x233C, 0);
        var right = f.Spawn(0x233C, 0);
        WPos a = center + new WDir(-20, 0), b = center + new WDir(20, 8);
        f.Cast(left, 23813, 6, 90, a);
        f.Cast(right, 23813, 6, -90, b);
        f.Step(6);
        Hit(left, 23813, default);
        f.Stop(left);
        Hit(right, 23813, default);
        f.Stop(right);
        Hit(left, 23814, b);
        for (var i = 1; i <= 5; ++i)
        {
            var ahead = new WDir(i * 8, 0);
            var zones = f.Areas();
            Check(zones.Count(q => q.ActorID == left.InstanceID && q.Origin.AlmostEqual(a + ahead, 0.05f)) == 1
                && zones.Count(q => q.ActorID == right.InstanceID && q.Origin.AlmostEqual(b - ahead, 0.05f)) == 1
                && zones.All(q => q.Shape is AOEShapeCircle { Radius: 6 }) && f.Hints().ForbiddenZones.Count == zones.Length,
                "The two satellite rows did not advance independently");
            f.Step(1.078f);
            Hit(left, 23814, a + ahead);
            Hit(left, 23814, a + ahead);
            Hit(right, 23814, b - ahead);
        }
        f.Empty();
        f.Cast(left, 23813, 6, 90, a);
        f.Step(6);
        Hit(left, 23813, default);
        f.Stop(left);
        f.Step(1.6f);
        f.Empty();
    }
}
