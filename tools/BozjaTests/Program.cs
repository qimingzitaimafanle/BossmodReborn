using System.Runtime.Loader;
using BossMod;
using BossMod.Components;
using BossMod.Pathfinding;
using static Fight;

var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME") ??
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};

Run();

static void Run()
{
    Service.Config.Initialize();
    if (Environment.GetEnvironmentVariable("BMR_INCLUDE_WIP") == "1")
        BossModuleManager.Config.MinMaturity = BossModuleInfo.Maturity.WIP;

    (string Name, Action Body)[] tests =
    [
        ("Repeated triples, cast lock and follow-up angles", Triples),
        ("Six hits after animation change, including the next round", Doubles),
        ("Moving opener locks its origin and direction before the actor stops", MovingOpener),
        ("Cancel, duplicate effect, missing effect and replacement", Cancel),
        ("Near-boss navigation for successive rotations", Navigation),
        ("Cross overlap prefers a safe corner for the next swing without adding a forbidden sector", CrossOverlap),
        ("Cacus death during windup, live fire cast and late entry", Handoff),
        ("FATE identity, range, return and reset", Reset),
        ("1735 meteor falloff, overlapping birds, handoff and exit", SkirmishTests.Daguza),
        ("1741 mana lines, ring safe pocket, Puncture and late Cataclysm", SkirmishTests.LovroRematch),
        ("1734 late Lyuba pull, suction cone, stomp and charge distance", SkirmishTests.Lyuba),
        ("CE25 wind landing, surviving pillars, immunity and late arrival", SkirmishTests.LunarCry),
        ("CE27 wave handoff, independent rotating beams, salvo and cleanup", SkirmishTests.MagitekPlatoon),
        ("1733 packs, simultaneous rings, overlapping lines, target eligibility and wipe", SkirmishTests.PagagaReturns),
        ("1742 slasher and vanguard handoff, drill, overload and local air raids", SkirmishTests.SiciniusProduction),
        ("1625 interrupt, late beast handoff and 1626 transition", SkirmishTests.ForAbsentFriends),
        ("1608 pack, untargetable Red Comet after FATE, escape, interrupt and impact", SkirmishTests.RedChocoboAlert),
        ("1736 spirit casts, cone angles, handoff and shared location", SkirmishTests.YamatsumiReturns),
        ("1738 prey, successive ground targets, final radius and cleanup", SkirmishTests.MageCorpsCounterattack),
        ("1721 late arrival, concurrent air support and Slasher handoff", SkirmishTests.MagitekReconnaissance),
        ("CE61 satellite laser at both edges, cancellation, helper cleanup and targetless navigation", SkirmishTests.MagitekSatelliteLasers),
        ("CE64 missile timing and order, changing targets, six pulses, cancellation and cleanup", SkirmishTests.FeelingTheBurn),
        ("1600 helper locations, untargetable caster, simultaneous lanes, pack death and overlapping patrols", SkirmishTests.MageCorpsAmbush),
        ("1628 Grand Sword geometry, pack handoff, ally filtering and early despawn", SkirmishTests.SiciniusExperiment),
        ("1598 swarm priority, protected and idle units, death, patrol cast and FATE switch", SkirmishTests.UnmannedMagitek),
        ("1737 early rain, opposite tsunami casts, three pulses, cancellation and Dark Holy", SkirmishTests.ARelicUnleashed),
        ("1601 escort, ground lasers, dead members and unrelated field enemies", SkirmishTests.MoreMachineNowThanMan),
        ("CE62 staggered Burn waves, out-of-order hits, duplicate events and cleanup", SkirmishTests.LooksToDieFor),
        ("1626 cancel a concurrent patrol spin without altering Grand Sword or its melee corner", SkirmishTests.PatrolDuringGrandSword),
        ("1735 overlapping golem slams after the last chocobo dies, ground casts and cancellation", SkirmishTests.DaguzaGolemPatrol),
        ("CE53 Raw Steel stretch after cavalry charges, line tracking and tether cleanup", SkirmishTests.HereComesTheCavalry),
        ("CE61 alternate opener, opposite satellite rows, duplicate hits, cancellation and timeout", SkirmishTests.MagitekBarrageAndSweep)
    ];
    foreach (var test in tests)
    {
        test.Body();
        Console.WriteLine($"PASS {test.Name}");
    }
}

static void Triples()
{
    using var f = new Fight();
    f.Rotate(-169, 3);
    f.Rotate(-45, 3);
}

static void Doubles()
{
    using var f = new Fight();
    f.Rotate(120, 3);
    f.Model(1);
    f.Rotate(-104, 6);
    f.Model(0);
    f.Rotate(16, 6);
}

