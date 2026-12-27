namespace BossMod.Stormblood.Foray.Hydatos.Piasa;

public enum OID : uint
{
    Boss = 0x2762, // R3.360, x1
    PlumeFatale = 0x2763, // R0.500, x1
    PlumePortentious = 0x2764, // R0.500, x0 (spawn during fight)
    VividGastornis = 0x26B3 // R0.900, outside the FATE
}

public enum AID : uint
{
    AutoAttack = 15494, // Boss->player, no cast, single-target

    FeathercutFirst = 15269, // Boss->self, 2.5s cast, range 10 width 4 rect
    WindUnbound = 15273, // Boss->self, 3.0s cast, range 40+R circle
    Molt = 15334, // Boss->self, 3.0s cast, single-target
    Feathercut = 15335, // Boss->self, 2.5s cast, range 10 width 4 rect
    ThermalTumult = 15274, // PlumePortentious->self, no cast, range 20 circle, sleep
    Wingbeat = 15271, // Boss->self, 3.0s cast, range 12 60-degree cone

    GastornisAutoAttack = 15216, // VividGastornis->player, no cast, single-target
    Peck = 15298 // VividGastornis->player, no cast, single-target
}

public enum SID : uint
{
    Sleep = 1510 // PlumePortentious->player
}

sealed class AvoidGastornisPulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.VividGastornis);
sealed class Molt(BossModule module) : Components.CastHint(module, (uint)AID.Molt, "Watch for exploding plumes!");
sealed class Feathercut(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.FeathercutFirst, (uint)AID.Feathercut], Piasa.Slash);

sealed class WindUnbound(BossModule module) : Components.RaidwideCast(module, (uint)AID.WindUnbound, "Mitigate Wind Unbound!")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, 40f + caster.HitboxRadius);
                if (targets != default)
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
            }
        }
    }
}

sealed class Wingbeat(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wingbeat, new AOEShapeCone(12f, 30f.Degrees()))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var cone in Casters)
        {
            BitMask sleeping = default;
            foreach (var (i, player) in Raid.WithSlot())
                if (cone.Check(player.Position) && player.FindStatus((uint)SID.Sleep)?.ExpireAt >= cone.Activation)
                    sleeping.Set(i);
            if (sleeping != default)
                hints.AddPredictedDamage(sleeping, cone.Activation, AIHints.PredictedDamageType.None);
        }
    }
}

sealed class ThermalTumult(BossModule module) : Components.GenericAOEs(module, (uint)AID.ThermalTumult, "Leave the plume before it puts you to sleep!")
{
    private static readonly AOEShapeCircle circle = new(20f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    // The boss can still be moving towards its cast position when the telegraph appears.
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Feathercut)
            return;
        _aoe = [];
        var best = float.MaxValue;
        foreach (var plume in Module.Enemies((uint)OID.PlumePortentious))
        {
            if (plume.IsDeadOrDestroyed || !Piasa.Slash.Check(plume.Position, spell.LocXZ, spell.Rotation))
                continue;
            var offset = Math.Abs((plume.Position - spell.LocXZ).Cross(spell.Rotation.ToDirection()));
            if (offset < best)
            {
                best = offset;
                Predict(plume, Module.CastFinishAt(spell, 2.45));
            }
        }
    }

    private void Predict(Actor plume, DateTime activation) =>
        _aoe = [new(circle, plume.Position.Quantized(), activation: activation, actorID: plume.InstanceID)];

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Feathercut && !spell.EventHappened)
            _aoe = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Feathercut)
        {
            // Use the actual hit to confirm the plume, including when entering after the cast started.
            foreach (var hit in spell.Targets)
            {
                if (WorldState.Actors.Find(hit.ID) is { OID: (uint)OID.PlumePortentious } plume)
                {
                    Predict(plume, WorldState.FutureTime(2.45));
                    break;
                }
            }
        }
        else if (spell.Action.ID == WatchedAction && _aoe.Length != 0 && _aoe[0].ActorID == caster.InstanceID)
            _aoe = [];
    }
}

sealed class PiasaStates : StateMachineBuilder
{
    public PiasaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AvoidGastornisPulls>()
            .ActivateOnEnter<Molt>()
            .ActivateOnEnter<WindUnbound>()
            .ActivateOnEnter<Feathercut>()
            .ActivateOnEnter<Wingbeat>()
            .ActivateOnEnter<ThermalTumult>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639u, NameID = 1415u, SortOrder = 4)]
public sealed class Piasa(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    internal static readonly AOEShapeRect Slash = new(10f, 2f);

    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
