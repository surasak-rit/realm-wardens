using System;

namespace RealmWardens.Core.Stats
{
    /// <summary>
    /// One value per <see cref="StatType"/>. Plain struct (no allocation), serializable so
    /// ScriptableObjects can show it in the Inspector. Public fields for JsonUtility/Inspector.
    /// </summary>
    [Serializable]
    public struct StatBlock : IEquatable<StatBlock>
    {
        public float maxHealth;
        public float armor;
        public float moveSpeed;
        public float attackSpeed;
        public float damage;
        public float critChance;
        public float attackRange;

        public StatBlock(float maxHealth, float armor, float moveSpeed, float attackSpeed,
            float damage, float critChance, float attackRange = 0f)
        {
            this.maxHealth = maxHealth;
            this.armor = armor;
            this.moveSpeed = moveSpeed;
            this.attackSpeed = attackSpeed;
            this.damage = damage;
            this.critChance = critChance;
            this.attackRange = attackRange;
        }

        /// <summary>Every stat = <paramref name="value"/>. Handy for multipliers (All(1)).</summary>
        public static StatBlock All(float value) => new StatBlock(value, value, value, value, value, value, value);

        public float this[StatType stat]
        {
            get
            {
                switch (stat)
                {
                    case StatType.MaxHealth: return maxHealth;
                    case StatType.Armor: return armor;
                    case StatType.MoveSpeed: return moveSpeed;
                    case StatType.AttackSpeed: return attackSpeed;
                    case StatType.Damage: return damage;
                    case StatType.CritChance: return critChance;
                    case StatType.AttackRange: return attackRange;
                    default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
                }
            }
            set
            {
                switch (stat)
                {
                    case StatType.MaxHealth: maxHealth = value; break;
                    case StatType.Armor: armor = value; break;
                    case StatType.MoveSpeed: moveSpeed = value; break;
                    case StatType.AttackSpeed: attackSpeed = value; break;
                    case StatType.Damage: damage = value; break;
                    case StatType.CritChance: critChance = value; break;
                    case StatType.AttackRange: attackRange = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
                }
            }
        }

        public bool Equals(StatBlock o) =>
            maxHealth == o.maxHealth && armor == o.armor && moveSpeed == o.moveSpeed && attackSpeed == o.attackSpeed &&
            damage == o.damage && critChance == o.critChance && attackRange == o.attackRange;

        public override bool Equals(object obj) => obj is StatBlock o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = maxHealth.GetHashCode();
                h = h * 31 + armor.GetHashCode();
                h = h * 31 + moveSpeed.GetHashCode();
                h = h * 31 + attackSpeed.GetHashCode();
                h = h * 31 + damage.GetHashCode();
                h = h * 31 + critChance.GetHashCode();
                return h * 31 + attackRange.GetHashCode();
            }
        }

        public override string ToString() =>
            $"HP {maxHealth}, Armor {armor}, Move {moveSpeed}, AtkSpd {attackSpeed}, Dmg {damage}, Crit {critChance}, Range {attackRange}";
    }
}
