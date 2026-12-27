using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using BossMod;
using Lumina;
using Lumina.Data;

sealed record ActionInfo(string Name, byte CastType, byte EffectRange, byte XAxisModifier,
    ushort Cast100ms, bool TargetArea, string? Omen, string? OmenAlly);

sealed record Sample(int Schema, ushort Zone, uint Fate, uint[] Bosses,
    SortedDictionary<uint,ActionInfo> Actions, List<Observation> Events, Indicator[] Indicators);

sealed class SampleStore(string root, GameData? game)
{
    private readonly Lumina.Excel.ExcelSheet<Lumina.Excel.Sheets.Action>? _sheet =
        game?.GetExcelSheet<Lumina.Excel.Sheets.Action>(Language.English);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false
    };

    public static readonly Dictionary<string,ushort> Zones = new(StringComparer.OrdinalIgnoreCase)
        { ["Anemos"]=732, ["Pagos"]=763, ["Pyros"]=795, ["Hydatos"]=827 };

    private SortedDictionary<uint,ActionInfo> Lookup(List<Observation> events)
    {
        var actions = new SortedDictionary<uint,ActionInfo>();
        if (_sheet != null)
            foreach (var id in events.Where(e=>e.Kind is "cast" or "effect").Select(e=>e.Id).Distinct())
                if (_sheet.GetRowOrDefault(id) is { } a)
                    actions[id] = new(a.Name.ToString(), a.CastType, a.EffectRange, a.XAxisModifier, a.Cast100ms,
                        a.TargetArea, a.Omen.ValueNullable?.Path.ToString(), a.Omen.ValueNullable?.PathAlly.ToString());
        return actions;
    }

    // Optional enrichments can be recovered from the same recording later.
    // Preserve v1 filenames, including for replays shared by different collectors.
    private static List<Observation> OriginalEvents(Sample sample) =>
        sample.Events.Select(e => e with
        {
            Interruptible=null, ActiveRadius=null, TargetIndicators=null, HitIndicators=null
        }).ToList();

    private static string Fingerprint(Sample sample)
    {
        var core = new { sample.Schema, sample.Zone, sample.Fate, sample.Bosses, Events=OriginalEvents(sample), sample.Indicators };
        return Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(core, Json)))[..24];
    }

    public bool Write(string island, Fight fight)
    {
        var sample = new Sample(1, Zones[island], fight.Fate, fight.Bosses, Lookup(fight.Events), fight.Events, fight.Indicators);
        var directory = Path.Combine(root,"samples",island,fight.Fate.ToString());
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory,Fingerprint(sample)+".json");
        var data = JsonSerializer.SerializeToUtf8Bytes(sample,Json);
        var upgrade = false;
        if (File.Exists(file))
        {
            // Only upgrade a byte-for-byte match for the unannotated observation.
            // Never replace a different game sheet, a hand edit, or a richer record.
            var previous = File.ReadAllBytes(file);
            if (previous.AsSpan().SequenceEqual(data)) return false;
            var original = sample with { Events=OriginalEvents(sample) };
            bool Matches(Sample candidate) => previous.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(candidate,Json));
            if (!Matches(original) && !Matches(original with {Actions=[]}) && !Matches(sample with {Actions=[]}))
                return false;
            upgrade = true;
        }

        var temp = file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            File.WriteAllBytes(temp,data);
            try { File.Move(temp,file,upgrade); }
            catch (IOException) when (!upgrade && File.Exists(file)) { return false; }
            return true;
        }
        finally { File.Delete(temp); }
    }

    public int Verify(string island, uint fate)
    {
        var directory = Path.Combine(root,"samples");
        if (!Directory.Exists(directory)) throw new InvalidDataException("No samples.");
        int count = 0, rejected = 0;
        foreach (var file in Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories))
        {
            var parts = Path.GetRelativePath(directory,file).Replace('\\','/').Split('/');
            if (parts.Length != 3 || !Zones.TryGetValue(parts[0],out var zone) ||
                !uint.TryParse(parts[1], out var id) || parts[1] != id.ToString() || !EncounterScan.IsKnown(zone,id) ||
                !Regex.IsMatch(parts[2], @"\A[a-f0-9]{24}\.json\z"))
            {
                ++rejected;
                continue;
            }
            if ((island != "all" && !island.Equals(parts[0],StringComparison.OrdinalIgnoreCase)) || (fate!=0 && fate!=id))
                continue;
            try
            {
                if (new FileInfo(file).Length > 16*1024*1024) throw new InvalidDataException();
                var data = File.ReadAllBytes(file);
                var sample = JsonSerializer.Deserialize<Sample>(data,Json) ?? throw new InvalidDataException();
                if (sample.Schema != 1 || sample.Zone != zone || sample.Fate != id || sample.Bosses.Length == 0 ||
                    parts[2] != Fingerprint(sample)+".json" ||
                    !data.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(sample,Json)) ||
                    !sample.Events.Any(e=>e.Kind is "cast" or "effect" && e.Candidate!=true) ||
                    sample.Events.Any(e=>!Valid(e,sample.Indicators)) ||
                    sample.Indicators.Any(i=>i.Kind is not ("icon" or "vfx")))
                    throw new InvalidDataException();
                if (sample.Actions.Count>0 && (_sheet == null || !sample.Actions.SequenceEqual(Lookup(sample.Events))))
                    throw new InvalidDataException("Action rows differ. Check the sqpack version.");
                ++count;
            }
            catch (Exception)
            {
                ++rejected;
                Console.Error.WriteLine($"Invalid sample {parts[0]}/{id}/{parts[2]}");
            }
        }
        Console.WriteLine($"Verified {count}, rejected {rejected}. Samples with Action rows require matching --sqpack.");
        return rejected==0 && count>0 ? 0 : 3;
    }

    private static bool Valid(Observation e, Indicator[] indicators) =>
        e.Actor > 0 && e.Pos.Length == 2 && e.Aim is null or {Length:2} &&
        (e.Interruptible == null || e.Kind == "cast") &&
        (e.ActiveRadius == null || e.ActiveRadius is >=0 and <1000) &&
        (e.TargetIndicators == null || (e.Kind is "cast" or "effect" && Links(e.TargetIndicators,e.T,indicators))) &&
        (e.HitIndicators == null || (e.Kind=="effect" && Links(e.HitIndicators,e.T,indicators))) &&
        e.Kind is "cast" or "castEnd" or "effect" or "spawn" or "combat" or "targetable" or "model"
            or "death" or "timeline" or "status" or "tether" or "icon" or "vfx" or "tetherFromPlayer" &&
        e.Target is null or "none" or "self" or "player" or "npc" or "unknown" &&
        e.Spawn?.Type is null or "Enemy" or "Part" or "Helper" &&
        (e.Effects == null || e.Effects.All(n => Enum.TryParse<ActionEffectType>(n,out var value) && value.ToString()==n ||
            Regex.IsMatch(n,@"\A(?:(?:status|self):[0-9]{1,5}|kb:[0-9]{1,5}:[0-9]{1,3})\z")));

    private static bool Links(int[] indices, int time, Indicator[] indicators) =>
        indices.Length>0 && indices.SequenceEqual(indices.Distinct().Order()) &&
        indices.All(i=>i>=0 && i<indicators.Length && (long)time-indicators[i].T is >=0 and <=15000);
}
