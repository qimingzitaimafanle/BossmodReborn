namespace BossMod.Shadowbringers.Foray.Skirmish;

// Several engagements consist of separate packs. Pick one live anchor for the
// entire FATE, including when the player arrives after the first pack has died.
public abstract class BozjaSkirmish(WorldState ws, Actor primary, uint zone, uint fate, WPos center, uint[] anchors, uint preferredTarget = 0)
    : BossModule(ws, primary, center, new ArenaBoundsCircle(50f, AllowObstacleMap: true, AllowDrawing3DArenaBounds: false))
{
    private bool Engaged(Actor actor) => actor.FateID == fate && actor.InCombat && actor.IsTargetable && !actor.IsAlly && !actor.IsDeadOrDestroyed;

    protected virtual bool CanAnchor(Actor actor) => Engaged(actor);

    private bool InEncounter(float radius)
    {
        var current = WorldState.Client.ActiveFate.ID;
        if (WorldState.CurrentCFCID != zone || current != 0 && current != fate
            || PrimaryActor.FateID != fate || PrimaryActor.IsAlly
            || Raid.Player()?.Position.InCircle(Center, radius) != true)
            return false;

        // The manager loads just one instance per OID. A different member of
        // that pack can enter combat first, so select by type.
        foreach (var oid in anchors)
            foreach (var actor in Enemies(oid))
                if (CanAnchor(actor))
                    return oid == PrimaryActor.OID;
        return false;
    }

    public override Actor? GetDefaultTarget(int slot)
    {
        if (Engaged(PrimaryActor))
            return PrimaryActor;
        foreach (var actor in Enemies(PrimaryActor.OID))
            if (Engaged(actor))
                return actor;
        return null;
    }

    protected override bool CheckPull() => InEncounter(50f);
    public override bool CheckReset() => !InEncounter(60f);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // A public engagement may already be fighting another party. Do not
        // promote idle packs, targets outside level sync or protected actors.
        if (WorldState.Client.ActiveFate.ID != fate)
            return;
        foreach (var enemy in hints.PotentialTargets)
            if ((enemy.Priority is 0 or AIHints.Enemy.PriorityUndesirable) && Engaged(enemy.Actor) && Array.IndexOf(anchors, enemy.Actor.OID) >= 0)
                enemy.Priority = enemy.Actor.OID == preferredTarget ? 2 : 1;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var oid in anchors)
            foreach (var enemy in Enemies(oid))
                if (Engaged(enemy))
                    Arena.Actor(enemy);
    }
}

// The manager can retain a dead representative for several seconds while
// its pack is still fighting. Let CheckReset end this phase when the pack
// disengages instead of ending it at the first individual death.
abstract class BozjaSkirmishStates(BossModule module) : StateMachineBuilder(module)
{
    protected Phase SkirmishPhase()
    {
        var phase = SimplePhase(0, id => SimpleState(id, 10000f, "Skirmish"), "Skirmish");
        if (Module.Info is { GroupID: 778, NameID: >= 1733 and <= 1742 })
            phase.WithNorthernPatrols();
        else if (Module.Info is { GroupID: 735 })
            phase.WithSouthernPatrols();
        return phase;
    }
}

// The same spell can be cast in a nearby skirmish. Keep cast geometry and
// cleanup keyed to its actual source, including simultaneous identical casts.
abstract class SkirmishAOE(BossModule module, uint aid, AOEShape shape) : Components.SimpleAOEs(module, aid, shape)
{
    protected virtual bool Accept(Actor caster, ActorCastInfo spell) => caster.FateID == Module.PrimaryActor.FateID;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && !spell.EventHappened && !caster.IsAlly && Accept(caster, spell))
            base.OnCastStarted(caster, spell);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
            Remove(caster.InstanceID);
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor.InstanceID);

    private void Remove(ulong id)
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (Casters[i].ActorID == id)
                Casters.RemoveAt(i);
    }

    public override void Update()
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (WorldState.CurrentTime > Casters[i].Activation.AddSeconds(0.6)
                || WorldState.Actors.Find(Casters[i].ActorID) is not { IsDeadOrDestroyed: false })
                Casters.RemoveAt(i);
    }
}