static void MovingOpener()
{
    using var f = new Fight();
    f.Move(f.Boss, Center + new WDir(0.38f, 2), 168);
    f.Cast(f.Boss, Sword, 9, -169, Center);
    var locked = f.Areas().Single();
    Check(locked.Origin.AlmostEqual(Center, 0.001f) && locked.Rotation.AlmostEqual((-169).Degrees(), 0.001f), "Used the actor's delayed transform");
    Check(f.Hints().ForbiddenZones.Single().Item1.Contains(Center + (-169).Degrees().ToDirection() * 26.9f), "AI used a different origin");
    f.Step(9);
    f.Strike(Sword, -169);
    f.Stop(f.Boss);
    Check(f.Areas().Single().Origin.AlmostEqual(Center, 0.001f), "Follow-up drifted");
    f.CheckSlice(71);
    f.Step(2.26f);
    f.Cast(f.Boss, Follow, 0.5f, 71, Center);
    f.Step(0.2f);
    f.Stop(f.Boss);
    f.Empty();
}

static void Cancel()
{
    using var f = new Fight();
    f.Cast(f.Boss, Sword, 9, 0);
    f.Step(1);
    f.Stop(f.Boss);
    f.Empty();

    f.Cast(f.Boss, Sword, 9, 0);
    f.Step(9);
    f.Strike(Sword, 0);
    f.Strike(Sword, 0);
    f.Stop(f.Boss);
    f.CheckSlice(-120);
    f.Step(3.6f);
    f.Empty();

    f.Cast(f.Boss, Follow, 0.5f, 120);
    f.CheckSlice(120);
    f.Step(0.5f);
    f.Strike(Follow, 120);
    f.Stop(f.Boss);
    f.Empty();

    f.Cast(f.Boss, Sword, 9, 30);
    f.Step(9);
    f.Strike(Sword, 30);
    f.Stop(f.Boss);
    f.Cast(f.Boss, Sword, 9, -95);
    f.CheckSlice(-95);
    f.Step(10);
    f.Empty();
}

static void Navigation()
{
    using var f = new Fight();
    var ctx = new NavigationDecision.Context();
    f.Model(1);
    f.Cast(f.Boss, Sword, 9, 0);
    for (var i = 0; i < 6; ++i)
    {
        var facing = -120 * i;
        foreach (var distance in new[] { 3f, 6f, 8f })
        {
            f.Move(f.Player, Center + facing.Degrees().ToDirection() * distance);
            var hints = f.Hints();
            hints.GoalZones.Add(AIHints.GoalSingleTarget(Center, 8f));
            hints.Normalize();
            ctx.Invalidate();
            var nav = NavigationDecision.Build(ctx, f.World.CurrentTime, hints, f.Player);
            var dest = nav.NextWaypoint ?? nav.Destination ?? f.Player.Position;
            Check(nav.Destination != null, "No escape computed for a player inside the imminent sector");
            Check(!hints.ForbiddenZones.Any(z => z.Item1.Contains(dest)), "No safe waypoint");
            Check(dest.InCircle(Center, 9), "Forced out of melee");
            Check(nav.TimeToGoal < (i == 0 ? 9 : 2.76f) - NavigationDecision.ActivationTimeCushion, "Late escape");
        }

        if (i > 0)
        {
            f.Step(2.26f);
            f.Cast(f.Boss, Follow, 0.5f, facing);
        }
        f.Step(i == 0 ? 9 : 0.5f);
        f.Strike(i == 0 ? Sword : Follow, facing);
        f.Stop(f.Boss);
    }
    f.Empty();
}

