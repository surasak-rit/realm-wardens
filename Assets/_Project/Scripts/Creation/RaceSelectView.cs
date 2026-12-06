using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>Step 1: pick one of the races (GDD 3.1).</summary>
    public sealed class RaceSelectView : CreationView
    {
        [SerializeField] private OptionList _races;
        [SerializeField] private TMP_Text _description;

        protected override void OnBind()
        {
            var labels = new List<string>();
            foreach (var r in Controller.Database.Races) labels.Add(r.DisplayName);
            _races.SetLabels(labels);
            _races.Clicked += i => Controller.Flow.SelectRace(Controller.Database.Races[i].Id);
        }

        public override void Refresh()
        {
            var races = Controller.Database.Races;
            var current = Controller.Flow.Draft.raceId;
            for (int i = 0; i < races.Count; i++)
            {
                if (races[i].Id != current) continue;
                _races.SetSelected(i);
                var passive = races[i].Passive;
                _description.text = $"<b>{races[i].DisplayName}</b>\n{races[i].Description}" +
                                    (passive != null ? $"\n\n<color=#FFC93C>Passive — {passive.DisplayName}:</color> {passive.Description}" : "");
                break;
            }
        }
    }
}
