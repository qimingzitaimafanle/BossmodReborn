namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN4Phantom;

sealed class UndyingHatred(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.UndyingHatred, 30f, true, kind: Kind.DirForward)
{
    private readonly SwirlingMiasma _rings = module.FindComponent<SwirlingMiasma>()!;
    private readonly CreepingMiasma _lanes = module.FindComponent<CreepingMiasma>()!;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0 || Arena.Bounds is not ABRect bounds)
        {
            return;
        }

        // Translate the landing area back along the actual knockback vector.
        ref readonly var source = ref Casters.Ref(0);
        var offset = source.Direction.ToDirection() * source.Distance;
        var at = source.Activation;
        hints.AddForbiddenZone(new SDInvertedRect(Arena.Center - offset, bounds.Orientation, bounds.HalfHeight, bounds.HalfHeight, bounds.HalfWidth), at);
        AvoidLandingIn(_rings);
        AvoidLandingIn(_lanes);

        void AvoidLandingIn(Components.GenericAOEs component)
        {
            foreach (ref readonly var aoe in component.ActiveAOEs(slot, actor))
            {
                if (AtLanding(aoe.Activation, at))
                {
                    hints.AddForbiddenZone(aoe.Shape.Distance(aoe.Origin - offset, aoe.Rotation), at);
                }
            }
        }
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (!Arena.InBounds(pos))
        {
            return true;
        }
        return Casters.Count != 0 && (Unsafe(_rings) || Unsafe(_lanes));

        bool Unsafe(Components.GenericAOEs component)
        {
            foreach (ref readonly var aoe in component.ActiveAOEs(slot, actor))
            {
                if (AtLanding(aoe.Activation, Casters.Ref(0).Activation) && aoe.Check(pos))
                {
                    return true;
                }
            }
            return false;
        }
    }

    private static bool AtLanding(DateTime hit, DateTime knockback) => (hit - knockback).TotalSeconds is >= -0.1d and <= 1.5d;
}
