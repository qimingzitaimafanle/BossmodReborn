namespace BossMod.Stormblood.Foray.Pyros;

public abstract class PyrosNM(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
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