// Air raids use unassigned helpers and continue during local engagements.
abstract class AirRaid(BossModule module, uint aid, float radius) : SkirmishAOE(module, aid, new AOEShapeCircle(radius))
{
    protected override bool Accept(Actor caster, ActorCastInfo spell) => caster is { OID: 0x233C, FateID: 0 }
        && spell.LocXZ.InCircle(Module.Center, Module.Bounds.Radius + radius);
}

sealed class AirRaidLarge(BossModule module) : AirRaid(module, 24703, 10f);
sealed class AirRaidSmall(BossModule module) : AirRaid(module, 24704, 4f);
sealed class AirRaidMedium(BossModule module) : AirRaid(module, 24705, 6f);

// Active encounters replace the normal open-world hazard detector. Roaming
// mobs can keep fighting inside a skirmish without belonging to its FATE.
abstract class PatrolAOE(BossModule module, uint oid, uint aid, AOEShape shape, float reach) : SkirmishAOE(module, aid, shape)
{
    protected override bool Accept(Actor caster, ActorCastInfo spell) => caster.OID == oid && caster.FateID == 0
        && spell.LocXZ.InCircle(Module.Center, Module.Bounds.Radius + reach);
}

sealed class PatrolNeedles(BossModule module) : PatrolAOE(module, 0x329E, 24436, new AOEShapeCircle(8f), 8f);
sealed class PatrolGroundBlast(BossModule module) : PatrolAOE(module, 0x32A1, 24553, new AOEShapeCircle(8f), 8f);
sealed class PatrolHeadbutt(BossModule module) : PatrolAOE(module, 0x329C, 24434, new AOEShapeRect(4f, 1.5f), 5f);
sealed class PatrolFlame(BossModule module) : PatrolAOE(module, 0x32A0, 24437, new AOEShapeCone(7f, 45f.Degrees()), 7f);
sealed class PatrolSmash(BossModule module) : PatrolAOE(module, 0x32A4, 24439, new AOEShapeRect(5f, 1.5f), 6f);
sealed class PatrolStomp(BossModule module) : PatrolAOE(module, 0x329A, 24432, new AOEShapeCircle(6f), 6f);

sealed class PatrolHand(BossModule module) : PatrolAOE(module, 0x2E1C, 21241, new AOEShapeCone(8f, 60f.Degrees()), 8f);
sealed class PatrolCannonShot(BossModule module) : PatrolAOE(module, 0x2E19, 21243, new AOEShapeCircle(12f), 12f);
sealed class PatrolNapalm(BossModule module) : PatrolAOE(module, 0x2E3F, 21246, new AOEShapeCircle(5f), 5f);
sealed class PatrolDeathSpin(BossModule module) : PatrolAOE(module, 0x2E4E, 21247, new AOEShapeCircle(8f), 8f);
sealed class PatrolDark(BossModule module) : PatrolAOE(module, 0x2E28, 21167, new AOEShapeCircle(5f), 5f);

static class SkirmishPatrols
{
    public static StateMachineBuilder.Phase WithNorthernPatrols(this StateMachineBuilder.Phase phase) => phase
        .ActivateOnEnter<PatrolNeedles>()
        .ActivateOnEnter<PatrolGroundBlast>()
        .ActivateOnEnter<PatrolHeadbutt>()
        .ActivateOnEnter<PatrolFlame>()
        .ActivateOnEnter<PatrolSmash>()
        .ActivateOnEnter<PatrolStomp>();

    public static StateMachineBuilder.Phase WithSouthernPatrols(this StateMachineBuilder.Phase phase) => phase
        .ActivateOnEnter<PatrolHand>()
        .ActivateOnEnter<PatrolCannonShot>()
        .ActivateOnEnter<PatrolNapalm>()
        .ActivateOnEnter<PatrolDeathSpin>()
        .ActivateOnEnter<PatrolDark>();
}
