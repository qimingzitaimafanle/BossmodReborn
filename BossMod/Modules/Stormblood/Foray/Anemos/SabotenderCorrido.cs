namespace BossMod.Stormblood.Foray.Anemos.SabotenderCorrido;

public enum OID : uint
{
    Boss = 0x2163
}

public enum AID : uint
{
    AutoAttack = 10736, // attack, single-target

    CactusCrush = 10732, // Cactus Crush, single-target
    ThirtyThousandNeedles = 10876, // 9y circle
    FortyThousandNeedles = 10731, // 8y stack on the marked player
    CountlessNeedles = 10730 // Countless Needles, 6.0s base cast, 40y circle + hitbox
}

sealed class ThirtyThousandNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThirtyThousandNeedles, 9f);
sealed class FortyThousandNeedles(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FortyThousandNeedles, 8f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Stacks.Count == 0 || Raid.WithSlot().Length >= 2)
            return;

        var stack = Stacks[0];
        if (stack.Target.IsDeadOrDestroyed)
            return;
        if (stack.Target != actor)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(stack.Target.Position.Quantized(), stack.Radius), stack.Activation);
            return;
        }

        // Solo with the marker: join a nearby participant instead of waiting for party members.
        Actor? closest = null;
        var best = float.MaxValue;
        foreach (var other in WorldState.Actors)
        {
            if (other == actor || other.Type != ActorType.Player || other.IsDead || !other.InCombat || !Arena.InBounds(other.Position))
                continue;
            var distance = (other.Position - actor.Position).LengthSq();
            if (distance < best)
            {
                closest = other;
                best = distance;
            }
        }
        if (closest != null)
            hints.AddForbiddenZone(new SDInvertedCircle(closest.Position.Quantized(), stack.Radius * 0.5f), stack.Activation);
    }
}

sealed class CountlessNeedles(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CountlessNeedles);

sealed class SabotenderCorridoStates : StateMachineBuilder
{
    public SabotenderCorridoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThirtyThousandNeedles>()
            .ActivateOnEnter<FortyThousandNeedles>()
            .ActivateOnEnter<CountlessNeedles>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1332, SortOrder = 1)]
public sealed class SabotenderCorrido(WorldState ws, Actor primary) : AnemosNM(ws, primary);
