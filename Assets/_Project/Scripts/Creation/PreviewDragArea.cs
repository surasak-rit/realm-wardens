using UnityEngine;
using UnityEngine.EventSystems;

namespace RealmWardens.Creation
{
    /// <summary>Transparent UI area over the 3D preview: drag left/right to turn the character.</summary>
    public sealed class PreviewDragArea : MonoBehaviour, IDragHandler
    {
        [SerializeField] private PreviewStage _stage;

        public void OnDrag(PointerEventData eventData)
        {
            if (_stage != null) _stage.Rotate(eventData.delta.x);
        }
    }
}
