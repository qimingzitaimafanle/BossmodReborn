namespace BossMod.Stormblood.Foray.Anemos.Bombadeel;

public enum OID : uint
{
    Boss = 0x2022
}

public enum AID : uint
{
    AutoAttack = 10855, // attack, single-target

    GrandToss = 10856, // 15y 120-degree cone
    GrandSpike = 10857, // Grand Spike, single-target
    HeavyToss = 10858, // 15y 120-degree cone, stun
    HeavyScrapline = 10859, // 11y circle after Heavy Toss
    Pandemic = 10860 // 6y circle
}

sealed class GrandToss(BossModule module) : FacingCleave(module, (uint)AID.GrandToss, HeavyToss.Cone)
{
    private Actor? _swingTarget;
    private Angle _swingDirection;
    private DateTime _expires;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
            return;
        base.OnEventCast(caster, spell);
        _swingTarget = spell.Action.ID == (uint)AID.AutoAttack ? WorldState.Actors.Find(spell.MainTargetID) : null;
        _swingDirection = spell.Rotation;
        _expires = WorldState.FutureTime(3d);
    }

    public override List<(Actor origin, Actor target, Angle angle)> OriginsAndTargets()
    {
        var origins = base.OriginsAndTargets();
        // On an aggro swap the toss can still follow the last swing while the model is turning.
        // Keep that aim for at most one auto-attack interval. Grand Spike uses the new target.
        if (origins.Count != 0 && _swingTarget is { IsDeadOrDestroyed: false } target && target != origins[0].target && WorldState.CurrentTime < _expires)
            origins[0] = (Module.PrimaryActor, target, _swingDirection);
        return origins;
    }
}

sealed class GrandSpike(BossModule module) : FollowUpHits(module, (uint)AID.GrandToss, (uint)AID.GrandSpike, 2.45d);
sealed class HeavyToss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeavyToss, Cone)
{
    public static readonly AOEShapeCone Cone = new(15f, 60f.Degrees());
}

sealed class HeavyScrapline(BossModule module) : FollowUpCircle(module, (uint)AID.HeavyToss, (uint)AID.HeavyScrapline, 11f, 2.45d);
sealed class Pandemic(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pandemic, 6f);

sealed class BombadeelStates : StateMachineBuilder
{
    public BombadeelStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GrandToss>()
            .ActivateOnEnter<GrandSpike>()
            .ActivateOnEnter<HeavyToss>()
            .ActivateOnEnter<HeavyScrapline>()
            .ActivateOnEnter<Pandemic>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1336, SortOrder = 10)]
public sealed class Bombadeel(WorldState ws, Actor primary) : AnemosNM(ws, primary);
