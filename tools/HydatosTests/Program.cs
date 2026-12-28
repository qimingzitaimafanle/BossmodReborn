using System.Runtime.Loader;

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
    BossMod.Service.Config.Initialize();
    KhalamariTests.Run();
    StegodonTests.Run();
    MolechTests.Run();
    PiasaTests.Run();
    FrostmaneTests.Run();
    DaphneTests.Run();
    KingGoldemarTests.Run();
    LeukeTests.Run();
    BarongTests.Run();
    CetoTests.Run();
    TristitiaTests.Run();
    ProvenanceWatcherTests.Run();
    OvniTests.Run();
}
