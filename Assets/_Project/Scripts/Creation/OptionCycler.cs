using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealmWardens.Creation
{
    /// <summary>"Title   ◀ value ▶" row for stepping through appearance parts.</summary>
    public sealed class OptionCycler : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _value;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;

        /// <summary>-1 or +1.</summary>
        public event Action<int> Stepped;

        private void Awake()
        {
            if (_previous != null) _previous.onClick.AddListener(() => Stepped?.Invoke(-1));
            if (_next != null) _next.onClick.AddListener(() => Stepped?.Invoke(+1));
        }

        public void Set(string title, string value, bool interactable)
        {
            if (_title != null) _title.text = title;
            if (_value != null) _value.text = value;
            if (_previous != null) _previous.interactable = interactable;
            if (_next != null) _next.interactable = interactable;
        }
    }
}
