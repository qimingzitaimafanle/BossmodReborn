namespace BossMod.Stormblood.Foray.Anemos.WhiteRider;

public enum OID : uint
{
    Boss = 0x2195,
    DeathSprite = 0x219C
}

public enum AID : uint
{
    AutoAttack = 10766,
    Valfodr = 10762, // Boss->location, 5.0s cast, width 6 charge
    ValfodrRepeat = 10763, // Boss->location, 3.0s cast, width 6 charge
    HallOfSorrow = 10764, // Boss->location, no cast, range 8 circle
    VoidCall = 10765, // Boss->self, 3.0s cast, summons death sprites
    DarkII = 10767, // DeathSprite->self, 5.0s cast, range 50+R 60-degree cone
    Sacrifice = 10768, // DeathSprite->Boss, 8.0s cast, grants stacking Haste+
    Ruin = 10771, // DeathSprite->player, no cast, single-target
    Geirrothr = 10775 // Boss->self, no cast, range 6+R cone, angle unknown
}

sealed class Valfodr(BossModule module) : Components.SimpleChargeAOEGroups(module, [(uint)AID.Valfodr, (uint)AID.ValfodrRepeat], 3f);
sealed class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCall, "Adds spawning soon!", true);
sealed class DarkII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkII, new AOEShapeCone(51.6f, 30f.Degrees()));
sealed class Sacrifice(BossModule module) : Components.CastHint(module, (uint)AID.Sacrifice, "Kill the death sprites before they grant Haste!", true);

// Three instant hits roughly 3s apart. The ground target is only known at impact.
sealed class HallOfSorrow(BossModule module) : BossComponent(module)
{
    private DateTime _nextHitDeadline;
    private int _hits;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HallOfSorrow)
        {
            _hits = WorldState.CurrentTime > _nextHitDeadline ? 1 : _hits + 1;
            _nextHitDeadline = WorldState.FutureTime(3.5d);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_hits is 1 or 2 && WorldState.CurrentTime < _nextHitDeadline)
            hints.Add("Hall of Sorrow repeats!");
    }
}

sealed class WhiteRiderStates : StateMachineBuilder
{
    public WhiteRiderStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Valfodr>()
            .ActivateOnEnter<HallOfSorrow>()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<DarkII>()
            .ActivateOnEnter<Sacrifice>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1343, SortOrder = 13)]
public sealed class WhiteRider(WorldState ws, Actor primary) : AnemosNM(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(Enemies((uint)OID.DeathSprite));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        hints.PrioritizeTargetsByOID((uint)OID.DeathSprite, 2);
    }
}
