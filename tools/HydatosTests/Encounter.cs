using BossMod;
using BossMod.Components;

// Drive the built module through the same manager and world-state events as a replay.
sealed class Encounter : IDisposable
{
    public readonly WorldState World = new(TimeSpan.TicksPerSecond, "test");
    public readonly Actor Player;
    public readonly Actor Boss;
    readonly BossModuleManager _manager;

    public BossModule? Active => _manager.ActiveModule is { StateMachine.ActivePhase: not null } m ? m : null;
    public BossModule Module => Active ?? throw new InvalidOperationException("Expected an active encounter");

    public Encounter(uint oid, uint name, uint fate, float radius)
    {
        World.Frame.Timestamp = DateTime.UnixEpoch;
        World.Execute(new WorldState.OpZoneChange(827, 639));
        Player = Spawn(0, 0.5f, type: ActorType.Player);
        World.Execute(new PartyState.OpModify(0, new(1, Player.InstanceID, false)));
        _manager = new(World, followConfig: false, quiet: true);
        _manager.ModuleLoaded.Subscribe(m => m.Error.Subscribe((_, _, message) => throw new InvalidOperationException(message)));
        _manager.ModuleCrashed.Subscribe((_, ex) => throw new InvalidOperationException("Module crashed", ex));
        Boss = Spawn(oid, radius, name, fate);
    }

    public void Dispose() => _manager.Dispose();

    public Actor Spawn(uint oid, float radius, uint name = 0, uint fate = 0, ActorType type = ActorType.Enemy)
    {
        var index = World.Actors.Actors.Count;
        var id = (ulong)(index + 1);
        World.Execute(new ActorState.OpCreate(id, oid, index * 2, 0, "", name, type, Class.None, 70, default,
            radius, new(100, 100, 0, 0, 0), true, type == ActorType.Player, 0, fate, 0));
        return World.Actors.Find(id)!;
    }

    public void Fate(uint id)
    {
        World.Execute(new ClientState.OpActiveFateChange(id == 0 ? default : new(id, default, 80, 0, 0, 0)));
        _manager.Update();
    }

    public void Combat(bool engaged)
    {
        World.Execute(new ActorState.OpCombat(Boss.InstanceID, engaged));
        _manager.Update();
    }

    public void Advance(float seconds)
    {
        World.Execute(new WorldState.OpFrameStart(new(World.FutureTime(seconds),
            World.Frame.QPC + (ulong)(seconds * TimeSpan.TicksPerSecond), World.Frame.Index + 1, seconds, seconds, 1),
            default, default, default));
        _manager.Update();
    }

    public void Cast(Actor source, uint id, float duration, WPos aim = default, Angle facing = default,
        Actor? target = null, bool interruptible = false, bool groundTarget = false)
    {
        World.Execute(new ActorState.OpCastInfo(source.InstanceID, new()
        {
            Action = new(ActionType.Spell, id),
            Location = aim.ToVec3(),
            Rotation = facing,
            TargetID = groundTarget ? 0xE0000000 : (target ?? source).InstanceID,
            TotalTime = duration - ActorCastInfo.NPCFinishDelay,
            ElapsedTime = 0.5f,
            Interruptible = interruptible
        }));
    }

    public void Stop(Actor source) => World.Execute(new ActorState.OpCastInfo(source.InstanceID, null));

    public void Hit(Actor source, uint id, Actor target) => World.Execute(new ActorState.OpCastEvent(source.InstanceID,
        new(new(ActionType.Spell, id), target.InstanceID, 0, 1, default, 0, 0, source.Rotation)));

    public GenericAOEs.AOEInstance[] Areas() => Module.Components.OfType<GenericAOEs>()
        .SelectMany(c => c.ActiveAOEs(0, Player).ToArray()).ToArray();

    public AIHints Hints(Actor? enemy = null, int priority = 0)
    {
        var hints = new AIHints();
        if (enemy != null)
            hints.PotentialTargets.Add(hints.RentEnemy(enemy.CharacterSpawnIndex, enemy, priority, false));
        Module.CalculateAIHints(0, Player, default, hints);
        return hints;
    }

    public void CheckArea(Actor source, float duration, WPos[] inside, WPos[] outside)
    {
        var area = Areas().Single();
        var zone = Hints().ForbiddenZones.Single();
        Check(area.ActorID == source.InstanceID && area.Activation == zone.activation &&
            Math.Abs((area.Activation - World.FutureTime(duration - 0.5f)).TotalMilliseconds) < 1, "Wrong caster or activation");
        Check(inside.All(p => area.Check(p) && zone.shapeDistance.Contains(p)), "Missing danger inside shape");
        Check(outside.All(p => !area.Check(p) && !zone.shapeDistance.Contains(p)), "False danger outside shape");
        Check(!Module.Components.OfType<GenericKnockback>().Any(c => c.ActiveKnockbacks(0, Player).Length > 0), "Unexpected displacement");
    }

    public void CheckClear()
    {
        var hints = Hints();
        Check(Areas().Length == 0 && hints.ForbiddenZones.Count == 0 && hints.PredictedDamage.Count == 0, "Stale danger");
    }

    public static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }
}
