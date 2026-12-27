namespace BossMod.Stormblood.Foray.Pyros.YingYang;

public enum OID : uint
{
    Boss = 0x2493 // R3
}

public enum AID : uint
{
    SadisticAttackRight = 13322, // 4.0s, right head awake
    SadisticAttackLeft = 13323, // 4.0s, left head awake
    RaveningShadowOut = 13324, // 6.0s
    RaveningShadowIn = 13325, // 6.0s
    Bloodburst = 13349, // 4.0s
    Dark = 13350, // 3.0s, ground target
    DarkRepeat = 13351 // 3.0s, new ground target each time
}

public enum SID : uint
{
    SleepingDark = 1682, // Ying asleep
    SleepingLight = 1683 // Yang asleep
}

// The cast rotation already includes the +/-75 degree offset. The damage event uses the boss facing.
// The angle is approximate (hits up to 96 degrees from the cast direction). Neither attack has an omen.
sealed class SadisticAttack(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SadisticAttackRight, (uint)AID.SadisticAttackLeft], new AOEShapeCone(33f, 105f.Degrees()));
sealed class RaveningShadowOut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RaveningShadowOut, 15f);
// The inner edge isn't in the sheet. Use the hitbox as a conservative safe area.
sealed class RaveningShadowIn(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RaveningShadowIn, new AOEShapeDonut(3f, 30f));
sealed class Bloodburst(BossModule module) : Components.RaidwideCast(module, (uint)AID.Bloodburst);
sealed class Dark(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Dark, (uint)AID.DarkRepeat], 5f);

sealed class SleepingHead(BossModule module) : BossComponent(module)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var boss = Module.PrimaryActor;
        if (boss.FindStatus(SID.SleepingDark) != null)
        {
            hints.Add("Ying asleep (boss's left) - in for Ravening Shadow");
        }
        else if (boss.FindStatus(SID.SleepingLight) != null)
        {
            hints.Add("Yang asleep (boss's right) - out for Ravening Shadow");
        }
    }
}

sealed class YingYangStates : StateMachineBuilder
{
    public YingYangStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SadisticAttack>()
            .ActivateOnEnter<RaveningShadowOut>()
            .ActivateOnEnter<RaveningShadowIn>()
            .ActivateOnEnter<Bloodburst>()
            .ActivateOnEnter<Dark>()
            .ActivateOnEnter<SleepingHead>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1402, SortOrder = 16)]
public sealed class YingYang(WorldState ws, Actor primary) : PyrosNM(ws, primary);
