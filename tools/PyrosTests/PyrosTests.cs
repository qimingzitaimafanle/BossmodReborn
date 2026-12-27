using BossMod;
using BossMod.Components;
using static Encounter;

static partial class PyrosTests
{
    public static void Run()
    {
        Service.Config.Initialize();
        (uint fate, uint oid)[] expected = [
            (1388, 0x2491), (1389, 0x248E), (1390, 0x2489), (1391, 0x2487), (1392, 0x248A), (1393, 0x248B),
            (1394, 0x248F), (1395, 0x2483), (1396, 0x2484), (1397, 0x2492), (1398, 0x248C), (1399, 0x2490),
            (1400, 0x257B), (1400, 0x248D), (1401, 0x2485), (1402, 0x2493), (1403, 0x2488), (1404, 0x2486)
        ];
        var order = 1;
        foreach (var (fate, oid) in expected)
        {
            using var e = new Encounter(oid);
            var info = e.Module.Info!;
            Check(info is { GroupType: BossModuleInfo.GroupType.EurekaNM, GroupID: 598 }
                && info.NameID == fate && info.PrimaryActorOID == oid && info.SortOrder == order, $"Wrong registration for {oid:X}");
            ++order;
            e.AI();
            Console.WriteLine($"{info.NameID} {info.ModuleType.Name} {e.Module.Components.Count} components");
        }
        Leucosia();
        Flauros();
        Sophist();
        Graffiacane();
        Askalaphos();
        GrandDukeBatym();
        Aetolus();
        Lesath();
        Eldthurs();
        Iris();
        LamebrixStrikebocks();
        Dux();
        WeepingWillow();
        Mildew();
        MildewBetweenBosses();
        MildewMissingCastEnd();
        LumberJack();
        Glaukopis();
        GlaukopisNearbyEnemies();
        YingYang();
        YingYangHecteyes();
        Skoll();
        SkollSwipeAndAdds();
        Penthesilea();
        Console.WriteLine("Pyros mechanism checks passed.");
    }

