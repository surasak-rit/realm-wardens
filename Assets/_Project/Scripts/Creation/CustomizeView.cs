using System.Collections.Generic;
using RealmWardens.Character;
using RealmWardens.Core.Character;
using RealmWardens.Core.Randomness;
using UnityEngine;
using UnityEngine.UI;

namespace RealmWardens.Creation
{
    /// <summary>Step 3: parts (body, face, hair, facial hair) and colors (skin, hair, eyes, outfit) — GDD 3.1.</summary>
    public sealed class CustomizeView : CreationView
    {
        [Tooltip("In order: Body, Face, Hair, Facial Hair.")]
        [SerializeField] private OptionCycler[] _partRows = new OptionCycler[4];
        [Tooltip("In order: Skin, Hair, Eyes, Outfit.")]
        [SerializeField] private OptionList[] _colorRows = new OptionList[4];
        [SerializeField] private Button _randomize;

        private static readonly string[] SlotNames = { "Body", "Face", "Hair", "Beard" };
        private readonly List<string> _options = new List<string>();
        private readonly List<Color> _swatches = new List<Color>();
        private int _randomizeCount;

        protected override void OnBind()
        {
            for (int i = 0; i < _partRows.Length && i < AppearanceSlots.All.Length; i++)
            {
                var slot = AppearanceSlots.All[i];
                _partRows[i].Stepped += dir => Controller.Flow.CyclePart(slot, dir);
            }
            for (int i = 0; i < _colorRows.Length && i < AppearanceSlots.AllColors.Length; i++)
            {
                var channel = AppearanceSlots.AllColors[i];
                _colorRows[i].Clicked += index =>
                {
                    var palette = Controller.Flow.GetPalette(channel);
                    if (index < palette.Count) Controller.Flow.SetColor(channel, palette[index]);
                };
            }
            if (_randomize != null)
                _randomize.onClick.AddListener(() =>
                {
                    // Varies per click and per session; determinism is only needed for a given seed.
                    int seed = StableHash.Combine(System.Environment.TickCount, ++_randomizeCount);
                    Controller.Flow.Randomize(new SeededRandom(seed));
                });
        }

        public override void Refresh()
        {
            var flow = Controller.Flow;
            var draft = flow.Draft;

            for (int i = 0; i < _partRows.Length && i < AppearanceSlots.All.Length; i++)
            {
                var slot = AppearanceSlots.All[i];
                flow.GetPartOptions(slot, _options);
                var id = draft.GetPart(slot);
                int index = _options.IndexOf(id);
                string value = string.IsNullOrEmpty(id) ? "None" : PartName(id);
                _partRows[i].Set(SlotNames[i], $"{value}  <size=70%>{index + 1}/{_options.Count}</size>", _options.Count > 1);
                // Hide the facial hair row for races without it (Elf).
                _partRows[i].gameObject.SetActive(_options.Count > 1 || slot != AppearanceSlot.FacialHair);
            }

            for (int i = 0; i < _colorRows.Length && i < AppearanceSlots.AllColors.Length; i++)
            {
                var channel = AppearanceSlots.AllColors[i];
                var palette = flow.GetPalette(channel);
                _swatches.Clear();
                int selected = -1;
                for (int k = 0; k < palette.Count; k++)
                {
                    _swatches.Add(ColorConvert.FromHex(palette[k], Color.magenta));
                    if (ColorHex.SameColor(palette[k], draft.GetColor(channel))) selected = k;
                }
                _colorRows[i].SetColors(_swatches);
                _colorRows[i].SetSelected(selected);
            }
        }

        private string PartName(string id)
        {
            var part = Controller.Database.GetPart(id);
            return part != null && !string.IsNullOrEmpty(part.DisplayName) ? part.DisplayName : id;
        }
    }
}
