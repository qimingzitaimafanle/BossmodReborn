namespace BossMod.Stormblood.Foray.Anemos.EmperorOfAnemos;

public enum OID : uint
{
    Boss = 0x2126
}

public enum AID : uint
{
    AutoAttack = 10875,

    CursedSphere = 10774, // Cursed Sphere, 3y circle
    Venom = 10841, // 11.8y 120° cone
    Incubus = 10842 // 6y circle
}

sealed class Venom(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Venom, new AOEShapeCone(11.8f, 60f.Degrees()));
sealed class Incubus(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Incubus, 6f);

// Cursed Sphere follows Venom, but the target is only confirmed at impact.
sealed class CursedSphere(BossModule module) : BossComponent(module)
{
    private DateTime _next;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Venom)
            _next = WorldState.FutureTime(8.25d);
        else if (spell.Action.ID == (uint)AID.CursedSphere)
            _next = default;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_next >= WorldState.FutureTime(-0.5d) && _next <= WorldState.FutureTime(3d))
            hints.Add("Spread out for Cursed Sphere!");
    }
}

sealed class EmperorOfAnemosStates : StateMachineBuilder
{
    public EmperorOfAnemosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Venom>()
            .ActivateOnEnter<CursedSphere>()
            .ActivateOnEnter<Incubus>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1328, SortOrder = 4)]
public sealed class EmperorOfAnemos(WorldState ws, Actor primary) : AnemosNM(ws, primary);
