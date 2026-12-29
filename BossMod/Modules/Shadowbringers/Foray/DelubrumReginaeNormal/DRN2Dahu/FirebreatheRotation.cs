namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN2Dahu;

sealed class FirebreatheRotation(BossModule module) : Components.GenericRotatingAOE(module)
{
    private Angle _increment;
    private Angle _rotation;
    private DateTime _activation;
    private DateTime _iconExpires;
    private static readonly AOEShapeCone cone = new(60f, 45f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FirebreatheRotationVisual)
        {
            Sequences.Clear();
            _rotation = spell.Rotation;
            _activation = Module.CastFinishAt(spell, 0.7d);
            InitIfReady();
        }
        else if (spell.Action.ID == (uint)AID.FirebreatheRotation)
        {
            // A late join can miss the direction icon. Still show the current real cone.
            _activation = _iconExpires = default;
            var at = Module.CastFinishAt(spell);
            if (Sequences.Count == 0)
            {
                Sequences.Add(new(cone, spell.LocXZ, spell.Rotation, default, at, 2d, 1));
            }
            else
            {
                ref var next = ref Sequences.Ref(0);
                next.Origin = spell.LocXZ;
                next.Rotation = spell.Rotation;
                next.NextActivation = at;
            }
            lastVersion = -1;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FirebreatheRotation)
        {
            if (!spell.EventHappened && Sequences.Count > 0 && Sequences[0].NextActivation > WorldState.FutureTime(0.2d))
            {
                Sequences.Clear();
                return;
            }
            AdvanceSequence(0, WorldState.CurrentTime);
        }
        else if (spell.Action.ID == (uint)AID.FirebreatheRotationVisual && !spell.EventHappened && WorldState.FutureTime(1d) < _activation)
        {
            _activation = _iconExpires = default;
            Sequences.Clear();
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (actor != Module.PrimaryActor || iconID is not ((uint)IconID.RotateCW or (uint)IconID.RotateCCW))
        {
            return;
        }
        _increment = iconID == (uint)IconID.RotateCW ? -90f.Degrees() : 90f.Degrees();
        _iconExpires = WorldState.FutureTime(7d);
        InitIfReady();
    }

    private void InitIfReady()
    {
        // Facing due south (zero radians) is a valid first cone.
        if (_activation != default && _iconExpires > WorldState.CurrentTime && Sequences.Count == 0)
        {
            Sequences.Add(new(cone, Module.PrimaryActor.Position.Quantized(), _rotation, _increment, _activation, 2d, 5));
            _iconExpires = default;
            lastVersion = -1;
        }
    }

    public override void Update()
    {
        if (_activation != default && WorldState.CurrentTime > _activation.AddSeconds(1d))
        {
            _activation = default;
        }
        if (Sequences.Count > 0 && WorldState.CurrentTime > Sequences[0].NextActivation.AddSeconds(1d))
        {
            Sequences.Clear();
        }
        base.Update();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Sequences.Count != 0)
        {
            // Prefer a short path around the boss without excluding the rest of
            // the arena when another mechanic covers the central five yalms.
            hints.GoalZones.Add(AIHints.GoalSingleTarget(Sequences[0].Origin, 5f));
        }
    }
}
