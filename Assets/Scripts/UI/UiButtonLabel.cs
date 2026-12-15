using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Gives a button's text label the same normal / hover / disabled states as
    /// the button background. uGUI's ColorTint transition only tints the target
    /// graphic, so the label needs this small companion.
    /// </summary>
    public sealed class UiButtonLabel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Text label;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color hoverColor = Color.white;
        [SerializeField] private Color disabledColor = new Color(0.78f, 0.8f, 0.85f);

        private Selectable selectable;
        private bool pointerOver;

        public void Configure(Text label, Color normalColor, Color hoverColor, Color disabledColor)
        {
            if (label != null)
                this.label = label;
            this.normalColor = normalColor;
            this.hoverColor = hoverColor;
            this.disabledColor = disabledColor;
        }

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (label == null)
                label = GetComponentInChildren<Text>();
        }

        private void OnEnable()
        {
            Apply();
        }

        // Keeps the label in sync when interactable changes from code.
        private void Update()
        {
            Apply();
        }

        private void Apply()
        {
            if (selectable == null || label == null)
                return;

            Color target = !selectable.interactable
                ? disabledColor
                : pointerOver ? hoverColor : normalColor;

            if (label.color != target)
                label.color = target;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerOver = true;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerOver = false;
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            Apply();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            Apply();
        }
    }
}