    private static void Dux()
    {
        using var e = new Encounter(0x2490);
        var cloud = e.Spawn(0x256D, pos: new(0, 16));
        e.Cast(13430, 3);
        var unsafeStart = e.AI().ForbiddenZones.Single().shapeDistance;
        Check(unsafeStart.Contains(new(0, 6)) && !unsafeStart.Contains(new(6, 0)), "Howl before clouds start casting");
        e.Cast(13429, 3, cloud);
        var kb = e.Knockback();
        Check(kb is { Distance: 10, Kind: GenericKnockback.Kind.AwayFromOrigin } && kb.Shape!.Check(new(0, 17), default, default)
            && !kb.Shape.Check(new(0, 19), default, default), "Howl range");
        Check(e.Module.FindComponent<GenericKnockback>()!.DestinationUnsafe(0, e.Player, new(0, 16)), "Howl into cloud");
        e.Finish();
        e.Finish(cloud);
        e.Cast(13431, 2.5f);
        var spark = e.AOEs().Single();
        Check(!spark.Check(new(0, 13)) && spark.Check(new(0, 15)) && !spark.Check(new(0, 31)), "Spark donut");
        var matanga = e.Spawn(0x2500, pos: new(7.3f, 0));
        matanga.HitboxRadius = 2.47f;
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ClientState.OpActiveFateChange(new(1399, default, 30, 0, 0, 0)));
        Check(e.AI().GoalZones.Sum(g => g(default)) < 0, "Matanga hitbox overlaps point-blank attacks");
        e.Cast(13983, 3, matanga, origin: new(7, 0));
        Check(e.AI().ForbiddenZones.Count == 2, "Barbarous Scream and Spark coexist");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        var scream = e.AOEs().Single();
        Check(scream.Check(new(0.1f, 0)) && !scream.Check(new(-0.1f, 0)), "Pending Barbarous Scream lasts beyond Dux");
        e.Finish(matanga);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Return to automatic cast detection immediately");
    }

    private static void WeepingWillow()
    {
        using var e = new Encounter(0x257B);
        e.Cast(13530, 3.5f);
        Check(e.AOEs().Single().Check(new(13, 0)) && !e.AOEs().Single().Check(new(0, -10)), "Rise and Fall");
        e.Finish();
        e.Cast(13531, 3.5f);
        Check(e.AOEs().Single().Check(new(11, 0)) && !e.AOEs().Single().Check(new(13, 0)), "Arboreal Storm");
        e.Finish();
        e.Cast(13533, 2.8f, rotation: 180.Degrees());
        Check(e.AOEs().Single().Check(new(0, -17)) && !e.AOEs().Single().Check(new(0, 8)), "Backhand Blow");
        e.Finish();
        e.Cast(13532, 3.5f, origin: new(16, 0));
        Check(e.AOEs().Single().Check(new(11, 0)), "Acorn Bomb");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        Check(e.AOEs().Length == 0 && e.Module.StateMachine.ActiveState == null, "Willow phase ends on death");
        var jack = e.Spawn(0x248D);
        e.World.Execute(new ActorState.OpCombat(jack.InstanceID, true));
        e.Advance(0.1);
        Check(e.Manager.ActiveModule is { StateMachine.ActiveState: not null } next && next.PrimaryActor == jack
            && next.Info!.NameID == e.Module.Info!.NameID, "Manager switches from willow to Jack");
    }

    private static void Mildew()
    {
        using var e = new Encounter(0x257B);
        var first = e.Spawn(0x257C, pos: new(5, -3));
        var second = e.Spawn(0x257C, pos: new(9, 1));
        var third = e.Spawn(0x257C, pos: new(-10, 1));
        e.Cast(13489, 4, e.Boss);
        Check(e.AOEs().Length == 0, "Only saplings cast Mildew");
        e.Finish();
        e.Cast(13489, 4, first, origin: new(5, 0));
        var circle = e.AOEs().Single();
        Check(circle.ActorID == first.InstanceID && circle.Activation == e.World.FutureTime(4)
            && circle.Origin == new WPos(5, 0) && circle.Check(new(5, 5.9f)) && !circle.Check(new(5, -6.1f)), "Mildew uses the cast location and 6y radius");
        var zone = e.AI().ForbiddenZones.Single();
        Check(zone.activation == circle.Activation && zone.shapeDistance.Contains(new(5, 5.9f))
            && !zone.shapeDistance.Contains(new(5, -6.1f)), "Mildew AI agrees with the displayed circle");

        e.Cast(13530, 3.5f);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(e.Boss.InstanceID, false));
        e.Advance(0.5);
        Check(e.AOEs().Single().Activation == circle.Activation, "Only the pending sapling survives willow death");
        e.Cast(13489, 4, second);
        var jack = e.Spawn(0x248D);
        e.World.Execute(new ActorState.OpCombat(jack.InstanceID, true));
        e.Advance(1);
        var next = e.Manager.ActiveModule!;
        Check(next.PrimaryActor == jack && e.Module.StateMachine.ActiveState == null, "Jack takes over pending casts");
        var circles = next.Components.OfType<SimpleAOEs>().Single(c => c.WatchedAction == 13489).Casters;
        Check(circles.Count == 2 && circles.Single(c => c.ActorID == first.InstanceID).Activation == circle.Activation,
            "Handoff neither duplicates nor restarts Mildew");
        e.Cast(13489, 4, third);
        e.Cast(13507, 2.5f, jack);
        var hints = new AIHints();
        next.CalculateAIHints(0, e.Player, default, hints);
        Check(circles.Count == 3 && hints.ForbiddenZones.Count == 4, "Three saplings and Rhino Wrecker");
        e.World.Execute(new ActorState.OpDestroy(second.InstanceID));
        Check(circles.Count == 2 && circles.All(c => c.ActorID != second.InstanceID), "Remove only the despawned sapling");

        e.World.Execute(new ActorState.OpDead(jack.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(jack.InstanceID, false));
        e.Advance(0.5);
        Check(next.Components.Single() is SimpleAOEs { WatchedAction: 13489 } pending && pending.Casters.Count == 2,
            "Mildew can resolve after Jack dies");
        e.Advance(2);
        e.Hit(13489, first);
        e.Finish(first);
        e.Advance(0.1);
        Check(next.StateMachine.ActiveState != null, "A later sapling is still casting");
        e.Finish(third);
        e.Advance(0.1);
        Check(next.StateMachine.ActiveState == null && next.Components.Count == 0, "Last interrupted Mildew ends the encounter");
    }

    private static void MildewBetweenBosses()
    {
        using var e = new Encounter(0x257B);
        var sapling = e.Spawn(0x257C);
        e.World.Execute(new ActorState.OpCombat(sapling.InstanceID, true));
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        e.Advance(1);
        e.Cast(13489, 4, sapling);
        Check(e.AOEs().Length == 1, "First Mildew can start after the willow dies");
        e.Finish(sapling);
        e.Advance(3.1);
        Check(e.Module.StateMachine.ActiveState == null, "No indefinite wait for a missing Jack");
    }

    private static void MildewMissingCastEnd()
    {
        using var e = new Encounter(0x248D);
        var sapling = e.Spawn(0x257C);
        var other = e.Spawn(0x257C);
        e.Cast(13489, 4, sapling);
        e.Cast(13489, 4, other);
        e.World.Execute(new ActorState.OpDead(other.InstanceID, true));
        e.Advance(1);
        Check(e.AOEs().Single().ActorID == sapling.InstanceID, "A dead sapling leaves no circle");
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        Check(e.AOEs().Length == 1, "Keep a pending Mildew when Jack dies");
        e.Advance(4);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "A lost Mildew end event must not keep the module active");
    }

    private static void LumberJack()
    {
        using var e = new Encounter(0x248D);
        var hints = new AIHints();
        var boss = hints.RentEnemy(e.Boss.CharacterSpawnIndex, e.Boss, 0, false);
        e.Status(1706, 50, target: e.Boss);
        e.Module.CalculateAIHints(0, e.Player, default, hints);
        Check(boss.ShouldBeDispelled, "Evasion Up");
        e.Status(0, target: e.Boss);
        boss.ShouldBeDispelled = false;
        e.Module.CalculateAIHints(0, e.Player, default, hints);
        Check(!boss.ShouldBeDispelled, "Evasion Up removed");
        e.Cast(13523, 4);
        Check(e.AOEs().Length == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Bedrock Uplift visual");
        e.Advance(1);
        var rocks = new[] { e.Spawn(0x2585), e.Spawn(0x2585), e.Spawn(0x2585) };
        for (var i = 0; i < rocks.Length; ++i)
            e.Cast(13500, 3, rocks[i], origin: new(20, i * 10));
        var rock = e.AOEs().Single(c => c.ActorID == rocks[0].InstanceID);
        Check(e.AOEs().Length == 3 && rock.Check(new(13, 0)) && !rock.Check(new(11, 0)), "Bedrock Uplift helpers");
        e.Finish();
        foreach (var r in rocks)
            e.Finish(r);
        var helper = e.Spawn(0x2584);
        e.Cast(13524, 4);
        Check(e.AOEs().Single().Activation == e.World.FutureTime(8.1), "Orogeny lead time");
        e.Finish();
        Check(e.AOEs().Length == 0, "Interrupted Orogeny");
        e.Cast(13524, 4);
        e.Advance(4);
        e.Hit(13524);
        e.Finish();
        e.Advance(1.1);
        e.Cast(13503, 3, helper);
        e.Cast(13507, 2.5f, origin: new(2, 0), rotation: 90.Degrees());
        Check(e.AOEs().Length == 2 && e.Knockback() is { Kind: GenericKnockback.Kind.DirForward, Distance: 10 }, "Concurrent Rhino Wrecker");
        e.Finish();
        foreach (var (id, radius) in new[] { (13503u, 5), (13502u, 15), (13501u, 25) })
        {
            var wave = e.AOEs().Single();
            Check(wave.Check(new(radius, 0)) && !wave.Check(new(radius + 6, 0))
                && (radius == 5 ? wave.Check(default) : !wave.Check(new(radius - 6, 0))), $"Orogeny {id}");
            e.Advance(3);
            e.Hit(id, helper);
            e.Finish(helper);
            if (id > 13501)
            {
                Check(e.AOEs().Single().Activation == e.World.FutureTime(4.1), "Next ring timing");
                e.Advance(1.1);
                e.Cast(id - 1, 3, helper);
            }
        }
        Check(e.AOEs().Length == 0, "Orogeny cleanup");
        e.Cast(13504, 4, target: e.Player);
        e.Hit(13504, target: e.Player);
        e.Finish();
        foreach (var delay in new[] { 2.1, 1.2, 1.2 })
        {
            var damage = e.AI().PredictedDamage.Single();
            Check(damage.Players[0] && damage.Activation == e.World.FutureTime(delay), "Rhino Attack follow-up");
            e.Advance(delay);
            e.Hit(13505, target: e.Player);
        }
        Check(e.AI().PredictedDamage.Count == 0, "Rhino Attack cleanup");

        e.Hit(13504, target: e.Player);
        foreach (var delay in new[] { 2.23, 1.22, 1.17 })
        {
            e.Advance(delay);
            var next = e.AI().PredictedDamage.Single();
            Check(next.Players[0] && next.Type == AIHints.PredictedDamageType.Tankbuster && next.Activation >= e.World.CurrentTime,
                "Rhino Attack stays imminent until each repeat resolves");
            e.Hit(13505, target: e.Player);
        }
        Check(e.AI().PredictedDamage.Count == 0, "Delayed fourth hit clears immediately");
        e.Hit(13504, target: e.Player);
        e.Advance(2.5);
        e.Hit(13505, target: e.Player);
        Check(e.AI().PredictedDamage.Count == 0, "A missing repeat expires the sequence and a stray hit cannot restart it");
    }

    private static void Glaukopis()
    {
        using var e = new Encounter(0x2485);
        var daughter = e.Spawn(0x256B);
        e.Cast(13414, 3);
        Check(e.AOEs().Length == 0 && e.Module.CalculateGlobalHints(e.Player).Count != 0, "Edict is an order");
        e.Finish();
        e.Cast(13412, 4);
        e.Cast(13417, 3, daughter, origin: new(10, 0));
        Check(e.AI().ForbiddenZones.Count == 2, "Concurrent Break III");
        e.Finish();
        Check(e.AOEs().Single().Check(new(11, 0)), "Little Break III survives boss cast end");
        e.Finish(daughter);
        e.Cast(13415, 4, origin: new(-10, 0));
        e.Cast(13419, 3, daughter, origin: new(8, 0));
        Check(e.AI().ForbiddenZones.Count == 2, "Little Tornado overlaps the boss's Tornado");
        e.Finish();
        var tornado = e.AOEs().Single();
        Check(tornado.Origin == new WPos(8, 0) && tornado.Check(new(13.9f, 0)) && !tornado.Check(new(14.1f, 0)),
            "Little Tornado uses the daughter's 6y ground target");
        e.Finish(daughter);
        e.World.Execute(new ActorState.OpIcon(daughter.InstanceID, 54, daughter.InstanceID));
        e.Cast(13457, 0.5f, daughter);
        e.Finish(daughter);
        e.Hit(13418, daughter, e.Player);
        Check(e.AI().ForbiddenZones.Count == 0, "The order marker and instant Little Rush create no ground hazard");
    }

    private static void GlaukopisNearbyEnemies()
    {
        using var e = new Encounter(0x2485);
        var singha = e.Spawn(0x2504, pos: new(-10, 0));
        var skatene = e.Spawn(0x2505, pos: new(6.4f, 0));
        skatene.HitboxRadius = 1.6f;
        e.World.Execute(new ClientState.OpActiveFateChange(new(1401, default, 30, 0, 0, 0)));
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(skatene.InstanceID, true));
        e.World.Execute(new ActorState.OpTarget(skatene.InstanceID, 100));
        var ai = e.AI();
        Check(ai.ForbiddenZones.Count == 0 && ai.GoalZones.Sum(g => g(default)) < ai.GoalZones.Sum(g => g(new(-1, 0))),
            "Avoid clipping a nearby skatene fighting someone else without blocking movement");
        e.World.Execute(new ActorState.OpAggroPlayer(skatene.InstanceID, true));
        Check(e.AI().GoalZones.Count == 0, "Stop trying to avoid pulling an engaged skatene");
        e.Cast(13995, 3, singha, origin: new(-1, 0));
        e.Cast(14000, 3.5f, skatene);
        var earth = e.AOEs().Single(a => a.ActorID == singha.InstanceID);
        var sleep = e.AOEs().Single(a => a.ActorID == skatene.InstanceID);
        Check(earth.Origin == new WPos(-1, 0) && earth.Check(new(-1, 5.9f)) && !earth.Check(new(-1, 6.1f)),
            "Broken Earth is centered on its 6y ground target");
        Check(sleep.Check(new(6.4f, 9.5f)) && !sleep.Check(new(6.4f, 9.7f)) && sleep.Activation == e.World.FutureTime(3.5),
            "Chirp includes the skatene's hitbox and uses its own timer");
        Check(e.AI().ForbiddenZones.Count == 2, "Broken Earth and Chirp can overlap");
        e.Finish(skatene);
        e.Cast(13999, 3, skatene, origin: new(0, -8));
        Check(e.AI().ForbiddenZones.Count == 2, "Two independent ground targets");
        e.World.Execute(new ActorState.OpDestroy(singha.InstanceID));
        var remaining = e.AOEs().Single();
        Check(remaining.Origin == new WPos(0, -8) && remaining.Check(new(5.9f, -8)) && !remaining.Check(new(6.1f, -8)),
            "The skatene's Tornado survives an interrupted Broken Earth");
        e.Finish(skatene);
        e.Cast(13995, 3, skatene);
        Check(e.AI().ForbiddenZones.Count == 0, "Different enemy with the same action ID");
        e.Finish(skatene);
        skatene.FateID = 1401;
        e.Cast(14000, 3.5f, skatene);
        Check(e.AI().ForbiddenZones.Count == 0, "Only non-FATE skatenes use the nearby enemy handler");
    }

    private static void YingYang()
    {
        using var e = new Encounter(0x2493);
        e.Status(1682, 60, target: e.Boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Single().Contains("in for"), "Sleeping Dark");
        e.Status(1683, 60, target: e.Boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Single().Contains("out for"), "Sleeping Light");
        e.Status(0, target: e.Boss);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Both heads awake");
        foreach (var (side, id) in new[] { (-1, 13322u), (1, 13323u) })
        {
            e.Cast(id, 4, rotation: (side * 75).Degrees());
            var aoe = e.AOEs().Single();
            Check(aoe.Check(new(side * 10, 0)) && !aoe.Check(new(-side * 10, 0)), $"Sadistic Attack {id}");
            e.Finish();
        }
        e.Cast(13324, 6);
        Check(e.AOEs().Single().Check(new(10, 0)) && !e.AOEs().Single().Check(new(16, 0)), "Ravening Shadow out");
        e.Finish();
        e.Cast(13325, 6);
        var donut = e.AOEs().Single();
        Check(!donut.Check(new(6.9f, 0)) && donut.Check(new(8.1f, 0)) && donut.Check(new(29.9f, 0))
            && !donut.Check(new(30.1f, 0)), "Ravening Shadow in");
    }

    private static void YingYangHecteyes()
    {
        using var e = new Encounter(0x2493);
        var eyes = Enumerable.Range(0, 5).Select(i => e.Spawn(0x2509, pos: new(5, i))).ToArray();
        var unrelated = e.Spawn(0x2508);
        foreach (var eye in eyes)
            eye.HitboxRadius = 1.2f;
        e.World.Execute(new ActorState.OpCombat(e.Player.InstanceID, true));
        e.World.Execute(new ClientState.OpActiveFateChange(new(1402, default, 30, 0, 0, 0)));
        var idle = e.AI();
        Check(idle.ForbiddenZones.Count == 0 && idle.GoalZones.Sum(g => g(default)) < 0, "Avoid pulling idle hecteyes without blocking the arena");

        e.Cast(13325, 6);
        foreach (var eye in eyes)
            e.Cast(14018, 3, eye);
        var zones = e.AI().ForbiddenZones;
        Check(zones.Count == 6 && zones.Any(z => z.shapeDistance.Contains(default))
            && zones.All(z => !z.shapeDistance.Contains(new(-5, 0))), "Five Hex Eyes overlap Ravening Shadow with room to escape");
        var circle = e.AOEs().Single(a => a.ActorID == eyes[0].InstanceID);
        Check(circle.Check(new(11.19f, 0)) && !circle.Check(new(11.21f, 0)), "Hex Eye includes the caster hitbox");
        e.World.Execute(new ActorState.OpDead(eyes[0].InstanceID, true));
        e.Finish(eyes[1]);
        e.World.Execute(new ActorState.OpDestroy(eyes[2].InstanceID));
        Check(e.AI().ForbiddenZones.Count == 3, "Only dead, interrupted and removed Hex Eyes clear");
        e.Hit(14018, eyes[3]);
        e.Finish(eyes[3]);
        e.Finish();
        Check(e.AOEs().Single().ActorID == eyes[4].InstanceID, "Independent Hex Eye lifetimes");
        e.Finish(eyes[4]);

        e.Cast(14018, 3, unrelated);
        eyes[1].FateID = 1402;
        e.Cast(14018, 3, eyes[1]);
        Check(e.AOEs().Length == 0, "Hex Eye is limited to non-FATE Pyros hecteyes");
        e.Cast(14017, 10, eyes[4], e.Player);
        var hints = new BossComponent.TextHints();
        foreach (var component in e.Module.Components)
            component.AddHints(0, e.Player, hints);
        Check(hints.Any(h => h.Item1.Contains("Death Ray")) && e.AI().ForbiddenZones.Count == 0, "Death Ray is a targeted cast");
        e.World.Execute(new ActorState.OpDead(eyes[4].InstanceID, true));
        hints.Clear();
        foreach (var component in e.Module.Components)
            component.AddHints(0, e.Player, hints);
        Check(!hints.Any(h => h.Item1.Contains("Death Ray")), "Death cancels the Death Ray warning");
    }

    private static void Skoll()
    {
        using var e = new Encounter(0x2488);
        e.Cast(14044, 3, origin: new(-15, 0));
        Check(e.AOEs().Single().Check(new(-12, 0)) && !e.AOEs().Single().Check(new(0, 0)), "The Storm Within");
        e.Finish();
        e.Cast(14045, 3, origin: new(-15, 0));
        var donut = e.AOEs().Single();
        Check(!donut.Check(new(-12, 0)) && donut.Check(new(0, 0)), "Storm after jump");
        e.Finish();
        var ice = e.Spawn(0x25A4);
        Check(e.AI().TemporaryObstacles.Count == 1, "Ball of Ice");
        e.World.Execute(new ActorState.OpDead(ice.InstanceID, true));
        Check(e.AI().TemporaryObstacles.Count == 0, "Ice death clears obstacle");
        var helper = e.Spawn(0x25A7);
        e.Hit(14057, helper, e.Player);
        e.World.Execute(new ActorState.OpIcon(e.Player.InstanceID, 62, 0));
        var stack = e.Module.FindComponent<GenericStackSpread>()!.Stacks;
        Check(stack.Single().Target == e.Player && stack[0].Activation == e.World.FutureTime(5), "Mocking Howl icon");
        e.Cast(14056, 2.3f, e.Spawn(0x25A5), origin: new(0, 6));
        Check(e.AOEs().Length == 1 && stack.Count == 1, "Mocking Howl ground and stack");
        e.Hit(14057, helper, e.Player);
        Check(stack.Count == 0, "Mocking Howl resolved");
        e.World.Execute(new ActorState.OpIcon(e.Player.InstanceID, 62, 0));
        e.Advance(7);
        Check(stack.Count == 0, "Missing stack effect");
        e.Cast(14057, 5, helper, e.Player);
        e.World.Execute(new ActorState.OpIcon(e.Player.InstanceID, 62, 0));
        Check(stack.Count == 1, "Cast and icon do not double stack");
        e.Finish(helper);
        Check(stack.Count == 0, "Interrupted stack");
    }

    private static void SkollSwipeAndAdds()
    {
        using var e = new Encounter(0x2488);
        e.Cast(14048, 3, origin: new(-6, 0), rotation: 90f.Degrees());
        var swipe = e.AOEs().Single();
        var kb = e.Knockback();
        var knockbacks = e.Module.FindComponent<GenericKnockback>()!;
        Check(kb is { Distance: 5, Kind: GenericKnockback.Kind.AwayFromOrigin } && kb.Activation == swipe.Activation
            && kb.Shape == swipe.Shape && kb.Origin == swipe.Origin && kb.Direction == swipe.Rotation, "Hoarhound Halo uses the cast cone");
        Check(knockbacks.CalculateMovements(0, e.Player).Single().to.AlmostEqual(new(5, 0), 0.01f), "Hoarhound Halo pushes away from Skoll");
        e.World.Execute(new ActorState.OpMove(e.Player.InstanceID, new(-6, 0, 6, 0)));
        Check(knockbacks.CalculateMovements(0, e.Player).Count == 0, "No push outside the swipe");
        e.Finish();
        Check(knockbacks.ActiveKnockbacks(0, e.Player).IsEmpty && e.AOEs().Length == 0, "Swipe cancellation");

        var helpers = new[] { e.Spawn(0x25A5), e.Spawn(0x25A5), e.Spawn(0x25A5) };
        for (var i = 0; i < helpers.Length; ++i)
            e.Cast(14055, 2.8f, helpers[i], origin: new(i * 10, 0));
        Check(e.AOEs().Length == 3 && e.AOEs().Count(a => a.Check(new(15, 0))) == 2, "Overlapping Ancient Glacier circles");
        foreach (var helper in helpers)
            e.Finish(helper);

        var golem = e.Spawn(0x25A2);
        e.Cast(14040, 4, golem);
        e.Advance(0.66);
        var activation = e.AOEs().Single().Activation;
        e.Cast(14043, 4);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1);
        Check(e.AOEs().Single().Activation == activation && e.AI().ForbiddenZones.Count == 1, "Only the golem cast survives Skoll");
        e.Finish(golem);
        e.Advance(0.1);
        Check(e.Module.StateMachine.ActiveState == null, "Return to automatic detection when Trounce stops");
    }

    private static void Penthesilea()
    {
        using var e = new Encounter(0x2486);
        var ember = e.Spawn(0x2551);
        var other = e.Spawn(0x2551);
        e.Cast(13284, 24, ember);
        e.Cast(13285, 24, other);
        e.Finish(ember);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1, "Mutation remains on second ember");
        e.Finish(other);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0, "Both mutations cancelled");
        e.Cast(13283, 3);
        Check(e.AI().PredictedDamage.Single().Players[0], "Raging Inferno");
        e.Finish();
        var hints = new AIHints();
        var bossTarget = hints.RentEnemy(e.Boss.CharacterSpawnIndex, e.Boss, 0, false);
        var addTarget = hints.RentEnemy(ember.CharacterSpawnIndex, ember, 0, false);
        hints.PotentialTargets.AddRange([bossTarget, addTarget]);
        e.Module.CalculateAIHints(0, e.Player, default, hints);
        Check(bossTarget.Priority == 1 && addTarget.Priority == 2, "Kill embers before boss");
        bossTarget.Priority = AIHints.Enemy.PriorityInvincible;
        addTarget.Priority = AIHints.Enemy.PriorityUndesirable;
        e.Module.CalculateAIHints(0, e.Player, default, hints);
        Check(bossTarget.Priority == AIHints.Enemy.PriorityInvincible && addTarget.Priority == AIHints.Enemy.PriorityUndesirable,
            "Keep existing open world target exclusions");
        e.Cast(13277, 5, target: e.Player);
        var flares = e.Module.FindComponent<GenericStackSpread>()!.Spreads;
        Check(flares.Single().Target == e.Player && flares[0].Radius == 8, "Dramatic Flare target");
        var helpers = new[] { e.Spawn(0x2556), e.Spawn(0x2556), e.Spawn(0x2556) };
        foreach (var h in helpers)
            e.Cast(13279, 4.5f, h, origin: new(h.InstanceID, 0));
        e.Finish();
        Check(flares.Count == 0 && e.AOEs().Length == 3, "Flare resolves before ground circles");
        e.Finish(helpers[1]);
        Check(e.AOEs().All(a => a.ActorID != helpers[1].InstanceID) && e.AOEs().Length == 2, "Independent helper cleanup");
        e.Finish(helpers[0]);
        e.Finish(helpers[2]);
        e.Cast(13278, 3, origin: new(15, 0));
        var ring = e.AOEs().Single();
        Check(!ring.Check(new(15, 0)) && ring.Check(new(0, 0)), "Convection at landing point");
        e.Finish();
        e.Cast(13288, 5, target: e.Player);
        var kiss = e.Module.FindComponent<GenericBaitAway>()!;
        Check(kiss.CurrentBaits.Single().Target == e.Player && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Thrown Kiss target");
        e.Finish();
        var missing = e.Spawn(0, ActorType.Player);
        e.World.Execute(new ActorState.OpDestroy(missing.InstanceID));
        e.Cast(13288, 5, target: missing);
        Check(kiss.CurrentBaits.Count == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Thrown Kiss outside render range");
        e.Finish();
        e.Cast(13277, 5, target: missing);
        Check(flares.Count == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Dramatic Flare outside render range");
    }
}
