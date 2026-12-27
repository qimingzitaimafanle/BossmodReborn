namespace BossMod.Stormblood.Foray.Pyros;

public abstract class PyrosNM(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    // Once the boss dies, any remaining phase ends on its own cast completion or timeout.
    public override bool CheckReset() => StateMachine.ActivePhaseIndex == 0 && base.CheckReset();

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        // Keep the normal level sync, elevation and out-of-combat filters for nearby enemies.
        if (hints.FindEnemy(PrimaryActor) is { Priority: 0 } boss)
        {
            boss.Priority = 1;
        }
    }
}

// Only opt in encounters with confirmed casts that outlive their boss. Entering a phase
// replays current casts with their remaining time. New casts may overlap the last one.
abstract class PyrosAddStates(BossModule module) : StateMachineBuilder(module)
{
    protected Phase LingeringCasts(float duration)
    {
        var phase = SimplePhase(1u, id => SimpleState(id, duration, "Pending casts"), "Lingering casts");
        phase.Raw.Update = () =>
        {
            if (Module.StateMachine.TimeSincePhaseEnter >= duration + 0.5f)
            {
                return true;
            }
            var pending = false;
            var cutoff = Module.WorldState.FutureTime(-0.5d);
            foreach (var component in Module.Components)
            {
                if (component is Components.SimpleAOEs aoes)
                {
                    var casts = aoes.Casters;
                    for (var i = casts.Count - 1; i >= 0; --i)
                    {
                        var aoe = casts[i];
                        if (aoe.Activation < cutoff || Module.WorldState.Actors.Find(aoe.ActorID) is not { IsDead: false, CastInfo.EventHappened: false })
                        {
                            casts.RemoveAt(i);
                        }
                    }
                    pending |= casts.Count > 0;
                }
            }
            return !pending;
        };
        return phase;
    }
}

// Generic cast detection is suspended while the NM module is active.
abstract class TriggerAOE(BossModule module, uint oid, uint aid, AOEShape shape) : Components.SimpleAOEs(module, aid, shape)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == oid && caster.FateID == 0 && !caster.IsDeadOrDestroyed && !spell.EventHappened)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

abstract class AvoidPulls(BossModule module, uint oid, string enemies) : BossComponent(module)
{
    // Reprisal and the paladin's point-blank attacks reach 5y from the player to the enemy hitbox.
    private const float SplashRange = 5f;

    private bool FightingHere(Actor actor) => actor.InCombat && !actor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Module.Info?.NameID;
    private static bool Nearby(Actor mob, Actor actor) => mob.FateID == 0 && mob.IsTargetable && !mob.IsAlly && !mob.IsDeadOrDestroyed
        && !mob.PendingDead && Math.Abs(mob.PosRot.Y - actor.PosRot.Y) <= 12f && mob.Position.InCircle(actor.Position, 20f);

    // An enemy already fighting another group can still be clipped by our attacks.
    private bool Unengaged(Actor mob) => !mob.AggroPlayer && Raid.FindSlot(mob.TargetID) < 0;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!FightingHere(actor))
        {
            return;
        }

        var dodging = hints.ForbiddenZones.Exists(z => z.shapeDistance.Contains(actor.Position));
        foreach (var mob in Module.Enemies(oid))
        {
            if (Nearby(mob, actor) && Unengaged(mob))
            {
                // Prefer clear landing spots without removing any escape route. Use a snapshot for async pathfinding.
                hints.GoalZones.Add(AIHints.GoalSingleTarget(mob.Position, SplashRange + mob.HitboxRadius, -0.5f));
                if (dodging)
                {
                    // The first aggro flags were observed around 10y. This is only a tie-breaker.
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(mob.Position, 10f, -0.1f));
                }
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!FightingHere(actor))
        {
            return;
        }

        var attacking = 0;
        var splash = false;
        foreach (var mob in Module.Enemies(oid))
        {
            if (Nearby(mob, actor))
            {
                if (mob.InCombat && mob.TargetID == actor.InstanceID)
                {
                    ++attacking;
                }
                else if (Unengaged(mob) && AIHints.TargetInAOECircle(mob, actor.Position, SplashRange))
                {
                    splash = true;
                }
            }
        }
        if (splash)
        {
            hints.Add($"Avoid hitting nearby {enemies} with AOEs!");
        }
        if (attacking > 0)
        {
            hints.Add($"{enemies} targeting you: {attacking} - mitigate!");
        }
    }
}

abstract class PyrosAdds(BossModule module, uint[] oids) : Components.AddsMulti(module, oids)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var enemy in hints.PotentialTargets)
        {
            if (enemy.Priority is >= 0 and < 2 && Array.IndexOf(OIDs, enemy.Actor.OID) >= 0)
            {
                enemy.Priority = 2;
            }
        }
    }
}

// The open world has no arena wall. Only reject starts in the knockback's range
// whose projected landings intersect a hazard.
abstract class KnockbackIntoCircles(BossModule module, uint aid, float distance, float range, float radius)
    : Components.SimpleKnockbacks(module, aid, distance, shape: new AOEShapeCircle(range))
{
    private readonly List<WPos> _centers = [];
    protected abstract void CollectHazards(List<WPos> centers);

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        _centers.Clear();
        CollectHazards(_centers);
        foreach (var center in _centers)
        {
            if (pos.InCircle(center, radius))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0 || IsImmune(slot, Casters[0].Activation))
        {
            return;
        }
        _centers.Clear();
        CollectHazards(_centers);
        if (_centers.Count != 0)
        {
            var kb = Casters[0];
            var unsafeLanding = new SDKnockbackInCircleAwayFromOriginPlusAOECircles(kb.Origin, kb.Origin, Distance, float.MaxValue, _centers.ToArray(), radius, _centers.Count);
            hints.AddForbiddenZone(new SDIntersection2(new SDCircle(kb.Origin, range), unsafeLanding), kb.Activation);
        }
    }
}
