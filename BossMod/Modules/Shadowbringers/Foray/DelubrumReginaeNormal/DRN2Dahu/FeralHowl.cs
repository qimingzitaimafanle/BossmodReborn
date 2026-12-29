namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN2Dahu;

sealed class FeralHowl(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.FeralHowl, 30f, true, stopAtWall: true)
{
    private readonly HuntersClaw _aoe = module.FindComponent<HuntersClaw>()!;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }

        ref readonly var source = ref Casters.Ref(0);
        foreach (ref readonly var claw in CollectionsMarshal.AsSpan(_aoe.Casters))
        {
            var offset = claw.Origin - source.Origin;
            var length = offset.Length();
            // A circle containing the source has no tangent. The claw itself
            // remains covered by HuntersClaw, even when the centers coincide.
            if (length > 8f)
            {
                hints.AddForbiddenZone(new SDCone(source.Origin, 100f, Angle.FromDirection(offset), Angle.Asin(8f / length)), source.Activation);
            }
        }
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoe.Casters);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            if (aoe.Check(pos))
            {
                return true;
            }
        }
        return false;
    }
}
