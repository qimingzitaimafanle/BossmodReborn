namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN3QueensGuard;

sealed class DRN3QueensGuardStates : StateMachineBuilder
{
    public DRN3QueensGuardStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ArenaChange>()
            .ActivateOnEnter<BloodAndBoneQueenShotUnseen>()
            .ActivateOnEnter<RapidSeverShotInTheDark>()
            .ActivateOnEnter<Enrages>()
            .ActivateOnEnter<OptimalPlaySword>()
            .ActivateOnEnter<OptimalPlayShield>()
            .ActivateOnEnter<CoatOfArms>()
            .ActivateOnEnter<AboveBoard>()
            .ActivateOnEnter<TurretsTour>()
            .ActivateOnEnter<PawnOff>()
            .Raw.Update = () => (module.PrimaryActor.IsDeadOrDestroyed || module.PrimaryActor.HPMP.CurHP == 0)
                && !Alive(OID.QueensWarrior) && !Alive(OID.QueensSoldier) && !Alive(OID.QueensGunner) && !Alive(OID.AetherialWard);

        bool Alive(OID oid) => module.Enemies((uint)oid).Exists(a => !a.IsDeadOrDestroyed && a.HPMP.CurHP != 0 && (a.InCombat || a.IsTargetable));
    }
}