static void CrossOverlap()
{
    using var f = new Fight();
    var boss = Center + new WDir(3.8f, -2.3f);
    var helper = f.Spawn(0x2EA1);
    f.Move(f.Boss, boss);
    f.Move(f.Player, boss + new WDir(3, -0.4f));
    f.Cast(f.Boss, Sword, 9, -74);
    f.Cast(helper, 20928, 4.5f, 0);
    Check(f.Hints().GoalZones.Count == 0, "Cross finishes before the first swing");
    f.Stop(helper);
    f.Step(9);
    f.Strike(Sword, -74);
    f.Stop(f.Boss);
    f.Step(0.42f);
    f.Cast(helper, 20928, 4.5f, 0);
    var hints = f.Hints();
    var safe = Center + new WDir(-10, -10);
    var trapped = Center + new WDir(10, 10);
    Check(hints.ForbiddenZones.Count == 2 && hints.ForbiddenZones.All(z => !z.Item1.Contains(safe) && !z.Item1.Contains(trapped)), "An extra slice was forbidden");
    var score = hints.GoalZones.Single();
    Check(score(safe) > score(trapped) && score(safe) > score(boss + new WDir(-29, 0)), "No preference for the corner safe on both swings");
    f.Move(f.Player, boss + new WDir(-29, 0));
    Check(f.Hints().GoalZones.Count == 0, "Pulled a distant player into the swing");
    f.Move(f.Player, safe);
    f.Stop(helper);
    Check(f.Hints().GoalZones.Count == 0, "Cross preference survived cancellation");
    f.Step(1.84f);
    f.Cast(f.Boss, Follow, 0.5f, 166);
    f.Step(0.5f);
    f.Strike(Follow, 166);
    f.Stop(f.Boss);
    f.Cast(helper, 20928, 4.5f, 0);
    Check(f.Hints().GoalZones.Count == 0 && f.Hints().ForbiddenZones.Count == 2, "Predicted an extra turn after the last swing");
}

static void Handoff()
{
    using var f = new Fight();
    var mage = f.Spawn(0x2FAD);
    f.Engage(mage);
    var helper = f.Spawn(0x2EA1);
    f.Cast(helper, 20927, 3, 30);
    f.Cast(f.Boss, Sword, 9, 0);
    f.Step(1);
    Check(f.ActiveCount == 1 && f.Areas().Length == 2, "Two simultaneous bosses");
    f.World.Execute(new ActorState.OpDead(f.Boss.InstanceID, true));
    f.Step(0.1f);
    Check(f.ActiveCount == 1 && f.Module.PrimaryActor == mage, "No unique handoff");
    Check(f.Areas() is [{ Shape: AOEShapeRect }] && f.Hints().ForbiddenZones.Count == 1, "Sword remained or fire spell vanished");
    f.Stop(helper);
    f.Empty();
    f.World.Execute(new ActorState.OpTargetable(mage.InstanceID, false));
    f.Step(0.1f);
    Check(f.ActiveCount == 0, "Mage left combat");

    using var late = new Fight(0x2FAD);
    late.Cast(late.Spawn(0x2EA1, 1616), 20930, 3, 0);
    late.Empty();
    late.Cast(late.Spawn(0x2EA1), 20930, 3, 0);
    Check(late.Areas() is [{ Shape: AOEShapeCircle }], "Missing late entry");
}

static void Reset()
{
    using var wrong = new Fight(0x2FAE, 1625);
    Check(wrong.ActiveCount == 0, "Wrong event");
    using var f = new Fight();
    f.Cast(f.Boss, Sword, 9, 0);
    f.Move(f.Player, Center + new WDir(62, 0));
    f.Step(0.1f);
    Check(f.ActiveCount == 0, "Module remained outside the battle");
    f.Stop(f.Boss);
    f.Move(f.Player, Center);
    f.Step(0.1f);
    f.Empty();
    f.World.Execute(new ClientState.OpActiveFateChange(new(1625, Center.ToVec3(), 50, 0, 0, 0)));
    f.Step(0.1f);
    Check(f.ActiveCount == 0, "Module leaked into the next battle");
}

sealed class Fight : IDisposable
{
    public static readonly WPos Center = new(-234.1f, 260.1f);
    public const uint Sword = 21553, Follow = 21555;
    public readonly WorldState World = new(TimeSpan.TicksPerSecond, "test");
    public readonly Actor Player, Boss;
    private readonly BossModuleManager _manager;
    private int _index;

    public BossModule Module => _manager.ActiveModule is { StateMachine.ActiveState: not null } m ? m : throw new InvalidOperationException("No active module");
    public int ActiveCount => _manager.LoadedModules.Count(m => m.StateMachine.ActiveState != null);

    private readonly WPos _origin;

    public Fight(uint oid = 0x2FAE, uint fate = 1626, uint active = 1626, WPos? origin = null, ushort zone = 920, ushort cfc = 735)
    {
        World.Frame.Timestamp = DateTime.UnixEpoch;
        _origin = origin ?? Center;
        World.Execute(new WorldState.OpZoneChange(zone, cfc));
        World.Execute(new ClientState.OpActiveFateChange(new(active, _origin.ToVec3(), 50, 0, 0, 0)));
        Player = Spawn(0, 0);
        World.Execute(new PartyState.OpModify(0, new(1, Player.InstanceID, false)));
        _manager = new(World, followConfig: false, quiet: true);
        _manager.ModuleLoaded.Subscribe(m => m.Error.Subscribe((_, _, message) => throw new InvalidOperationException(message)));
        _manager.ModuleCrashed.Subscribe((_, ex) => throw new InvalidOperationException("Module crashed", ex));
        Boss = Spawn(oid, fate);
        Engage(Boss);
    }

