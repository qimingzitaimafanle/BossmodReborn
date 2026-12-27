using BossMod;
using BossMod.Components;
using System.Numerics;

// Synthetic world only. The second player is deliberately outside the party.
sealed class Encounter : IDisposable
{
    public readonly WorldState World = new(TimeSpan.TicksPerSecond, "offline");
    public readonly BossModule Module;
    public readonly Actor Boss;
    public readonly Actor Player;
    public readonly Actor Other;
    private uint _nextID;

    public Encounter(uint fate, uint oid, float radius)
    {
        World.Execute(new WorldState.OpFrameStart(new() { Timestamp = DateTime.UnixEpoch }, default, default, default));
        Player = Create(0, 0, 0.5f, 6);
        Other = Create(0, 0, 0.5f, -8);
        World.Execute(new PartyState.OpModify(0, new(1, Player.InstanceID, false)));
        Boss = Create(oid, fate, radius);
        World.Execute(new ActorState.OpCombat(Boss.InstanceID, true));
        World.Execute(new ActorState.OpTarget(Boss.InstanceID, Other.InstanceID));
        var info = BossModuleRegistry.FindByOID(oid);
        if (info?.GroupType != BossModuleInfo.GroupType.EurekaNM || info.GroupID != 283 || info.NameID != fate)
            throw new InvalidOperationException($"Wrong module registration for {fate}");
        Module = BossModuleRegistry.CreateModuleForActor(World, Boss) ?? throw new InvalidOperationException($"Missing module for {fate}");
        Module.Error.Subscribe((_, _, message) => throw new InvalidOperationException(message));
        Module.Update();
    }

    private Actor Create(uint oid, uint fate, float radius, float z = 0)
    {
        var id = ++_nextID;
        var player = oid == 0;
        World.Execute(new ActorState.OpCreate(id, oid, (int)id * 2, 0, "", 0, player ? ActorType.Player : ActorType.Enemy,
            player ? Class.PLD : Class.None, 70, new Vector4(0, 0, z, 0), radius, new(100, 100, 0, 0, 0), true, player, 0, fate, 0));
        return World.Actors.Find(id)!;
    }

    public Actor Add(uint oid, float radius = 0.5f) => Create(oid, Boss.FateID, radius);

    public void Advance(float seconds)
    {
        World.Execute(new WorldState.OpFrameStart(new(World.FutureTime(seconds), 0, World.Frame.Index + 1, seconds, seconds, 1), default, default, default));
        Module.Update();
    }

    public void Cast(uint aid, float seconds, Actor? target = null, Actor? source = null, float angle = 0, bool interruptible = false)
    {
        source ??= Boss;
        World.Execute(new ActorState.OpCastInfo(source.InstanceID, new()
        {
            Action = new(ActionType.Spell, aid), TargetID = (target ?? source).InstanceID, Location = new(source.Position.X, 0, source.Position.Z),
            Rotation = new(angle), TotalTime = seconds - ActorCastInfo.NPCFinishDelay, Interruptible = interruptible
        }));
    }

    public void Hit(uint aid, Actor? target = null, Actor? source = null)
    {
        source ??= Boss;
        World.Execute(new ActorState.OpCastEvent(source.InstanceID, new(new(ActionType.Spell, aid), (target ?? source).InstanceID, 0, 1, default, 0, 0, source.Rotation)));
    }

    public void End(Actor? source = null) => World.Execute(new ActorState.OpCastInfo((source ?? Boss).InstanceID, null));

    public AIHints AI()
    {
        var hints = new AIHints();
        foreach (var a in World.Actors)
            if (a.Type == ActorType.Enemy && a.IsTargetable && !a.IsDead)
                hints.PotentialTargets.Add(hints.RentEnemy(a.CharacterSpawnIndex, a, 0, false));
        Module.CalculateAIHints(0, Player, default, hints);
        return hints;
    }

    public GenericAOEs.AOEInstance[] AOEs => Module.Components.OfType<GenericAOEs>().SelectMany(c => c.ActiveAOEs(0, Player).ToArray()).ToArray();
    public GenericKnockback.Knockback KB => Module.FindComponent<GenericKnockback>()!.ActiveKnockbacks(0, Player)[0];
    public double In(DateTime time) => (time - World.CurrentTime).TotalSeconds;
    public void Dispose() => Module.Dispose();
}
