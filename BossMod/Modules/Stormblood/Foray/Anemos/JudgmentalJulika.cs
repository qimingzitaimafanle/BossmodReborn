namespace BossMod.Stormblood.Foray.Anemos.JudgmentalJulika;

public enum OID : uint
{
    Boss = 0x21F3,
    JudgmentalFloret = 0x21F1
}

public enum AID : uint
{
    AutoAttack = 10979,
    AutoAttackFloret = 10978,
    SummonFloret = 10950,
    VineProbe = 10953, // Boss->self, no cast, range 6+R width 7 rect
    EarthyBreathCast = 10954, // JudgmentalFloret->self, 3.0s cast, starts channel
    EarthyBreath = 10955, // JudgmentalFloret->self, no cast, range 7+R width 3 rect
    EarthyBreathEnd = 10957 // JudgmentalFloret->self, ends channel
}

public enum SID : uint
{
    Bind = 280 // JudgmentalFloret->self while channeling
}

sealed class VineProbe(BossModule module) : Components.Cleave(module, (uint)AID.VineProbe, new AOEShapeRect(11.6f, 3.5f));
sealed class Florets(BossModule module) : Components.Adds(module, (uint)OID.JudgmentalFloret);

// Each floret locks its own direction. Damage starts after the visual cast and repeats until the floret stops channeling.
sealed class EarthyBreath(BossModule module) : Components.GenericAOEs(module, (uint)AID.EarthyBreath)
{
    private static readonly AOEShapeRect _shape = new(7.9f, 1.5f);
    private readonly List<AOEInstance> _aoes = [];
    public bool Active => _aoes.Count != 0;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EarthyBreathCast)
            Show(caster, spell.Rotation, Module.CastFinishAt(spell, 0.6d));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EarthyBreathCast && !spell.EventHappened)
            Remove(caster);
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        // Recover a channel already in progress when the module activates.
        if (actor.OID == (uint)OID.JudgmentalFloret && status.ID == (uint)SID.Bind && status.SourceID == actor.InstanceID && actor.ModelState.ModelState == 8)
            Show(actor, actor.Rotation, WorldState.CurrentTime);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch ((AID)spell.Action.ID)
        {
            case AID.EarthyBreathCast:
            case AID.EarthyBreath:
                Show(caster, spell.Rotation, WorldState.FutureTime(0.6d));
                break;
            case AID.EarthyBreathEnd:
                Remove(caster);
                break;
        }
    }

    public override void Update()
    {
        // A floret can disappear or die without sending the end action.
        var cutoff = WorldState.FutureTime(-1d);
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            var aoe = _aoes[i];
            if (aoe.Activation < cutoff || WorldState.Actors.Find(aoe.ActorID) is not { IsDead: false })
                _aoes.RemoveAt(i);
        }
    }

    private void Show(Actor caster, Angle rotation, DateTime activation)
    {
        Remove(caster);
        _aoes.Add(new(_shape, caster.Position.Quantized(), rotation, activation, actorID: caster.InstanceID));
    }

    private void Remove(Actor caster)
    {
        for (var i = 0; i < _aoes.Count; ++i)
        {
            if (_aoes[i].ActorID == caster.InstanceID)
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
    }
}

sealed class JudgmentalJulikaStates : StateMachineBuilder
{
    public JudgmentalJulikaStates(BossModule module) : base(module)
    {
        // Florets can finish their casts and continue breathing after Julika dies.
        TrivialPhase()
            .ActivateOnEnter<VineProbe>()
            .ActivateOnEnter<Florets>()
            .ActivateOnEnter<EarthyBreath>()
            .Raw.Update = () => (module.PrimaryActor.IsDeadOrDestroyed || module.PrimaryActor.HPMP.CurHP == 0) && module.FindComponent<EarthyBreath>() is not { Active: true };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1346, SortOrder = 12)]
public sealed class JudgmentalJulika(WorldState ws, Actor primary) : AnemosNM(ws, primary)
{
    public override bool CheckReset() => base.CheckReset() && FindComponent<EarthyBreath>() is not { Active: true };
}
