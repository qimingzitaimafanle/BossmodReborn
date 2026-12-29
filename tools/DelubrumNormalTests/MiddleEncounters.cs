using BossMod;
using BossMod.Components;
using static Encounter;

static class MiddleEncounters
{
    public static void Guards()
    {
        var center = new WPos(244, -162);
        using var e = new Encounter(0x30BA, 9838, center, 2.8f);
        var soldier = e.Spawn(0x30BF, center);
        e.World.Execute(new ActorState.OpCombat(soldier.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active != null, "Non-knight pull not detected");
        var ward = e.Spawn(0x30BB, center);
        e.Cast(ward, 22518, 4f, center);
        var parry = e.Module.Components.OfType<DirectionalParry>().Single();
        Check(parry.ActorState(ward.InstanceID) != 0, "No ward parry preview");
        e.Stop(ward);
        Check(parry.ActorState(ward.InstanceID) == 0, "Interrupted parry lingered");
        e.Cast(ward, 22519, 4f, center);
        e.World.Execute(new ActorState.OpDead(ward.InstanceID, true));
        Check(parry.ActorState(ward.InstanceID) == 0, "Dead ward retained parry state");
        e.Stop(ward);

        var pawn = e.Spawn(0x30C0, new(234, -152));
        var fake = e.Spawn(0x30C0, new(254, -172));
        e.World.Execute(new ActorState.OpTether(pawn.InstanceID, new(30, soldier.InstanceID)));
        e.Move(pawn, new(254, -152));
        e.Advance(0.1f);
        Check(e.Areas().Single().Origin == pawn.Position && e.Hints().ForbiddenZones.Count == 0, "Avatar preview must track movement without forcing it");
        e.Hit(pawn, 23408, pawn);
        e.Cast(fake, 22535, 5f, fake.Position);
        e.Cast(pawn, 22534, 5f, pawn.Position);
        Check(e.Areas().Single().ActorID == pawn.InstanceID && e.Hints().ForbiddenZones.Count == 1, "Pawn Off fake or duplicate");
        e.Stop(pawn);
        e.Stop(fake);
        e.CheckClear();

        var bomb1 = e.Spawn(0x30BD, new(254, -152));
        var bomb2 = e.Spawn(0x30BD, new(222, -162));
        var big = e.Spawn(0x30BE, new(244, -183));
        var warrior = e.Spawn(0x30BC, center);
        e.Cast(warrior, 22524, 6f, center);
        Check(e.Areas().Length == 2 && e.Areas().All(a => a.Activation == e.World.FutureTime(11.5)), "Above Board clock");
        e.Hit(big, 23403, big);
        e.Hit(bomb1, 23402, bomb1);
        Check(e.Areas().Single().ActorID == bomb2.InstanceID, "First detonation removed a different bomb");
        e.Hit(bomb2, 23402, bomb2);
        e.Stop(warrior);
        e.CheckClear();

        var helper = e.Spawn(0x233C, center, type: ActorType.Helper);
        var relay = e.Spawn(0x30C2, new(257, -175));
        var end = e.Spawn(0x30C2, new(257, -149), rotation: -135f.Degrees());
        e.Spawn(0x30C2, new(244, -149), rotation: 90f.Degrees());
        e.Cast(helper, 22541, 5, relay.Position, groundTarget: true);
        var shots = e.Areas();
        Check(shots.Length == 3 && shots[1].ActorID == relay.InstanceID && shots[2].ActorID == end.InstanceID, "Turret chain");
        Check((shots[2].Activation - shots[0].Activation).TotalSeconds == 1.2, "Relay time");
        e.Stop(helper);
        e.CheckClear();
        e.Cast(helper, 22541, 5, relay.Position, groundTarget: true);
        e.Hit(helper, 22541, relay);
        e.Stop(helper);
        Check(e.Areas().Length == 2, "Premature removal of turret chain");
        e.Hit(relay, 22542, end);
        Check(e.Areas().Single().ActorID == end.InstanceID, "Relay order");
        e.Hit(end, 22543, end);
        e.CheckClear();
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active != null, "Knight death ended all guards");
        e.World.Execute(new ActorState.OpDead(warrior.InstanceID, true));
        e.World.Execute(new ActorState.OpDead(soldier.InstanceID, true));
        e.Advance(0.1f);
        Check(e.Active == null, "Last guard did not end phase");
    }

    public static void Phantom()
    {
        using var e = new Encounter(0x30AC, 9755, new(202, -374), 2.4f);
        e.Combat(true);
        var ring = e.Spawn(0x1EB0DF, new(196, -399), type: ActorType.EventObj);
        var lane = e.Spawn(0x1EB0DD, new(220, -399), type: ActorType.EventObj);
        var arena = e.Spawn(0x1EA1A1, e.Boss.Position, type: ActorType.EventObj);
        e.World.Execute(new ActorState.OpEventObjectAnimation(arena.InstanceID, 8, 16));
        e.World.Execute(new ActorState.OpEventObjectAnimation(ring.InstanceID, 1, 2));
        e.World.Execute(new ActorState.OpEventObjectAnimation(lane.InstanceID, 1, 2));
        Check(e.Areas().Length == 2 && e.Hints().ForbiddenZones.Count == 0, "Miasma preview");
        var a = e.Spawn(0x233C, new(196, -394), type: ActorType.Helper);
        var b = e.Spawn(0x233C, new(220, -394), type: ActorType.Helper);
        var start = new WPos(196, -389);
        e.Cast(a, 22441, 8, start, groundTarget: true);
        e.Cast(b, 22437, 12, b.Position);
        e.Advance(0.1f);
        Check(e.Areas().Length == 3 && e.Areas().All(x => x.Risky), "Marker duplicated cast");
        e.Stop(b);
        e.Stop(a);
        e.Advance(0.1f);
        e.CheckClear();
        for (var i = 0; i < 8; ++i)
        {
            var pos = start + new WDir(0, 6 * i);
            var aid = i == 0 ? 22441u : 22442u;
            e.Cast(a, aid, i == 0 ? 8 : 1, pos, groundTarget: true);
            e.Advance(0.1f);
            Check(e.Areas().Any(x => x.Origin.AlmostEqual(pos, 0.1f) && x.Color == Colors.Danger), "Missing imminent ring");
            e.Advance(i == 0 ? 7.4f : 0.4f);
            e.Hit(a, aid, a);
            e.Stop(a);
            e.Advance(1.1f);
        }
        e.CheckClear();
        e.Cast(a, 22442, 1, start, groundTarget: true);
        e.Advance(0.05f);
        Check(e.Areas().Length == 1, "Late join missed a ring or invented another wave");
        e.Stop(a);
        e.Advance(0.05f);
        e.CheckClear();
        var wraith = e.Spawn(0x30AD, new(202, -395));
        e.Cast(wraith, 22444, 6f, wraith.Position);
        var kb = e.Hints().ForbiddenZones.Single().shapeDistance;
        Check(kb.Contains(new(202, -370)) && !kb.Contains(new(202, -385)), "Wrong knockback preimage");
        e.Stop(wraith);
        e.CheckClear();
        e.End();
    }
}
