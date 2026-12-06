using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealmWardens.Creation
{
    /// <summary>
    /// A row/grid of buttons made from a template child (labels and/or color swatches).
    /// Items are reused when the option count changes.
    /// </summary>
    public sealed class OptionList : MonoBehaviour
    {
        [Tooltip("Inactive child used as the item template: Button + Image, optional TMP label child.")]
        [SerializeField] private Button _template;
        [SerializeField] private Color _normalColor = new Color(0.22f, 0.25f, 0.33f);
        [SerializeField] private Color _selectedColor = new Color(0.98f, 0.73f, 0.2f);
        [Tooltip("Swatch items: the selected one is scaled up and its Outline enabled.")]
        [SerializeField] private float _selectedScale = 1.12f;

        private readonly List<Button> _items = new List<Button>();
        private bool _isSwatch;
        private int _selected = -1;

        /// <summary>Raised with the index of the clicked option.</summary>
        public event Action<int> Clicked;

        public int Count { get; private set; }

        public void SetLabels(IReadOnlyList<string> labels)
        {
            _isSwatch = false;
            Ensure(labels.Count);
            for (int i = 0; i < labels.Count; i++)
            {
                var label = _items[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = labels[i];
            }
            ApplySelection();
        }

        public void SetColors(IReadOnlyList<Color> colors)
        {
            _isSwatch = true;
            Ensure(colors.Count);
            for (int i = 0; i < colors.Count; i++)
            {
                var image = _items[i].targetGraphic as Image;
                if (image != null) image.color = colors[i];
                var label = _items[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "";
            }
            ApplySelection();
        }

        public void SetSelected(int index)
        {
            _selected = index;
            ApplySelection();
        }

        private void Ensure(int count)
        {
            if (_template == null)
            {
                Debug.LogError("[OptionList] Template is not set.", this);
                return;
            }
            _template.gameObject.SetActive(false);
            while (_items.Count < count)
            {
                var item = Instantiate(_template, _template.transform.parent, false);
                int index = _items.Count;
                item.onClick.AddListener(() => Clicked?.Invoke(index));
                _items.Add(item);
            }
            for (int i = 0; i < _items.Count; i++) _items[i].gameObject.SetActive(i < count);
            Count = count;
        }

        private void ApplySelection()
        {
            for (int i = 0; i < Count; i++)
            {
                bool selected = i == _selected;
                if (_isSwatch)
                {
                    _items[i].transform.localScale = Vector3.one * (selected ? _selectedScale : 1f);
                    var outline = _items[i].GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                }
                else if (_items[i].targetGraphic is Image image)
                {
                    image.color = selected ? _selectedColor : _normalColor;
                }
            }
        }
    }
}
