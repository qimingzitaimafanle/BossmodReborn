namespace BossMod.Stormblood.Foray.Hydatos;

abstract class AvoidSplashPulls(BossModule module, uint oid) : BossComponent(module)
{
    // Circle of Scorn and Reprisal reach 5y to the edge of the enemy's hitbox.
    private const float SplashRange = 5f;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!actor.InCombat || actor.IsDeadOrDestroyed || WorldState.Client.ActiveFate.ID != Module.Info?.NameID)
            return;
        List<(WPos Center, float Radius)>? nearby = null;
        foreach (var mob in Module.Enemies(oid))
        {
            // A mob fighting another group can still be pulled. Snapshot positions for async pathfinding.
            if (mob.FateID != 0 || !mob.IsTargetable || mob.IsAlly || mob.IsDeadOrDestroyed || mob.PendingDead ||
                mob.AggroPlayer || mob.TargetID == actor.InstanceID || Math.Abs(mob.PosRot.Y - actor.PosRot.Y) > 12f ||
                !mob.Position.InCircle(actor.Position, 20f))
                continue;
            (nearby ??= []).Add((mob.Position, SplashRange + mob.HitboxRadius));
        }
        if (nearby != null)
        {
            // Cap the combined cost below a melee goal, even when several enemies overlap.
            hints.GoalZones.Add(p =>
            {
                foreach (var (center, radius) in nearby)
                    if (p.InCircle(center, radius))
                        return -0.5f;
                return 0f;
            });
        }
    }
}
