using BossMod;
using BossMod.Stormblood.Foray.Hydatos.Tristitia;
using static Encounter;

static class TristitiaTests
{
    public static void Run()
    {
        CheckTransition();
        using var e = new Encounter(0x2740, 8066, 1422, 6);
        var boss = e.Boss;
        e.Fate(1414);
        e.Combat(true);
        Check(e.Active == null, "Remote Tristitia overrode another FATE");

        // Enter with a partial cast and an existing reflect buff.
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(199, 100, e.World.FutureTime(45), boss.InstanceID)));
        e.Cast(boss, (uint)AID.TornadoII1, 2);
        e.Fate(1422);
        Check(e.Module is Tristitia && e.Module.Info is { NameID: 1422, GroupID: 639 }, "Wrong Tristitia module");
        Check(e.Hints(boss).FindEnemy(boss) is { Spikes: true, ShouldBeDispelled: true }, "Missing Shock Spikes on entry");
        Check(e.Hints(boss, AIHints.Enemy.PriorityForbidden).FindEnemy(boss)?.Priority == AIHints.Enemy.PriorityForbidden,
            "Tristitia ignored forbidden priority");
        e.CheckArea(boss, 2, [new(5.1f, 0), new(39.9f, 0)], [new(4.9f, 0), new(40.1f, 0)]);
        Finish(e, AID.TornadoII1);
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        Check(e.Hints(boss).FindEnemy(boss) is { Spikes: false, ShouldBeDispelled: false }, "Shock Spikes outlasted dispel");
        e.Hit(boss, (uint)AID.AutoAttack2, e.Player);
        e.CheckClear();

        e.Cast(boss, (uint)AID.WatergaIII, 3, new(15, 0), groundTarget: true);
        e.CheckArea(boss, 3, [new(15, 7.9f)], [default, new(15, 8.1f)]);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.SpineLash2, 3);
        e.CheckArea(boss, 3, [new(0, 10.9f), new(4, 4.1f)], [new(0, 11.1f), new(4, 3.9f), new(0, -1)]);
        e.Stop(boss);
        CheckDualcast(e);
        CheckMeteor(e);

        e.Cast(boss, (uint)AID.ShockSpikes, 5);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && !e.Hints(boss).FindEnemy(boss)!.Spikes,
            "Shock Spikes should be announced before it takes effect");
        var active = e.Module;
        e.World.Execute(new ActorState.OpDead(boss.InstanceID, true));
        e.Stop(boss);
        e.Advance(0.1f);
        Check(e.Active == null && active.Components.Count == 0, "Death during Shock Spikes left a live module");
        Console.WriteLine("Tristitia checks passed");
    }

    static void Finish(Encounter e, AID id)
    {
        e.Hit(e.Boss, (uint)id, e.Boss);
        e.Stop(e.Boss);
    }

    static void CheckTransition()
    {
        using var e = new Encounter(0x2741, 0, 1422, 4);
        var boss = e.Spawn(0x2740, 6, 8066, 1422);
        e.World.Execute(new ActorState.OpTargetable(boss.InstanceID, false));
        e.Fate(1422);
        e.Combat(true);
        Check(e.Module is Phuabo, "Missing Phuabo phase");
        e.Cast(e.Boss, (uint)AID.SpineLash1, 3);
        e.CheckArea(e.Boss, 3, [new(0, 8.9f)], [new(0, 9.1f), new(0, -1)]);
        e.World.Execute(new ActorState.OpTargetable(boss.InstanceID, true));
        e.World.Execute(new ActorState.OpCombat(boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Module is Tristitia, "Phuabo did not yield to Tristitia");
        e.CheckClear();
    }

    static void CheckDualcast(Encounter e)
    {
        var boss = e.Boss;
        e.Cast(boss, (uint)AID.Dualcast, 2);
        e.Stop(boss);
        e.Cast(boss, (uint)AID.AerogaIV1, 3.5f);
        e.CheckArea(boss, 3.5f, [new(9.9f, 0)], [new(10.1f, 0)]);
        Finish(e, AID.AerogaIV1);
        e.CheckClear();

        e.Cast(boss, (uint)AID.Dualcast, 2);
        Finish(e, AID.Dualcast);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(1798, 0, default, boss.InstanceID)));
        e.Cast(boss, (uint)AID.TornadoII1, 5);
        e.Fate(0);
        Check(e.Active == null, "Leaving the support FATE retained Tristitia");
        e.Fate(1422);
        var pair = e.Areas();
        Check(pair.Length == 2 && pair[0].Risky && !pair[1].Risky && !pair[0].Check(default) && pair[1].Check(default) &&
            !e.Hints().ForbiddenZones.Single().shapeDistance.Contains(default), "Dualcast entry lost the safe center");
        Check(pair[1].Activation == pair[0].Activation.AddSeconds(3.1), "Wrong initial follow-up timing");
        e.Advance(4.6f);
        Finish(e, AID.TornadoII1);
        e.CheckArea(boss, 3.6f, [default, new(0, 9.9f)], [new(0, 10.1f)]);
        e.Advance(3.1f);
        e.Hit(boss, (uint)AID.AerogaIV2, boss);
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));

        // The reverse order is supported even if the follow-up packet is lost.
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(1798, 0, default, boss.InstanceID)));
        e.Cast(boss, (uint)AID.AerogaIV1, 3.5f);
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Single().shapeDistance.Contains(default), "Wrong reverse order");
        e.Advance(3);
        Finish(e, AID.AerogaIV1);
        e.CheckArea(boss, 3.6f, [new(6, 0)], [default, new(41, 0)]);
        e.Advance(5);
        e.CheckClear();
        e.Cast(boss, (uint)AID.TornadoII1, 5);
        e.Stop(boss);
        e.CheckClear();
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
    }

    static void CheckMeteor(Encounter e)
    {
        var boss = e.Boss;
        var other = e.Spawn(0, 0.5f, type: ActorType.Player);
        e.World.Execute(new PartyState.OpModify(1, new(2, other.InstanceID, false)));
        e.Cast(boss, (uint)AID.MightyStrikes, 3);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 1 && !e.Hints(boss).FindEnemy(boss)!.ShouldBeDispelled,
            "Mighty Strikes dispel timing");
        Finish(e, AID.MightyStrikes);
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, new(1797, 0, default, boss.InstanceID)));
        Check(e.Hints(boss).FindEnemy(boss) is { Spikes: false, ShouldBeDispelled: true }, "Wrong Mighty Strikes flags");
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(40.1f, 0).ToVec4()));
        e.Cast(boss, (uint)AID.Meteor, 5);
        var h = e.Hints();
        var hit = h.PredictedDamage.Single();
        Check(hit.Players[0] && !hit.Players[1] && hit.Activation == e.World.FutureTime(4.5) &&
            h.ForbiddenZones.Count == 0 && e.Module.CalculateGlobalHints(e.Player).Count == 1, "Wrong Meteor range or mitigation");
        e.World.Execute(new ActorState.OpStatus(boss.InstanceID, 0, default));
        e.World.Execute(new ActorState.OpMove(other.InstanceID, new WPos(39.9f, 0).ToVec4()));
        h = e.Hints(boss);
        Check(!h.FindEnemy(boss)!.ShouldBeDispelled && h.PredictedDamage.Single().Players[1], "Dispel removed Meteor damage");
        Finish(e, AID.Meteor);
        e.CheckClear();
    }
}
