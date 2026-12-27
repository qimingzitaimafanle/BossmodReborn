namespace BossMod.Stormblood.Foray.Anemos.Number;

public enum OID : uint
{
    Boss = 0x217E,
    VoidCrack1 = 0x217F,
    VoidCrack2 = 0x21ED,
    VoidCrack3 = 0x21EE,
    VoidGarm = 0x21EC
}

public enum AID : uint
{
    AutoAttack = 10963, // attack, single-target

    BigHug = 10960, // Big Hug, single-target
    VoidCallBoss = 10958, // Void Call, 5.0s base cast, single-target
    VoidCallAdds = 10959 // Void Call, 20.0s base cast, single-target
}

sealed class VoidCallBoss(BossModule module) : Components.CastHint(module, (uint)AID.VoidCallBoss, "Adds spawning soon!", true);
sealed class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCallAdds, "Kill the Void Cracks!", true);
sealed class VoidCracks(BossModule module) : Components.AddsMulti(module, [(uint)OID.VoidCrack1, (uint)OID.VoidCrack2, (uint)OID.VoidCrack3, (uint)OID.VoidGarm]);

sealed class NumberStates : StateMachineBuilder
{
    public NumberStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidCallBoss>()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<VoidCracks>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1347, SortOrder = 6)]
public sealed class Number(WorldState ws, Actor primary) : AnemosNM(ws, primary)
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (FindComponent<VoidCracks>() is { } adds)
            hints.PrioritizeTargetsByOID(adds.OIDs, 2);
    }
}
