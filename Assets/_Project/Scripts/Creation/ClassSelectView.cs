using System.Collections.Generic;
using RealmWardens.Classes;
using RealmWardens.Core.Stats;
using TMPro;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>Step 2: pick a class. Shows weapon, range, stat bars for the chosen race and the 3 skill branches (GDD 3.1).</summary>
    public sealed class ClassSelectView : CreationView
    {
        [SerializeField] private OptionList _classes;
        [SerializeField] private TMP_Text _description;
        [Tooltip("In order: HP, Armor, Damage, Attack Speed, Move Speed, Range.")]
        [SerializeField] private StatBar[] _bars = new StatBar[0];

        private static readonly StatType[] Shown =
        {
            StatType.MaxHealth, StatType.Armor, StatType.Damage, StatType.AttackSpeed, StatType.MoveSpeed, StatType.AttackRange,
        };
        private static readonly string[] ShownNames = { "HP", "Armor", "Damage", "Atk Speed", "Move", "Range" };

        /// <summary>Largest value of each stat over every race × class, so bars compare fairly.</summary>
        private StatBlock _max;

        protected override void OnBind()
        {
            var db = Controller.Database;
            var labels = new List<string>();
            foreach (var c in db.Classes) labels.Add(c.DisplayName);
            _classes.SetLabels(labels);
            _classes.Clicked += i => Controller.Flow.SelectClass(db.Classes[i].Id);

            _max = default;
            foreach (var r in db.Races)
            foreach (var c in db.Classes)
            {
                var s = c.ComputeStats(r);
                for (int k = 0; k < StatTypes.Count; k++)
                    _max[(StatType)k] = Mathf.Max(_max[(StatType)k], s[(StatType)k]);
            }
        }

        public override void Refresh()
        {
            var db = Controller.Database;
            var draft = Controller.Flow.Draft;
            ClassDefinition cls = null;
            for (int i = 0; i < db.Classes.Count; i++)
            {
                if (db.Classes[i].Id != draft.classId) continue;
                _classes.SetSelected(i);
                cls = db.Classes[i];
                break;
            }
            if (cls == null) return;

            var branches = string.Join(" · ", cls.SkillBranches);
            _description.text = $"<b>{cls.DisplayName}</b>  <size=80%>({cls.WeaponType}, {cls.CombatRange})</size>\n" +
                                $"{cls.Description}\n<color=#8FD3FF>Skill tree:</color> {branches}";

            var stats = cls.ComputeStats(db.GetRace(draft.raceId));
            for (int i = 0; i < _bars.Length && i < Shown.Length; i++)
            {
                var stat = Shown[i];
                float max = _max[stat];
                _bars[i].Set(ShownNames[i], stats[stat].ToString(stat == StatType.AttackSpeed ? "0.00" : "0.#"),
                    max > 0f ? stats[stat] / max : 0f);
            }
        }
    }
}
