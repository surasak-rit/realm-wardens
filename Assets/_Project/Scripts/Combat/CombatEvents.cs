using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Published on the EventBus for every hit that removed HP (damage numbers, hit feedback).</summary>
    public readonly struct DamageDealtEvent
    {
        public readonly Vector3 Position;
        public readonly float Amount;
        public readonly DamageFlags Flags;
        public readonly Team TargetTeam;

        public DamageDealtEvent(Vector3 position, float amount, DamageFlags flags, Team targetTeam)
        {
            Position = position;
            Amount = amount;
            Flags = flags;
            TargetTeam = targetTeam;
        }
    }

    /// <summary>Published when a unit, building or obstacle reaches 0 HP. <see cref="Killer"/> = DamageInfo.Source.</summary>
    public readonly struct UnitKilledEvent
    {
        public readonly HealthComponent Victim;
        public readonly object Killer;
        public readonly Team VictimTeam;
        public readonly TargetCategory Category;
        public readonly Vector3 Position;

        public UnitKilledEvent(HealthComponent victim, object killer, Team victimTeam, TargetCategory category, Vector3 position)
        {
            Victim = victim;
            Killer = killer;
            VictimTeam = victimTeam;
            Category = category;
            Position = position;
        }
    }

    /// <summary>An enemy fortress / camp was destroyed (phase 3 win condition).</summary>
    public readonly struct FortressDestroyedEvent
    {
        public readonly Vector3 Position;
        public FortressDestroyedEvent(Vector3 position) => Position = position;
    }

    public readonly struct PlayerDiedEvent
    {
        public readonly Vector3 Position;
        public PlayerDiedEvent(Vector3 position) => Position = position;
    }

    public readonly struct PlayerRespawnedEvent
    {
        public readonly Vector3 Position;
        public PlayerRespawnedEvent(Vector3 position) => Position = position;
    }
}
