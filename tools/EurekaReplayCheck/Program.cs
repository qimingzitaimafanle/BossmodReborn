using System.Runtime.Loader;

var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher");
var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(root, "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};

return Checks.Run(args, Path.Combine(root, "pluginConfigs", "BossModReborn", "replays"));