    public Actor Spawn(uint oid, uint fate = 1626)
    {
        var id = (ulong)++_index;
        World.Execute(new ActorState.OpCreate(id, oid, _index * 2, 0, "", 0, oid == 0 ? ActorType.Player : ActorType.Enemy, Class.None, 80,
            new(_origin.X, 0, _origin.Z, 0), oid == 0x2FAE ? 5 : 0.5f, new(100, 100, 0, 0, 0), true, oid == 0, 0, fate, 0));
        return World.Actors.Find(id)!;
    }

    public void Engage(Actor actor)
    {
        World.Execute(new ActorState.OpCombat(actor.InstanceID, true));
        _manager.Update();
    }

    public void Model(byte animation) => World.Execute(new ActorState.OpModelState(Boss.InstanceID, new(0, animation, 0)));
    public void Move(Actor actor, WPos pos, int facing = 0) => World.Execute(new ActorState.OpMove(actor.InstanceID, new(pos.X, 0, pos.Z, facing.Degrees().Rad)));
    public void Step(float seconds)
    {
        World.Execute(new WorldState.OpFrameStart(new(World.FutureTime(seconds), World.Frame.QPC + (ulong)(seconds * TimeSpan.TicksPerSecond),
            World.Frame.Index + 1, seconds, seconds, 1), default, default, default));
        _manager.Update();
    }

    public void Cast(Actor actor, uint aid, float seconds, int facing, WPos? lockedOrigin = null)
    {
        World.Execute(new ActorState.OpCastInfo(actor.InstanceID, new()
        {
            Action = new(ActionType.Spell, aid),
            TargetID = actor.InstanceID,
            Location = (lockedOrigin ?? actor.Position).ToVec3(),
            Rotation = facing.Degrees(),
            TotalTime = seconds - ActorCastInfo.NPCFinishDelay
        }));
        _manager.Update();
    }

    public void Stop(Actor actor)
    {
        World.Execute(new ActorState.OpCastInfo(actor.InstanceID, null));
        _manager.Update();
    }

    public void Strike(uint aid, int facing)
    {
        World.Execute(new ActorState.OpCastEvent(Boss.InstanceID, new(new(ActionType.Spell, aid), Boss.InstanceID, 0, 1, default, 0, 0, facing.Degrees())));
        _manager.Update();
    }

    public GenericAOEs.AOEInstance[] Areas() => Module.Components.OfType<GenericAOEs>().SelectMany(c => c.ActiveAOEs(0, Player).ToArray()).ToArray();
    public AIHints Hints()
    {
        var hints = new AIHints();
        Module.CalculateAIHints(0, Player, default, hints);
        return hints;
    }

    public void Empty() => Check(Areas().Length == 0 && Hints().ForbiddenZones.Count == 0, "Stale hazard");

    public void CheckSlice(int facing)
    {
        var areas = Areas();
        Check(areas.Length == 1 && areas[0].Shape is AOEShapeCone && areas[0].Rotation.AlmostEqual(facing.Degrees(), 0.001f), "Wrong number or direction of slices");
        var zones = Hints().ForbiddenZones;
        Check(zones.Count == 1 && zones[0].Item2 == areas[0].Activation, "Drawing/AI mismatch");
        foreach (var offset in new[] { 0, -59, 59, -61, 61, -120, 120 })
        {
            var point = Center + (facing + offset).Degrees().ToDirection() * 7;
            var unsafePoint = Math.Abs(offset) < 60;
            Check(areas[0].Check(point) == unsafePoint && zones[0].Item1.Contains(point) == unsafePoint, "Incorrect angle");
        }
        Check(!zones[0].Item1.Contains(Center + facing.Degrees().ToDirection() * 27.1f), "Bad range");
    }

    public void Rotate(int facing, int count)
    {
        Move(Boss, Center, facing - 22);
        Cast(Boss, Sword, 9, facing);
        for (var i = 0; i < count; ++i)
        {
            CheckSlice(facing);
            if (i > 0)
            {
                Step(2.26f);
                Cast(Boss, Follow, 0.5f, facing);
                CheckSlice(facing);
            }
            Step(i == 0 ? 9 : 0.5f);
            Strike(i == 0 ? Sword : Follow, facing);
            Stop(Boss);
            facing -= 120;
        }
        Empty();
    }

    public static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }

    public void Dispose() => _manager.Dispose();
}
