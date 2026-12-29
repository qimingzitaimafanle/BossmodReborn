namespace BossMod.Shadowbringers.Foray.CriticalEngagement;

abstract class ZadnorSpread(BossModule module, uint aid, float radius) : Components.SpreadFromCastTargets(module, aid, radius)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        // The generic spread logic skips avoidance with a solo party, but
        // helpers can target any player participating in this engagement.
        if (!EnableHints || Spreads.Count == 0 || Raid.WithSlot(includeDead: IncludeDeadTargets).Length >= 2)
            return;

        foreach (var spread in Spreads)
            if (spread.Target != actor && !spread.Target.IsDeadOrDestroyed)
                hints.AddForbiddenZone(new SDCircle(spread.Target.Position.Quantized(), spread.Radius + ExtraAISpreadThreshold), spread.Activation);
    }
}
