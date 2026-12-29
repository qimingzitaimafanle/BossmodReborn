namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN5TrinityAvowed;

enum Temperature { None, Hot1, Hot2, Cold1, Cold2 }

sealed class PlayerTemperatures(BossModule module) : BossComponent(module)
{
    private readonly Temperature[] _temperatures = new Temperature[PartyState.MaxAllianceSize];

    public Temperature this[int slot] => (uint)slot < _temperatures.Length ? _temperatures[slot] : Temperature.None;

    private static Temperature FromStatus(uint id) => id switch
    {
        (uint)SID.RunningHot1 => Temperature.Hot1,
        (uint)SID.RunningHot2 => Temperature.Hot2,
        (uint)SID.RunningCold1 => Temperature.Cold1,
        (uint)SID.RunningCold2 => Temperature.Cold2,
        _ => Temperature.None
    };

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var temp = FromStatus(status.ID);
        if (temp != Temperature.None && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxAllianceSize and var slot)
        {
            _temperatures[slot] = temp;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var temp = FromStatus(status.ID);
        if (temp != Temperature.None && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxAllianceSize and var slot && _temperatures[slot] == temp)
        {
            _temperatures[slot] = Temperature.None;
        }
    }
}
