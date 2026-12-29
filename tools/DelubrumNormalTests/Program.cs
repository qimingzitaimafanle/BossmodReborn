using System.Runtime.Loader;
using BossMod;
using BossMod.Components;
using static Encounter;

var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var path = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};

Run();

static void Run()
{
    Service.Config.Initialize();
    Action[] tests = [
        EarlyEncounters.Mercy, DahuCharge, EarlyEncounters.Dahu, EarlyEncounters.Howl,
        MiddleEncounters.Guards, MiddleEncounters.Phantom,
        Avowed.Arrows, Avowed.Elements, Avowed.Arsenal,
        Queen.Edict, Queen.Guards, Queen.Knockback, Queen.Combinations
    ];
    foreach (var test in tests)
    {
        try
        {
            test();
            Console.WriteLine($"PASS {test.Method.DeclaringType?.Name}.{test.Method.Name}");
        }
        catch (Exception e)
        {
            Environment.ExitCode = 1;
            Console.Error.WriteLine($"FAIL {test.Method.DeclaringType?.Name}.{test.Method.Name}: {e}");
        }
    }
}

static void DahuCharge()
{
    using var e = new Encounter(0x30A6, 9751, new(82, 138), 4.6f);
    e.Combat(true);
    var charge = e.Module.Components.OfType<ChargeAOEs>().Single(c => c.WatchedAction == 22372);
    var endpoint = new WPos(107.53f, 152.73f);
    var inside = new WPos(94.76f, 145.36f);
    var outside = new WPos(94.76f, 138);
    int Sample(bool casting)
    {
        var goals = 0;
        for (var i = 0; i < 120; ++i)
        {
            var h = e.Hints(e.Boss);
            var aoes = charge.ActiveAOEs(0, e.Player);
            Check(aoes.Length == (casting ? 1 : 0), "Charge shape flickered");
            if (casting)
            {
                var z = h.ForbiddenZones.Single();
                Check(aoes[0].Activation == z.activation && aoes[0].Check(inside) && !aoes[0].Check(outside)
                    && z.shapeDistance.Contains(inside) && !z.shapeDistance.Contains(outside), "Charge avoidance changed");
            }
            if (h.GoalZones.Count > 0)
            {
                ++goals;
                if (casting)
                    Check(h.GoalZones.Single()(endpoint) == 5 && h.GoalZones.Single()(outside) == 0, "Wrong charge goal");
            }
        }
        return goals;
    }
    var idle = Sample(false);
    e.Cast(e.Boss, 22372, 3, endpoint, groundTarget: true);
    var active = Sample(true);
    e.Stop(e.Boss);
    var cancelled = Sample(false);
    e.Cast(e.Boss, 22373, 5, e.Boss.Position);
    var unrelated = Sample(false);
    e.Stop(e.Boss);
    e.Cast(e.Boss, 22372, 3, endpoint, groundTarget: true);
    e.Hit(e.Boss, 22372, e.Boss);
    e.Stop(e.Boss);
    var resolved = Sample(false);
    Console.WriteLine($"Dahu goals per 120 queries: idle={idle} charge={active} cancelled={cancelled} other={unrelated} resolved={resolved}, casts={charge.NumCasts}");
    Check((idle, active, cancelled, unrelated, resolved, charge.NumCasts) == (0, 120, 0, 0, 0, 1), "Unstable Hot Charge goals or cast count");
    e.CheckClear();
}
