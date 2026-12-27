namespace BossMod.Stormblood.Foray.Hydatos.Tristitia;

public enum OID : uint
{
    Boss = 0x2741, // R4.0
    Tristitia = 0x2740, // R6.0
}

public enum AID : uint
{
    AutoAttack1 = 14923, // Boss->player, no cast, single-target
    AutoAttack2 = 14919, // Tristitia->player, no cast, single-target

    WatergaIII = 14922, // Tristitia->location, 3.0s cast, range 8 circle
    SpineLash1 = 14924, // Boss->self, 3.0s cast, range 5+R 90-degree cone
    SpineLash2 = 14921, // Tristitia->self, 3.0s cast, range 5+R 90-degree cone
    ShockSpikes = 14920, // Tristitia->self, 5.0s cast, single-target, applies shock spike buff
    TornadoII1 = 15914, // Tristitia->self, 5.0s cast, range 5-40 donut
    TornadoII2 = 15915, // Tristitia->self, no cast, range 5-40 donut
    AerogaIV1 = 15912, // Tristitia->self, 3.5s cast, range 10 circle
    AerogaIV2 = 15913, // Tristitia->self, no cast, range 10 circle
    MightyStrikes = 15910, // Tristitia->self, 3.0s cast, single-target, applies critical strikes buff
    Meteor = 15911, // Tristitia->self, 5.0s cast, range 40 circle
    Dualcast = 15909 // Tristitia->self, 2.0s cast, single-target
}

public enum SID : uint
{
    ShockSpikes = 199, // Boss->Boss, extra=0x64
    CriticalStrikes = 1797, // Tristitia->self
    Dualcast = 1798 // Tristitia->self
}

class WatergaIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WatergaIII, 8f);
class SpineLash1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpineLash1, new AOEShapeCone(9f, 45f.Degrees()));
class SpineLash2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpineLash2, new AOEShapeCone(11f, 45f.Degrees()));
class ShockSpikes(BossModule module) : Components.Dispel(module, (uint)SID.ShockSpikes, (uint)AID.ShockSpikes)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Module.PrimaryActor.FindStatus(SID.ShockSpikes) != null && hints.FindEnemy(Module.PrimaryActor) is { } boss)
            boss.Spikes = true;
    }
}

class MightyStrikes(BossModule module) : Components.Dispel(module, (uint)SID.CriticalStrikes, (uint)AID.MightyStrikes);

class Meteor(BossModule module) : Components.RaidwideCast(module, (uint)AID.Meteor, "Mitigate Meteor or stay beyond 40y!")
{
    // This is a type 2 circle. Players elsewhere on the island are outside its range.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, 40f);
                if (targets != default)
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
            }
        }
    }
}

class TornadoIIAerogaIVDualCast(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(10f);
    private static readonly AOEShapeDonut donut = new(5f, 40f);
    private const double FollowupDelay = 3.1;
    private readonly List<AOEInstance> _aoes = [with(2)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor || (AID)spell.Action.ID is not (AID.TornadoII1 or AID.AerogaIV1))
            return;

        // The player may enter after Dualcast was applied, or its cast may have been cancelled.
        var dual = caster.FindStatus(SID.Dualcast, WorldState.CurrentTime) != null;
        var tornado = (AID)spell.Action.ID == AID.TornadoII1;
        var finish = Module.CastFinishAt(spell);
        _aoes.Clear();
        _aoes.Add(new(tornado ? donut : circle, spell.LocXZ, default, finish, dual ? Colors.Danger : default, actorID: caster.InstanceID));
        if (dual)
            _aoes.Add(new(tornado ? circle : donut, spell.LocXZ, default, finish.AddSeconds(FollowupDelay), risky: false, actorID: caster.InstanceID));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && !spell.EventHappened && (AID)spell.Action.ID is AID.TornadoII1 or AID.AerogaIV1)
            _aoes.Clear();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor || _aoes.Count == 0)
            return;

        switch ((AID)spell.Action.ID)
        {
            case AID.TornadoII1:
            case AID.AerogaIV1:
                _aoes.RemoveAt(0);
                if (_aoes.Count != 0)
                    _aoes[0] = _aoes[0] with { Risky = true, Activation = WorldState.FutureTime(FollowupDelay) };
                break;
            case AID.TornadoII2:
            case AID.AerogaIV2:
                _aoes.Clear();
                break;
        }
    }

    public override void Update()
    {
        if (_aoes.Count != 0 && WorldState.CurrentTime > _aoes[^1].Activation.AddSeconds(1))
            _aoes.Clear();
    }
}

class PhuaboStates : StateMachineBuilder
{
    public PhuaboStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SpineLash1>()
            .Raw.Update = () =>
            {
                var adds = module.Enemies((uint)OID.Boss);
                var countadds = adds.Count;
                var areAddsDestroyed = true;
                for (var i = 0; i < countadds; ++i)
                {
                    if (!adds[i].IsDestroyed)
                    {
                        areAddsDestroyed = false;
                    }
                }
                var boss = module.Enemies((uint)OID.Tristitia);
                var countBoss = boss.Count;
                var isBossTargetable = false;
                for (var i = 0; i < countBoss; ++i)
                {
                    if (boss[i].IsTargetable)
                    {
                        isBossTargetable = true;
                    }
                }
                return areAddsDestroyed || isBossTargetable;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1422, SortOrder = 12)]
public class Phuabo(WorldState ws, Actor primary) : BASupportFate(ws, primary);

class TristitiaStates : StateMachineBuilder
{
    public TristitiaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ShockSpikes>()
            .ActivateOnEnter<MightyStrikes>()
            .ActivateOnEnter<TornadoIIAerogaIVDualCast>()
            .ActivateOnEnter<WatergaIII>()
            .ActivateOnEnter<SpineLash2>()
            .ActivateOnEnter<Meteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1422, PrimaryActorOID = (uint)OID.Tristitia, SortOrder = 13)]
public class Tristitia(WorldState ws, Actor primary) : BASupportFate(ws, primary);

public abstract class BASupportFate(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    public static readonly uint[] All = [(uint)OID.Boss, (uint)OID.Tristitia];

    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, All);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID is (uint)OID.Boss or (uint)OID.Tristitia && e.Priority is >= 0 or AIHints.Enemy.PriorityUndesirable)
                e.Priority = 1;
        }
    }
}
