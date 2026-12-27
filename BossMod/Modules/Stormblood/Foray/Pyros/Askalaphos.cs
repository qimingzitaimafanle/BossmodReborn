namespace BossMod.Stormblood.Foray.Pyros.Askalaphos;

public enum OID : uint
{
    Boss = 0x248A,
    EarthFamiliar = 0x255F, // R2.2
    WaterFamiliar = 0x2560,
    WindFamiliar = 0x2568 // R1
}

public enum AID : uint
{
    Soporific = 13328, // Boss->self, 5.0s, sleep
    OnThePropertiesOfGravity = 13330, // Boss->player, 4.5s
    Ruffle = 13333, // WindFamiliar->self, 3.5s
    CheckOut = 13334, // Boss->self, 3.0s
    Earthstorm = 13335, // EarthFamiliar->self, 3.0s
    WaterIII = 13339, // WaterFamiliar->player, 3.0s, applies Dropsy
    OnThePropertiesOfDarkness = 13340 // Boss->player, 3.0s
}

sealed class Soporific(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Soporific, 6f);
sealed class OnThePropertiesOfGravity(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.OnThePropertiesOfGravity, 6f);
sealed class Ruffle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ruffle, new AOEShapeRect(41f, 2.5f));
sealed class CheckOut(BossModule module) : Components.CastHint(module, (uint)AID.CheckOut, "Familiars spawning");
sealed class Earthstorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Earthstorm, new AOEShapeRect(16.2f, 4f));
sealed class WaterIII(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.WaterIII, 8f);
sealed class OnThePropertiesOfDarkness(BossModule module) : Components.SingleTargetCast(module, (uint)AID.OnThePropertiesOfDarkness);
sealed class Familiars(BossModule module) : PyrosAdds(module, [(uint)OID.EarthFamiliar, (uint)OID.WaterFamiliar]);

sealed class AskalaphosStates : StateMachineBuilder
{
    public AskalaphosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Soporific>()
            .ActivateOnEnter<OnThePropertiesOfGravity>()
            .ActivateOnEnter<Ruffle>()
            .ActivateOnEnter<CheckOut>()
            .ActivateOnEnter<Earthstorm>()
            .ActivateOnEnter<WaterIII>()
            .ActivateOnEnter<OnThePropertiesOfDarkness>()
            .ActivateOnEnter<Familiars>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1392, SortOrder = 5)]
public sealed class Askalaphos(WorldState ws, Actor primary) : PyrosNM(ws, primary);
