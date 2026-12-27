namespace BossMod.Stormblood.Foray.Pyros.Eldthurs;

public enum OID : uint
{
    Boss = 0x2484, // R2.85
    Helper = 0x2559,
    SulphuricSlime = 0x255A // R1.5
}

public enum AID : uint
{
    Scoop = 13302, // Boss->self, 4.0s, type 13 excludes hitbox
    Spin = 13303, // Boss->self, 4.0s, knockback 20
    Buffet = 13304, // Boss->self, 4.0s
    Mash = 13305, // Boss->self, 2.5s
    FierySneeze = 13306, // Boss->self, 4.0s, visual
    FierySneezeAOE = 13307, // Helper->self, no cast, 50y
    Detonation = 13308, // SulphuricSlime->self, 2.0s
    SpinSlimes = 13313 // Helper->slimes, no cast, knockback 15
}

sealed class Scoop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Scoop, new AOEShapeCone(15f, 60f.Degrees()));
sealed class Spin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spin, 11f);
sealed class SpinKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Spin, 20f, shape: new AOEShapeCircle(11f));
sealed class Buffet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Buffet, new AOEShapeCone(10.85f, 60f.Degrees()));
sealed class Mash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Mash, new AOEShapeRect(14.85f, 2f));
sealed class Detonation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Detonation, 7.5f);

// Slimes land about 1.2s after Spin. Terrain can shorten the displacement, so only draw outlines
// until the actual Detonation casts give exact centers for the AI.
sealed class SlimeLandings(BossModule module) : BossComponent(module)
{
    private readonly Dictionary<ulong, WPos> _landings = [];
    private DateTime _expire;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Spin)
        {
            _landings.Clear();
            _expire = Module.CastFinishAt(spell, 2d);
            foreach (var slime in Module.Enemies((uint)OID.SulphuricSlime))
            {
                if (!slime.IsDead && slime.CastInfo == null)
                {
                    _landings[slime.InstanceID] = Components.GenericKnockback.AwayFromSource(slime.Position, spell.LocXZ, 15f);
                }
            }
        }
        else if (spell.Action.ID == (uint)AID.Detonation)
        {
            _landings.Remove(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _landings.Remove(actor.InstanceID);

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Spin && !spell.EventHappened)
        {
            _landings.Clear();
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (WorldState.CurrentTime < _expire)
        {
            foreach (var pos in _landings.Values)
            {
                Arena.AddCircleUnfilled(pos, 7.5f, Colors.Danger);
            }
        }
    }
}

sealed class FierySneeze(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.FierySneeze, (uint)AID.FierySneezeAOE, 1.05d)
{
    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == ActionVisual && !spell.EventHappened)
        {
            Activation = default;
        }
    }

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(1d))
        {
            Activation = default;
        }
    }
}

sealed class EldthursStates : StateMachineBuilder
{
    public EldthursStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Scoop>()
            .ActivateOnEnter<Spin>()
            .ActivateOnEnter<SpinKB>()
            .ActivateOnEnter<Buffet>()
            .ActivateOnEnter<Mash>()
            .ActivateOnEnter<Detonation>()
            .ActivateOnEnter<SlimeLandings>()
            .ActivateOnEnter<FierySneeze>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1396, SortOrder = 9)]
public sealed class Eldthurs(WorldState ws, Actor primary) : PyrosNM(ws, primary);
