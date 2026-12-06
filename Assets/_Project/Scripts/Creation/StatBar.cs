using TMPro;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>Label + horizontal fill bar (fill = child RectTransform stretched by anchorMax.x).</summary>
    public sealed class StatBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _value;
        [SerializeField] private RectTransform _fill;

        public void Set(string label, string value, float fill01)
        {
            if (_label != null) _label.text = label;
            if (_value != null) _value.text = value;
            if (_fill != null)
            {
                var max = _fill.anchorMax;
                max.x = Mathf.Clamp01(fill01);
                _fill.anchorMax = max;
            }
        }
    }
}
