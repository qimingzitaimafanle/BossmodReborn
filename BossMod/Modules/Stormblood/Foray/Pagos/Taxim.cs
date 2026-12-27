namespace BossMod.Stormblood.Foray.Pagos.Taxim;

public enum OID : uint
{
    Boss = 0x23F0, // R3.8
    Thrall = 0x23E0 // R2.0
}

public enum AID : uint
{
    GlassPunch = 11912, // range 6+R, approximately 90 degrees, stun and knockback 10
    Catapult = 11913, // location
    ButterflyFloat = 11914, // single marked target
    RottingBandages = 11915 // Thrall->self
}

sealed class GlassPunch(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GlassPunch, new AOEShapeCone(9.8f, 45f.Degrees()));
sealed class GlassPunchKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.GlassPunch, 10f, shape: new AOEShapeCone(9.8f, 45f.Degrees()));
sealed class Catapult(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Catapult, 6f);

sealed class ButterflyFloat(BossModule module) : Components.SingleTargetCast(module, (uint)AID.ButterflyFloat, "Butterfly Float", AIHints.PredictedDamageType.None)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active && Casters[0].CastInfo?.TargetID == actor.InstanceID)
        {
            hints.Add("Butterfly Float on you!");
        }
    }
}

sealed class RottingBandages(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RottingBandages, new AOEShapeCone(6f, 30f.Degrees()));

sealed class TaximStates : PagosStates
{
    public TaximStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<GlassPunch>()
            .ActivateOnEnter<GlassPunchKnockback>()
            .ActivateOnEnter<Catapult>()
            .ActivateOnEnter<ButterflyFloat>()
            .ActivateOnEnter<RottingBandages>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1369, SortOrder = 2)]
public sealed class Taxim(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Thrall);
