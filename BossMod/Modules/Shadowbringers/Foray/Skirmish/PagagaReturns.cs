namespace BossMod.Shadowbringers.Foray.Skirmish.PagagaReturns;

public enum OID : uint
{
    Boss = 0x337C,
    Berda = 0x337D,
    Obda = 0x337E,
    Gagana = 0x337F,
    Mylodon = 0x3380,
    Grizzly = 0x3381,
    Wivre = 0x3382
}

public enum AID : uint
{
    BloodCyclone = 24884,
    BeastOrder = 24885,
    BestialRage = 24886,
    Dive = 24889,
    Freefall = 24890,
    MountainBreeze = 24891,
    GoldenTalons = 24892,
    ColdPulse = 24893,
    RockThrow = 24894,
    Screech = 24895,
    HeavyStrike = 24896,
    Horn = 24897
}

// Cold Pulse uses the 10:4 ring omen. The two fledglings resolve their casts independently.
sealed class BloodCyclone(BossModule module) : SkirmishAOE(module, (uint)AID.BloodCyclone, new AOEShapeCircle(5f));
sealed class BestialRage(BossModule module) : Components.RaidwideCast(module, (uint)AID.BestialRage);
sealed class Freefall(BossModule module) : SkirmishAOE(module, (uint)AID.Freefall, new AOEShapeCircle(8f));
sealed class MountainBreeze(BossModule module) : SkirmishAOE(module, (uint)AID.MountainBreeze, new AOEShapeRect(45f, 2.5f));
sealed class GoldenTalons(BossModule module) : SkirmishAOE(module, (uint)AID.GoldenTalons, new AOEShapeCone(8f, 45f.Degrees()));
sealed class ColdPulse(BossModule module) : SkirmishAOE(module, (uint)AID.ColdPulse, new AOEShapeDonut(12f, 30f));
sealed class RockThrow(BossModule module) : SkirmishAOE(module, (uint)AID.RockThrow, new AOEShapeCircle(6f));
sealed class Screech(BossModule module) : SkirmishAOE(module, (uint)AID.Screech, new AOEShapeCircle(8f));
sealed class HeavyStrike(BossModule module) : SkirmishAOE(module, (uint)AID.HeavyStrike, new AOEShapeCone(9f, 60f.Degrees()));
sealed class Horn(BossModule module) : SkirmishAOE(module, (uint)AID.Horn, new AOEShapeRect(6f, 2f));

// The dives follow the paired lines but have distinct ground targets. The
// Prey mark gives no reliable indication of the final impact points.
sealed class BeastOrder(BossModule module) : BossComponent(module)
{
    private readonly HashSet<ulong> _divers = [];
    private DateTime _expires;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster.FateID != 1733)
            return;
        if (spell.Action.ID == (uint)AID.BeastOrder)
        {
            _divers.Clear();
            _expires = WorldState.FutureTime(16d);
            foreach (var bird in Module.Enemies([(uint)OID.Berda, (uint)OID.Obda]))
                if (bird.FateID == 1733 && bird.IsTargetable && bird.InCombat && !bird.IsDeadOrDestroyed)
                    _divers.Add(bird.InstanceID);
        }
        else if (spell.Action.ID == (uint)AID.Dive)
            _divers.Remove(caster.InstanceID);
    }

    public override void OnActorDestroyed(Actor actor) => _divers.Remove(actor.InstanceID);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus(2645) is { } prey && WorldState.Actors.Find(prey.SourceID)?.OID == (uint)OID.Boss)
            hints.Add("Marked by Pagaga! Watch the birds' aim!");
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_divers.Count > 0 && _expires > WorldState.CurrentTime && _expires <= WorldState.FutureTime(6d))
            hints.Add("Watch for the birds' dives after the lines!");
    }
}

sealed class PagagaReturnsStates : BozjaSkirmishStates
{
    public PagagaReturnsStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<BestialRage>()
            .ActivateOnEnter<Freefall>()
            .ActivateOnEnter<MountainBreeze>()
            .ActivateOnEnter<GoldenTalons>()
            .ActivateOnEnter<ColdPulse>()
            .ActivateOnEnter<RockThrow>()
            .ActivateOnEnter<Screech>()
            .ActivateOnEnter<HeavyStrike>()
            .ActivateOnEnter<Horn>()
            .ActivateOnEnter<BeastOrder>();
    }
}

public abstract class PagagaReturnsSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1733, new(199.6f, -357.9f), [(uint)OID.Boss, (uint)OID.Berda, (uint)OID.Obda, (uint)OID.Gagana, (uint)OID.Mylodon, (uint)OID.Grizzly, (uint)OID.Wivre]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u)]
public sealed class PagagaReturns(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Berda, StatesType = typeof(PagagaReturnsStates))]
public sealed class Berda(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Obda, StatesType = typeof(PagagaReturnsStates))]
public sealed class Obda(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Gagana, StatesType = typeof(PagagaReturnsStates))]
public sealed class Gagana(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Mylodon, StatesType = typeof(PagagaReturnsStates))]
public sealed class Mylodon(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Grizzly, StatesType = typeof(PagagaReturnsStates))]
public sealed class Grizzly(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1733u,
    PrimaryActorOID = (uint)OID.Wivre, StatesType = typeof(PagagaReturnsStates))]
public sealed class Wivre(WorldState ws, Actor primary) : PagagaReturnsSkirmish(ws, primary);
