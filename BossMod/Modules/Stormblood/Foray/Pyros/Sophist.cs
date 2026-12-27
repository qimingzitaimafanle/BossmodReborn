namespace BossMod.Stormblood.Foray.Pyros.Sophist;

public enum OID : uint
{
    Boss = 0x2489, // R3
    Audience = 0x2595 // R2.4
}

public enum AID : uint
{
    RipperClaw = 13727, // Boss->self, 3.0s
    BoneShaker = 13728, // Boss->self, 4.0s
    HeadDown = 13729, // Audience->self, 3.0s
    OilBreath = 13730, // Audience->self, 3.0s
    Fireball = 13731, // Audience->location, 3.0s
    WisdomOfTheAncients = 13734, // Boss->self, 3.0s
    TailSmash = 13735, // Boss->self, 3.0s
    VoidCall = 14370 // Boss->self, 3.0s
}

// No omen. Observed hits near 42 degrees from the cast vector and misses at 52 degrees.
sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(8f, 45f.Degrees()));
sealed class BoneShaker(BossModule module) : Components.RaidwideCast(module, (uint)AID.BoneShaker);
sealed class HeadDown(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeadDown, new AOEShapeRect(22.4f, 3f));
sealed class OilBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OilBreath, new AOEShapeCone(10.4f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);
sealed class WisdomOfTheAncients(BossModule module) : Components.CastHint(module, (uint)AID.WisdomOfTheAncients, "Damage up");
sealed class TailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSmash, new AOEShapeCone(15f, 45f.Degrees()));
sealed class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCall, "Adds spawning");
sealed class Audience(BossModule module) : PyrosAdds(module, [(uint)OID.Audience]);

sealed class SophistStates : PyrosAddStates
{
    public SophistStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<BoneShaker>()
            .ActivateOnEnter<HeadDown>()
            .ActivateOnEnter<OilBreath>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<WisdomOfTheAncients>()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<Audience>();

        LingeringCasts(3f)
            .ActivateOnEnter<HeadDown>()
            .ActivateOnEnter<OilBreath>()
            .ActivateOnEnter<Fireball>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1390, SortOrder = 3)]
public sealed class Sophist(WorldState ws, Actor primary) : PyrosNM(ws, primary);
