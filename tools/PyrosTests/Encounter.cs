using System.Numerics;
using BossMod;
using BossMod.Components;

// Small synthetic encounters exercise the built plugin, including its source-generated factories.
sealed class Encounter : IDisposable
{
    public readonly WorldState World = new(TimeSpan.TicksPerSecond, "test");
    public readonly Actor Player;
    public readonly Actor Boss;
    public readonly BossModuleManager Manager;
    public readonly BossModule Module;

    public Encounter(uint oid)
    {
        World.Frame.Timestamp = DateTime.UnixEpoch;
        World.Execute(new WorldState.OpZoneChange(795, 598));
        Player = Spawn(0, ActorType.Player);
        World.Execute(new PartyState.OpModify(0, new(1, Player.InstanceID, false)));
        Manager = new(World, followConfig: false, quiet: true);
        Boss = Spawn(oid);
        World.Execute(new ActorState.OpCombat(Boss.InstanceID, true));
        Manager.Update();
        Module = Manager.ActiveModule ?? throw new Exception($"No module for {oid:X}");
        Check(Module.Components.Count > 0, $"Inactive module for {oid:X}");
    }

    public void Dispose() => Manager.Dispose();

    public Actor Spawn(uint oid, ActorType type = ActorType.Enemy, WPos pos = default)
    {
        var index = World.Actors.Actors.Count;
        var id = (ulong)(index + 1);
        World.Execute(new ActorState.OpCreate(id, oid, index * 2, 0, "", 0, type, Class.None, 70, pos.ToVec4(),
            1, new(100, 100, 0, 0, 0), true, type == ActorType.Player, 0, 0, 0));
        return World.Actors.Find(id)!;
    }

    public void Cast(uint action, float duration, Actor? caster = null, Actor? target = null, WPos? origin = null, Angle rotation = default)
    {
        caster ??= Boss;
        var p = origin ?? caster.Position;
        World.Execute(new ActorState.OpCastInfo(caster.InstanceID, new()
        {
            Action = new(ActionType.Spell, action),
            TargetID = (target ?? caster).InstanceID,
            Location = new Vector3(p.X, 0, p.Z),
            Rotation = rotation,
            TotalTime = duration - ActorCastInfo.NPCFinishDelay
        }));
    }

    public void Finish(Actor? caster = null) => World.Execute(new ActorState.OpCastInfo((caster ?? Boss).InstanceID, null));

    public void Hit(uint action, Actor? caster = null, Actor? target = null)
    {
        caster ??= Boss;
        World.Execute(new ActorState.OpCastEvent(caster.InstanceID,
            new(new(ActionType.Spell, action), (target ?? caster).InstanceID, 0, 1, default, 0, 0, caster.Rotation)));
    }

    public void Status(uint id, double duration = 0, ushort extra = 0, Actor? target = null)
        => World.Execute(new ActorState.OpStatus((target ?? Player).InstanceID, 0, id == 0 ? default
            : new(id, extra, World.FutureTime(duration), Boss.InstanceID)));

    public void Advance(double seconds)
    {
        World.Execute(new WorldState.OpFrameStart(new(World.FutureTime(seconds), World.Frame.QPC + (ulong)(seconds * TimeSpan.TicksPerSecond),
            World.Frame.Index + 1, (float)seconds, (float)seconds, 1), default, default, default));
        Manager.Update();
    }

    public GenericAOEs.AOEInstance[] AOEs() => Module.Components.OfType<GenericAOEs>()
        .SelectMany(c => c.ActiveAOEs(0, Player).ToArray()).ToArray();

    public GenericKnockback.Knockback Knockback() => Module.Components.OfType<GenericKnockback>()
        .SelectMany(c => c.ActiveKnockbacks(0, Player).ToArray()).Single();

    public AIHints AI()
    {
        var hints = new AIHints();
        Module.CalculateAIHints(0, Player, default, hints);
        return hints;
    }

    public static void Check(bool result, string message)
    {
        if (!result)
            throw new Exception(message);
    }
}
