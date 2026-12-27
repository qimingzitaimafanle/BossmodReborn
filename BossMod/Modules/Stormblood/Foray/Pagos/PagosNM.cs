namespace BossMod.Stormblood.Foray.Pagos;

public abstract class PagosNM(WorldState ws, Actor primary, params uint[] adds) : SimpleBossModule(ws, primary)
{
    // Eureka broadcasts other NMs' casts across the island. Leave automatic hints
    // in control until the player enters this FATE, even if the boss is in combat.
    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected virtual int TargetPriority(Actor enemy) => enemy == PrimaryActor ? 1 : enemy.InCombat ? 0 : AIHints.Enemy.PriorityUndesirable;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
        {
            // Keep level sync, height and pending-death restrictions from AIHintsBuilder.
            if (enemy.Actor.FateID == Info?.NameID && enemy.Priority is >= 0 or AIHints.Enemy.PriorityUndesirable)
            {
                enemy.Priority = TargetPriority(enemy.Actor);
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(this, adds);
    }
}

abstract class PagosStates(BossModule module) : StateMachineBuilder(module)
{
    protected Phase NMPhase() => TrivialPhase().ActivateOnEnter<PagosTelegraphs>();
}

// Party members may be elsewhere on the island, even during an active FATE.
abstract class PagosRaidwide(BossModule module, float radius, uint[] aids, string hint = "Raidwide") : Components.CastHints(module, aids, hint, true)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is not { } spell)
            {
                continue;
            }
            var affected = Raid.WithSlot().MaskInRadius(spell.LocXZ, radius);
            if (affected != default)
            {
                hints.AddPredictedDamage(affected, Module.CastFinishAt(spell));
            }
        }
    }
}

// Without a confirmed stack or spread marker, show the target and radius without
// directing the party to move into or out of the circle.
abstract class TargetedCircle(BossModule module, uint aid, float radius, string hint) : Components.CastHint(module, aid, hint, true)
{
    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                Arena.ZoneCircleOutline(WorldState.Actors.Find(spell.TargetID)?.Position ?? spell.LocXZ, radius, Colors.Object);
            }
        }
    }
}

// Active modules suppress automatic cast hints. Keep unmodelled, visibly telegraphed casts
// from the same FATE, including helpers that only appear late in an encounter.
sealed class PagosTelegraphs(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<AOEInstance> _gazes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.FateID != Module.Info?.NameID || caster.IsAlly || !spell.IsSpell()
            || Module.Info.ActionIDType?.GeneratedEnumName(spell.Action.ID) != null
            || Service.LuminaRow<Lumina.Excel.Sheets.Action>(spell.Action.ID) is not { } action)
        {
            return;
        }

        var gaze = action.VFX.RowId == 25;
        var omen = action.Omen.ValueNullable?.Path.ToString() ?? "";
        if (omen.Length == 0 && !gaze)
        {
            return;
        }

        var range = action.EffectRange + (action.CastType is 3 or 4 or 5 ? caster.HitboxRadius : 0f);
        var halfWidth = action.XAxisModifier * 0.5f;
        var fan = omen.IndexOf("fan", StringComparison.Ordinal);
        var ring = omen.IndexOf("sircle_", StringComparison.Ordinal);
        AOEShape? shape = action.CastType switch
        {
            2 or 5 when gaze || range < 30f || action.TargetArea => new AOEShapeCircle(range),
            3 or 13 when fan >= 0 && omen.Length >= fan + 6 && int.TryParse(omen.AsSpan(fan + 3, 3), out var angle) => new AOEShapeCone(range, (angle * 0.5f).Degrees()),
            4 or 12 => new AOEShapeRect(range, halfWidth),
            10 when ring >= 0 && omen.Length >= ring + 11 && int.TryParse(omen.AsSpan(ring + 9, 2), out var inner) && inner < range => new AOEShapeDonut(inner, range),
            11 => new AOEShapeCross(range, halfWidth),
            _ => null
        };
        if (shape != null)
        {
            (gaze ? _gazes : _aoes).Add(new(shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        RemoveCaster(_aoes, caster.InstanceID);
        RemoveCaster(_gazes, caster.InstanceID);
    }

    private static void RemoveCaster(List<AOEInstance> entries, ulong id)
    {
        for (var i = entries.Count - 1; i >= 0; --i)
        {
            if (entries[i].ActorID == id)
            {
                entries.RemoveAt(i);
                return;
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        foreach (var eye in _gazes)
        {
            if (eye.Check(actor.Position) && Components.GenericGaze.HitByEye(actor, new(eye.Origin)))
            {
                hints.Add("Turn away from gaze!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var eye in _gazes)
        {
            if (eye.Check(actor.Position))
            {
                hints.ForbiddenDirections.Add((Angle.FromDirection(eye.Origin - actor.Position), 45f.Degrees(), eye.Activation));
            }
        }
    }
}
