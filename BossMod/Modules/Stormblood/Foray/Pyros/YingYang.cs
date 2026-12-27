namespace BossMod.Stormblood.Foray.Pyros.YingYang;

public enum OID : uint
{
    Boss = 0x2493, // R3
    PyrosHecteyes = 0x2509 // R1.2, non-FATE
}

public enum AID : uint
{
    SadisticAttackRight = 13322, // 4.0s, right head awake
    SadisticAttackLeft = 13323, // 4.0s, left head awake
    RaveningShadowOut = 13324, // 6.0s
    RaveningShadowIn = 13325, // 6.0s
    Bloodburst = 13349, // 4.0s
    Dark = 13350, // 3.0s, ground target
    DarkRepeat = 13351, // 3.0s, new ground target each time
    DeathRay = 14017, // PyrosHecteyes->player, 10.0s, interrupted in the observed cast
    HexEye = 14018 // PyrosHecteyes->self, 3.0s, 5+R, paralysis
}

public enum SID : uint
{
    SleepingDark = 1682, // Ying asleep
    SleepingLight = 1683 // Yang asleep
}

// The cast rotation already includes the +/-75 degree offset. The damage event uses the boss facing.
// Neither attack has an omen. Stationary players were hit at 104.3 degrees and safe at 108.1 degrees.
sealed class SadisticAttack(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SadisticAttackRight, (uint)AID.SadisticAttackLeft], new AOEShapeCone(33f, 105f.Degrees()));
sealed class RaveningShadowOut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RaveningShadowOut, 15f);
// The inner edge isn't in the sheet. Stationary players were safe at 7.36y and hit at 8.10y.
sealed class RaveningShadowIn(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RaveningShadowIn, new AOEShapeDonut(7f, 30f));
sealed class Bloodburst(BossModule module) : Components.RaidwideCast(module, (uint)AID.Bloodburst);
sealed class Dark(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Dark, (uint)AID.DarkRepeat], 5f);

sealed class HexEye(BossModule module) : TriggerAOE(module, (uint)OID.PyrosHecteyes, (uint)AID.HexEye, new AOEShapeCircle(6.2f))
{
    public override void OnActorDeath(Actor actor)
    {
        if (actor.OID == (uint)OID.PyrosHecteyes && actor.CastInfo is { } spell)
        {
            OnCastFinished(actor, spell);
        }
    }
}

sealed class Hecteyes(BossModule module) : AvoidPulls(module, (uint)OID.PyrosHecteyes, "Pyros hecteyes")
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        foreach (var eye in Module.Enemies((uint)OID.PyrosHecteyes))
        {
            if (eye.FateID == 0 && !eye.IsDeadOrDestroyed && eye.CastInfo is { Action.ID: (uint)AID.DeathRay, EventHappened: false } ray && ray.TargetID == actor.InstanceID)
            {
                hints.Add("Death Ray on you!");
                break;
            }
        }
    }
}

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
            .ActivateOnEnter<SleepingHead>()
            .ActivateOnEnter<HexEye>()
            .ActivateOnEnter<Hecteyes>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1402, SortOrder = 16)]
public sealed class YingYang(WorldState ws, Actor primary) : PyrosNM(ws, primary);
