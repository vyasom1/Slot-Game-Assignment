using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Builds the compact paytable directly from <see cref="SlotGameConfig"/>,
    /// so displayed payouts always match the values used by the game rules.
    /// </summary>
    public sealed class PaytableView : MonoBehaviour
    {
        [SerializeField] private Font font;
        [SerializeField] private int fontSize = 20;
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private Color multiplierColor = new Color(0.96f, 0.77f, 0.26f);
        [SerializeField] private float rowSpacing = 12f;
        [SerializeField] private float iconSize = 26f;
        [SerializeField] private float multiplierWidth = 56f;
        [SerializeField, Tooltip("Internal padding inside the paytable panel.")]
        private Vector2 panelPadding = new Vector2(16f, 14f);

        public void Configure(Font font, int fontSize, Color textColor, Color multiplierColor)
        {
            if (font != null)
                this.font = font;
            this.fontSize = fontSize;
            this.textColor = textColor;
            this.multiplierColor = multiplierColor;
        }

        /// <summary>(Re)creates the title and one row per configured symbol. Safe to call again.</summary>
        public void Build(SlotGameConfig config)
        {
            if (config == null)
                return;

            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            var layout = GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                layout = gameObject.AddComponent<VerticalLayoutGroup>();

            layout.padding = new RectOffset(
                (int)panelPadding.x, (int)panelPadding.x,
                (int)panelPadding.y, (int)panelPadding.y);
            layout.spacing = rowSpacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateTitle("PAYTABLE");

            for (int i = 0; i < config.Symbols.Count; i++)
                CreateRow(config.Symbols[i]);
        }

        private void CreateTitle(string text)
        {
            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(transform, false);

            var titleFit = titleGo.AddComponent<LayoutElement>();
            titleFit.preferredHeight = fontSize + 8f;
            titleFit.flexibleHeight = 0f;

            var titleText = titleGo.AddComponent<Text>();
            titleText.font = font;
            titleText.text = text;
            titleText.fontSize = fontSize + 4;
            titleText.color = multiplierColor;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.raycastTarget = false;
        }

        private void CreateRow(SlotSymbol symbol)
        {
            var rowGo = new GameObject("Row_" + symbol.Id, typeof(RectTransform));
            rowGo.transform.SetParent(transform, false);

            var rowLayout = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(8, 8, 4, 4);
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = false;

            // Symbol preview, same sprite the reels display.
            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(rowGo.transform, false);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = symbol.Sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = symbol.Sprite != null ? Color.white : new Color(0.6f, 0.63f, 0.7f);
            var iconFit = iconGo.AddComponent<LayoutElement>();
            iconFit.minWidth = iconSize;
            iconFit.preferredWidth = iconSize;
            iconFit.preferredHeight = iconSize;
            iconFit.flexibleWidth = 0f;

            Text nameText = CreateText(rowGo.transform, symbol.DisplayName, textColor, TextAnchor.MiddleLeft);
            var nameFit = nameText.gameObject.AddComponent<LayoutElement>();
            nameFit.flexibleWidth = 1f;

            // Multiplier: fixed width, right-aligned, kept inset from the panel's right edge
            // by the row's right padding so every multiplier lines up in a column.
            Text multiplierText = CreateText(rowGo.transform, "x" + symbol.PayoutMultiplier, multiplierColor, TextAnchor.MiddleRight);
            var multiplierFit = multiplierText.gameObject.AddComponent<LayoutElement>();
            multiplierFit.minWidth = multiplierWidth;
            multiplierFit.preferredWidth = multiplierWidth;
            multiplierFit.flexibleWidth = 0f;

            var rowFit = rowGo.AddComponent<LayoutElement>();
            rowFit.preferredHeight = iconSize + 12f;
            rowFit.flexibleHeight = 0f;
        }

        private Text CreateText(Transform parent, string value, Color color, TextAnchor alignment)
        {
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(parent, false);

            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
