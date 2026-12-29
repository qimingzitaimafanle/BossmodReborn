namespace BossMod.Shadowbringers.Foray.CriticalEngagement.CE44FamiliarFace;

public enum OID : uint
{
    Boss = 0x2DD2, // R9.45
    PhantomHashmal = 0x3321, // R9.45
    ArenaFeatures = 0x1EA1A1, // R2.0
    Tower = 0x1EB17E, // R0.5
    FallingTower = 0x1EB17D, // R0.5, rotation at spawn determines fall direction?..
    Hammer = 0x1EB17F, // R0.5
    Helper = 0x233C // R0.500, x24
}

public enum AID : uint
{
    AutoAttack = 6497, // Boss->player, no cast, single-target

    TectonicEruption = 23826, // Helper->location, 4.0s cast, range 6 circle puddle
    RockCutter = 23827, // Boss->player, 5.0s cast, single-target, tankbuster
    AncientQuake = 23828, // Boss->self, 5.0s cast, single-target, visual
    AncientQuakeAOE = 23829, // Helper->self, no cast, ??? (x2 ~0.8s after visual)
    Sanction = 23817, // Boss->self, no cast, single-target, visual (light raidwide)
    SanctionAOE = 23832, // Helper->self, no cast, ??? (x2 ~0.8s after visual)
    Roxxor = 23823, // Helper->players, 5.0s cast, range 6 circle spread

    ControlTowerAppear = 23830, // Helper->self, 4.0s cast, range 6 circle aoe around appearing towers
    TowerRound = 23831, // Boss->self, 4.0s cast, single-target, visual (spawns 2 towers + light raidwide)
    TowerRoundAOE = 23834, // Helper->self, no cast, ??? (x2 ~0.8s after visual)
    ControlTower = 23816, // Boss->self, 4.0s cast, single-target, visual (spawns 3 towers + light raidwide)
    ControlTowerAOE = 23833, // Helper->self, no cast, ??? (x2 ~0.8s after visual)
    Towerfall = 23818, // Helper->self, 7.0s cast, range 40 width 10 rect

    PhantomOrder = 24702, // Boss->self, 4.0s cast, single-target, visual
    ExtremeEdgeR = 23821, // PhantomHashmal->self, 8.0s cast, range 60 width 36 rect
    ExtremeEdgeL = 23822, // PhantomHashmal->self, 8.0s cast, range 60 width 36 rect

    IntractableLand = 24576, // Boss->self, 5.0s cast, single-target, visual (double exaflares)
    IntractableLandFirst = 23819, // Helper->self, 5.3s cast, range 8 circle
    IntractableLandRest = 23820, // Helper->location, no cast, range 8 circle

    HammerRound = 23824, // Boss->self, 5.0s cast, single-target, visual
    Hammerfall = 23825 // Helper->self, 8.0s cast, range 37 circle
}

class TectonicEruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TectonicEruption, 6f);
class RockCutter(BossModule module) : Components.SingleTargetDelayableCast(module, (uint)AID.RockCutter);
sealed class AncientQuake(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.AncientQuake, (uint)AID.AncientQuakeAOE, 0.8d)
{
    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == ActionVisual && !spell.EventHappened)
            Activation = default;
    }
}

sealed class Roxxor(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Roxxor, 6f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        // The generic spread logic skips avoidance with a solo party, but
        // helpers can target any player participating in this engagement.
        if (!EnableHints || Spreads.Count == 0 || Raid.WithSlot(includeDead: IncludeDeadTargets).Length >= 2)
            return;

        foreach (var spread in ActiveSpreads)
            if (spread.Target != actor && !spread.Target.IsDeadOrDestroyed)
                hints.AddForbiddenZone(new SDCircle(spread.Target.Position.Quantized(), spread.Radius + ExtraAISpreadThreshold), spread.Activation);
    }
}

// Each visual produces a single raidwide, split across two helper packets.
sealed class TowerRaidwides(BossModule module) : Components.RaidwideCastsDelay(module,
    [(uint)AID.TowerRound, (uint)AID.ControlTower], [(uint)AID.TowerRoundAOE, (uint)AID.ControlTowerAOE, (uint)AID.SanctionAOE], 0.8d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        // Sanction is instant. The tower casts also let us refine their predicted time.
        if (spell.Action.ID is (uint)AID.Sanction or (uint)AID.TowerRound or (uint)AID.ControlTower)
            Activation = WorldState.FutureTime(Delay);
        else if (Activation != default)
            base.OnEventCast(caster, spell);
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && spell.Action.ID is (uint)AID.TowerRound or (uint)AID.ControlTower)
            Activation = default;
    }

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(0.6d))
            Activation = default;
    }
}

