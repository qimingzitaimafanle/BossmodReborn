namespace BossMod.Stormblood.Foray.Anemos.Amemet;

public enum OID : uint
{
    Boss = 0x2165
}

public enum AID : uint
{
    AutoAttack = 10844, // attack, single-target

    Expulse = 10845, // single-target, 5y knockback and Prey
    RazorScales = 10846, // 44.9y 60° cone
    Overbite = 10847, // Overbite, single-target
    PrimordialRoar = 10848 // raidwide cast
}

public enum SID : uint
{
    Prey = 562
}

sealed class RazorScales(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RazorScales, new AOEShapeCone(44.9f, 30f.Degrees()));
sealed class PrimordialRoar(BossModule module) : Components.RaidwideCast(module, (uint)AID.PrimordialRoar, "Raidwide followed by a single-target knockback");

// Primordial Roar changes the follow-up to Razor Scales from Overbite to Expulse.
sealed class Overbite(BossModule module) : FollowUpHits(module, (uint)AID.RazorScales, (uint)AID.Overbite, 2.2d)
{
    private bool _expulsePhase;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && status.SourceID == Module.PrimaryActor.InstanceID)
            _expulsePhase = true;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if ((AID)spell.Action.ID is AID.PrimordialRoar or AID.Expulse)
            _expulsePhase = true;
        else if (spell.Action.ID == (uint)AID.Overbite)
            _expulsePhase = false;
        if (!_expulsePhase)
            base.OnEventCast(caster, spell);
    }
}

// Expulse selects its victim at impact. The following cone locks when Razor Scales starts.
sealed class Expulse(BossModule module) : BossComponent(module)
{
    private ulong _target;
    private DateTime _expires;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && status.SourceID == Module.PrimaryActor.InstanceID && Module.PrimaryActor.CastInfo?.Action.ID != (uint)AID.RazorScales)
        {
            _target = actor.InstanceID;
            _expires = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Expulse)
        {
            _target = spell.MainTargetID;
            _expires = WorldState.FutureTime(3d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.RazorScales)
            _target = 0;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == actor.InstanceID && WorldState.CurrentTime < _expires)
            hints.Add("Bait Razor Scales away from others!");
    }
}

sealed class AmemetStates : StateMachineBuilder
{
    public AmemetStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RazorScales>()
            .ActivateOnEnter<Overbite>()
            .ActivateOnEnter<Expulse>()
            .ActivateOnEnter<PrimordialRoar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1334, SortOrder = 8)]
public sealed class Amemet(WorldState ws, Actor primary) : AnemosNM(ws, primary);
