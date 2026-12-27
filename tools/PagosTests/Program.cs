using System.Runtime.Loader;

if (args.Length != 1 || args[0] is "-h" or "--help")
{
    Console.WriteLine("PagosTests <replay file or directory>");
    return args.Length == 1 ? 0 : 2;
}

var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var path = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};

try
{
    return ReplayAudit.Run(args[0]);
}
catch (Exception ex)
{
    // Keep diagnostics on stdout. Windows PowerShell can append the original
    // command, including its input path, when formatting redirected stderr.
    Console.WriteLine($"Could not run checks ({ex.GetBaseException().GetType().Name})");
    return 2;
}