class ControlTowerAppear(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(3)];
    private static readonly AOEShapeCircle _circle = new(6f);
    private readonly List<Polygon> _activeTowers = [with(3)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.ControlTowerAppear)
            return;
        // Two helpers cast at each location. Draw one circle and one AI zone.
        var pos = spell.LocXZ;
        foreach (var aoe in _aoes)
            if (aoe.Origin.AlmostEqual(pos, 0.1f))
                return;
        _aoes.Add(new(_circle, pos, activation: Module.CastFinishAt(spell), shapeDistance: new SDCircle(pos, 6f)));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        var pos = spell.LocXZ;
        if (spell.Action.ID == (uint)AID.ControlTowerAppear)
        {
            if (!spell.EventHappened)
                foreach (var helper in Module.Enemies((uint)OID.Helper))
                    if (helper != caster && helper.CastInfo is { } other && other.Action.ID == spell.Action.ID && other.LocXZ.AlmostEqual(pos, 0.1f))
                        return;

            for (var i = 0; i < _aoes.Count; ++i)
                if (_aoes[i].Origin.AlmostEqual(pos, 0.1f))
                {
                    _aoes.RemoveAt(i);
                    break;
                }
            if (!spell.EventHappened)
                return;
            foreach (var tower in _activeTowers)
                if (tower.Center.AlmostEqual(pos, 0.1f))
                    return;
            _activeTowers.Add(new Polygon(caster.Position, 5.5f, 20));
            RebuildBounds();
        }
        else if (spell.Action.ID == (uint)AID.Towerfall && spell.EventHappened)
        {
            // Another pair of towers can be appearing while the previous pair falls.
            for (var i = 0; i < _activeTowers.Count; ++i)
                if (_activeTowers[i].Center.AlmostEqual(pos, 0.1f))
                {
                    _activeTowers.RemoveAt(i);
                    RebuildBounds();
                    break;
                }
        }
    }

    private void RebuildBounds() => Arena.Bounds = _activeTowers.Count == 0 ? CE44FamiliarFace.DefaultArena
        : new ArenaBoundsCustom(CE44FamiliarFace.ArenaPolygon, [.. _activeTowers]);
}

// note: we could predict aoes way in advance, when FallingTower actors are created - they immediately have correct rotation
// if previous cast was TowerRound, delay is ~24.4s; otherwise if previous cast was ControlTower, delay is ~9.6s; otherwise it is ~13s
// however, just watching casts normally gives more than enough time to avoid aoes and does not interfere with mechanics that resolve earlier
class Towerfall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Towerfall, new AOEShapeRect(40f, 5f));

class ExtremeEdge(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ExtremeEdgeL, (uint)AID.ExtremeEdgeR], new AOEShapeRect(60f, 18f));

class IntractableLand(BossModule module) : Components.Exaflare(module, 8f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.IntractableLandFirst)
        {
            Lines.Add(new(caster.Position, 8f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 0.8d, 8, 4));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.IntractableLandFirst or (uint)AID.IntractableLandRest)
        {
            var count = Lines.Count;
            var pos = spell.Action.ID == (uint)AID.IntractableLandFirst ? caster.Position : spell.TargetXZ;
            for (var i = 0; i < count; ++i)
            {
                var line = Lines[i];
                if (line.Next.AlmostEqual(pos, 1f))
                {
                    AdvanceLine(line, pos);
                    if (line.ExplosionsLeft == 0)
                    {
                        Lines.RemoveAt(i);
                    }

                    return;
                }
            }
            ReportError($"Failed to find entry for {caster.InstanceID:X}");
        }
    }
}

sealed class Hammerfall : Components.SimpleAOEs
{
    public Hammerfall(BossModule module) : base(module, (uint)AID.Hammerfall, 37f, 2) => MaxDangerColor = 1;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID != (uint)OID.Hammer)
            return;

        var origin = actor.Position.Quantized();
        foreach (var aoe in Casters)
            if (aoe.Origin.AlmostEqual(origin, 0.5f))
                return;

        // The hammer object gives an early preview, about 5s before the helper cast.
        Casters.Add(new(Shape, origin, default, WorldState.FutureTime(12.9d), actorID: actor.InstanceID, shapeDistance: Shape.Distance(origin, default)));
        SortHelpers.SortAOEByActivation(Casters);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != WatchedAction)
            return;

        // Replace just this preview. The same helper can cast again at another
        // location, and late joiners may see the cast without the object.
        for (var i = 0; i < Casters.Count; ++i)
            if (Casters[i].Origin.AlmostEqual(spell.LocXZ, 0.5f))
            {
                Casters.RemoveAt(i);
                break;
            }
        base.OnCastStarted(caster, spell);
        SortHelpers.SortAOEByActivation(Casters);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (Casters[i].ActorID == actor.InstanceID)
                Casters.RemoveAt(i);
    }

    public override void Update()
    {
        while (Casters.Count != 0 && WorldState.CurrentTime > Casters[0].Activation.AddSeconds(1d))
            Casters.RemoveAt(0);
    }
}

class CE44FamiliarFaceStates : StateMachineBuilder
{
    public CE44FamiliarFaceStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TectonicEruption>()
            .ActivateOnEnter<RockCutter>()
            .ActivateOnEnter<AncientQuake>()
            .ActivateOnEnter<Roxxor>()
            .ActivateOnEnter<TowerRaidwides>()
            .ActivateOnEnter<ControlTowerAppear>()
            .ActivateOnEnter<Towerfall>()
            .ActivateOnEnter<ExtremeEdge>()
            .ActivateOnEnter<IntractableLand>()
            .ActivateOnEnter<Hammerfall>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CriticalEngagement, GroupID = 778, NameID = 29)] // bnpcname=9693
public class CE44FamiliarFace(WorldState ws, Actor primary) : BossModule(ws, primary, DefaultArena.Center, DefaultArena)
{
    public static readonly Polygon[] ArenaPolygon = [new Polygon(new(330f, 390f), 29.5f, 32)];
    public static readonly ArenaBoundsCustom DefaultArena = new(ArenaPolygon);

    protected override bool CheckPull() => base.CheckPull() && Raid.Player() is Actor player && player.Position.InCircle(Arena.Center, 30f);
}
