using System.Reflection;
using System.Runtime.Loader;
using BossMod;
using Lumina;
using Lumina.Data;

if (args.Length == 0 || args.Contains("--help"))
{
    Console.WriteLine("EurekaCollector (--out PRIVATE_REPO | --verify PRIVATE_REPO) [--island Pyros|Anemos|Pagos|Hydatos|all] [--fate ID] [--input REPLAY_FOLDER] [--sqpack GAME_SQPACK] [--latest N]");
    return 0;
}
var options = new Dictionary<string,string>();
for (var i=0; i<args.Length; i+=2)
{
    if (i+1==args.Length || args[i] is not ("--input" or "--island" or "--out" or "--verify" or "--fate" or "--sqpack" or "--latest") || !options.TryAdd(args[i], args[i+1]))
        throw new ArgumentException("Check --help for valid options");
}
var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher");
var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(root, "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
if (options.ContainsKey("--verify") == options.ContainsKey("--out"))
    throw new ArgumentException("Supply either --verify or --out with the private data root.");
var verify = options.ContainsKey("--verify");
var output = Path.GetFullPath(options[verify ? "--verify" : "--out"]);
var marker = Path.Combine(output, ".eureka-data");
if (!File.Exists(marker) || File.ReadAllText(marker).Trim() != "eureka-nm-data-v1" || File.Exists(Path.Combine(output, "BossModReborn.sln")))
    throw new ArgumentException("Output must be the root of the private Eureka data repository with its original .eureka-data marker.");
var input = options.GetValueOrDefault("--input", Path.Combine(root, "pluginConfigs", "BossModReborn", "replays"));
var zones = SampleStore.Zones;
var island = options.GetValueOrDefault("--island",verify ? "all" : "Pyros");
if (!zones.ContainsKey(island) && island!="all")
    throw new ArgumentException("Choose Pyros, Anemos, Pagos, Hydatos or all.");
var fate = uint.Parse(options.GetValueOrDefault("--fate","0"));
var limit = int.Parse(options.GetValueOrDefault("--latest",int.MaxValue.ToString()));
if (limit <= 0) throw new ArgumentException("--latest must be positive.");
var sqpack = options.GetValueOrDefault("--sqpack") ?? Environment.GetEnvironmentVariable("FFXIV_SQPACK");
using var lumina = sqpack == null ? null : new GameData(sqpack, new LuminaOptions { DefaultExcelLanguage = Language.English });
var store = new SampleStore(output,lumina);
if (verify) return store.Verify(island,fate);
var files = Directory.EnumerateFiles(input, "*.log")
    .Where(p => zones.Keys.Any(z => (island=="all" || island.Equals(z,StringComparison.OrdinalIgnoreCase)) &&
        Path.GetFileName(p).Contains("Eureka"+z,StringComparison.OrdinalIgnoreCase)))
    .OrderByDescending(File.GetLastWriteTimeUtc).Take(limit).ToList();
if (files.Count==0)
    throw new ArgumentException("No matching BMR replays. Check the input folder, island and recording settings.");
var export = new SortedDictionary<uint,int>();
var written = 0;
var skipped = 0;
var errors = 0;
Service.Config._nodes[typeof(BossModuleConfig)] = new BossModuleConfig();
var read = typeof(ReplayParserLog).GetMethod("StreamRecording",BindingFlags.Static|BindingFlags.NonPublic)
    ?.CreateDelegate<Action<string,Func<WorldState,WorldState.Operation,bool>,CancellationToken>>()
    ?? throw new NotSupportedException("This BossModReborn version lacks the expected streaming replay API.");
Console.WriteLine($"BMR {typeof(BossModule).Assembly.GetName().Version}, input files {files.Count}");
foreach (var path in files)
{
    var fi = new FileInfo(path);
    if (fi.Length == 0 || fi.Length > 256L*1024*1024 || fi.LastWriteTimeUtc > DateTime.UtcNow.AddSeconds(-15)) { ++skipped; continue; }
    var scan = new EncounterScan();
    try
    {
        read(path,scan.Visit,CancellationToken.None);
        if (new FileInfo(path).Length != fi.Length) { ++skipped; continue; }
    }
    catch (Exception ex)
    {
        // Exception messages can include a filename, character or world. Keep them local.
        ++errors;
        Console.Error.WriteLine($"Rejected input #{files.IndexOf(path)+1} ({ex.GetBaseException().GetType().Name})");
        continue;
    }
    var folder = zones.FirstOrDefault(kv=>kv.Value==scan.Zone).Key;
    if (folder == null || (island!="all" && !folder.Equals(island,StringComparison.OrdinalIgnoreCase))) { ++skipped; continue; }
    var samples = scan.Fights().Where(s=>fate==0 || s.Fate==fate).ToList();
    if (samples.Count==0) { ++skipped; continue; }
    foreach (var sample in samples)
    {
        if (store.Write(folder,sample)) ++written;
        export[sample.Fate] = export.GetValueOrDefault(sample.Fate)+1;
    }
}
Console.WriteLine($"FATEs {export.Count}, samples {export.Values.Sum()}, written {written}, skipped {skipped}, errors {errors}");
foreach (var pair in export) Console.WriteLine($"{pair.Key}  {pair.Value}");
return errors==0 ? 0 : 2;
