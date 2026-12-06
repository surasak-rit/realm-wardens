using TMPro;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>Step 5: summary before the character is saved.</summary>
    public sealed class ConfirmView : CreationView
    {
        [SerializeField] private TMP_Text _summary;

        protected override void OnBind() { }

        public override void Refresh()
        {
            var db = Controller.Database;
            var p = Controller.Flow.Draft;
            var race = db.GetRace(p.raceId);
            var cls = db.GetClass(p.classId);
            _summary.text = $"<size=130%><b>{p.characterName}</b></size>\n" +
                            $"{(race != null ? race.DisplayName : p.raceId)} {(cls != null ? cls.DisplayName : p.classId)}\n\n" +
                            "<size=80%>Race and class can only be changed later with a special item.\nYour look can be changed any time in the Wardrobe.</size>";
        }
    }
}
