namespace BossMod.Stormblood.Foray.Anemos.Caym;

public enum OID : uint
{
    Boss = 0x2021
}

public enum AID : uint
{
    AutoAttack = 10849, // attack, single-target

    Prey = 10851,
    DoubleHexEye = 10852, // Double Hex Eye, 5.0s base cast, 40y circle
    KnowingGleam = 10853, // Knowing Gleam, 6y circle
    SanguineSlash = 10854 // Sanguine Slash, single-target
}

sealed class DoubleHexEye(BossModule module) : Components.CastGaze(module, (uint)AID.DoubleHexEye, range: 40f);
sealed class SanguineSlash(BossModule module) : FollowUpHits(module, (uint)AID.KnowingGleam, (uint)AID.SanguineSlash, 2.9d);

// The opening Slash precedes a ground hit. The Slash immediately after Gleam is a separate follow-up.
sealed class KnowingGleam(BossModule module) : Components.CastCounter(module, (uint)AID.KnowingGleam)
{
    private DateTime _deadline;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.SanguineSlash && NumCasts == 0)
            _deadline = WorldState.FutureTime(4.6d);
        else if (spell.Action.ID == WatchedAction)
            _deadline = default;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (WorldState.CurrentTime < _deadline)
            hints.Add("Spread out for Knowing Gleam!");
    }
}

sealed class CaymStates : StateMachineBuilder
{
    public CaymStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DoubleHexEye>()
            .ActivateOnEnter<SanguineSlash>()
            .ActivateOnEnter<KnowingGleam>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1335, SortOrder = 9)]
public sealed class Caym(WorldState ws, Actor primary) : AnemosNM(ws, primary);
