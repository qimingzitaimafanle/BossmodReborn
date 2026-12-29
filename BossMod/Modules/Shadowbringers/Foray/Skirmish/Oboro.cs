namespace BossMod.Shadowbringers.Foray.Skirmish.Oboro;

public enum OID : uint
{
    Boss = 0x33A7, // Untargetable bombing helpers, present across the collection area
    Satellite = 0x33A5,
    Infantry = 0x33A6,
    Duplicarius = 0x33F6
}

public enum AID : uint
{
    Bombardment = 24915
}

sealed class Bombardment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Bombardment, 6f);

// A helper that comes into view partway through a salvo can lack a cast-start
// packet. Preview its position only while a synchronized salvo is in progress.
// Only a real cast may create an AI exclusion zone.
sealed class IncomingBombers(BossModule module) : Components.GenericAOEs(module)
{
    private readonly Bombardment _casts = module.FindComponent<Bombardment>()!;
    private readonly List<AOEInstance> _preview = [];
    private bool _initialized;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_preview);

    public override void OnActorCreated(Actor actor)
    {
        if (!_initialized || actor.OID != (uint)OID.Boss || actor.FateID != 1718 || actor.IsAlly || _casts.Casters.Count < 2)
            return;
        var end = _casts.Casters[0].Activation;
        if (end > WorldState.CurrentTime && Math.Abs((end - _casts.Casters[1].Activation).TotalSeconds) < 0.25d)
            _preview.Add(new(_casts.Shape, actor.Position, activation: end, risky: false, actorID: actor.InstanceID));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Bombardment)
            Forget(caster);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Bombardment)
            Forget(caster);
    }

    public override void OnActorDestroyed(Actor actor) => Forget(actor);

    private void Forget(Actor actor)
    {
        if (_preview.Count > 0)
            _preview.RemoveAll(a => a.ActorID == actor.InstanceID);
    }

    public override void Update()
    {
        _initialized = true;
        for (var i = _preview.Count - 1; i >= 0; --i)
        {
            var left = (_preview[i].Activation - WorldState.CurrentTime).TotalSeconds;
            if (left < -0.25d || left > 0.25d && _casts.Casters.Count == 0)
                _preview.RemoveAt(i);
        }
    }
}

sealed class OboroStates : StateMachineBuilder
{
    public OboroStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Bombardment>()
            .ActivateOnEnter<IncomingBombers>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1718u)]
public sealed class Oboro(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly WPos _center = new(66.61f, 641.23f);
    private static readonly uint[] _enemies = [(uint)OID.Satellite, (uint)OID.Infantry, (uint)OID.Duplicarius];

    public override bool ShouldLoad(WPos playerPos) => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1718 && playerPos.InCircle(_center, 65f);
    protected override bool CheckPull() => PrimaryActor.InCombat && Raid.Player()?.Position.InCircle(_center, 50f) == true;
    public override bool CheckReset() => !PrimaryActor.InCombat || Raid.Player()?.Position.InCircle(_center, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var oid in _enemies)
            foreach (var enemy in Enemies(oid))
                if (enemy.FateID == 1718 && enemy.IsTargetable && !enemy.IsAlly)
                    Arena.Actor(enemy);
    }
}
