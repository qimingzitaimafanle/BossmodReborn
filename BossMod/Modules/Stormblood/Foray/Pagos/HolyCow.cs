namespace BossMod.Stormblood.Foray.Pagos.HolyCow;

public enum OID : uint
{
    Boss = 0x23C3, // R5.29
    ArcaneSphere = 0x23C5,
    Helper = 0x23C6
}

public enum AID : uint
{
    BullCharge = 11719, // range 4+R, width 3
    ShrillShriek = 11720,
    AncientHolyVisual = 11726, // 5s preparation
    AncientHoly = 11728, // 30s channel with tethered spheres
    Apotheosis = 11729,
    Advent = 11730 // Helper->location, after Apotheosis
}

public enum TetherID : uint
{
    ArcaneSphere = 1
}

sealed class BullCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BullCharge, new AOEShapeRect(9.29f, 1.5f));
sealed class ShrillShriek(BossModule module) : PagosRaidwide(module, 45.29f, [(uint)AID.ShrillShriek]);
sealed class AncientHoly(BossModule module) : Components.CastHints(module, [(uint)AID.AncientHolyVisual, (uint)AID.AncientHoly], "Ancient Holy", true)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        base.AddGlobalHints(actor, hints);
        if (Module.Enemies((uint)OID.ArcaneSphere).Exists(static a => a.IsTargetable && !a.IsDead))
        {
            hints.Add("Kill the arcane spheres!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var boss = Module.PrimaryActor;
        foreach (var sphere in Module.Enemies((uint)OID.ArcaneSphere))
        {
            if (!sphere.IsDead && sphere.Tether.ID == (uint)TetherID.ArcaneSphere && sphere.Tether.Target == boss.InstanceID)
            {
                Arena.AddLine(sphere.Position, boss.Position, Colors.Danger);
            }
        }
    }
}

sealed class Advent(BossModule module) : Components.GenericKnockback(module, (uint)AID.Advent)
{
    private static readonly AOEShapeCircle _shape = new(40f);
    private Knockback[] _knockback = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _knockback;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Apotheosis)
        {
            _knockback = [new(spell.LocXZ, 6f, Module.CastFinishAt(spell, 0.6d), _shape)];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Apotheosis && !spell.EventHappened)
        {
            _knockback = [];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _knockback = [];
        }
    }

    public override void Update()
    {
        if (_knockback.Length != 0 && WorldState.CurrentTime > _knockback[0].Activation.AddSeconds(0.5d))
        {
            _knockback = [];
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_knockback.Length != 0)
        {
            hints.Add("Raidwide + knockback");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_knockback.Length != 0)
        {
            var affected = Raid.WithSlot().MaskInRadius(_knockback[0].Origin, _shape.Radius);
            if (affected != default)
            {
                hints.AddPredictedDamage(affected, _knockback[0].Activation);
            }
        }
    }
}

sealed class HolyCowStates : PagosStates
{
    public HolyCowStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<BullCharge>()
            .ActivateOnEnter<ShrillShriek>()
            .ActivateOnEnter<AncientHoly>()
            .ActivateOnEnter<Advent>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1361, SortOrder = 12)]
public sealed class HolyCow(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.ArcaneSphere)
{
    protected override int TargetPriority(Actor enemy) => enemy.OID == (uint)OID.ArcaneSphere ? 2 : base.TargetPriority(enemy);
}
