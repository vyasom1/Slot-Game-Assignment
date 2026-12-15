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
        [SerializeField] private int fontSize = 18;
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private Color multiplierColor = new Color(0.96f, 0.77f, 0.26f);
        [SerializeField] private float rowSpacing = 4f;
        [SerializeField] private float iconSize = 22f;
        [SerializeField] private float multiplierWidth = 48f;

        public void Configure(Font font, int fontSize, Color textColor, Color multiplierColor)
        {
            if (font != null)
                this.font = font;
            this.fontSize = fontSize;
            this.textColor = textColor;
            this.multiplierColor = multiplierColor;
        }

        /// <summary>(Re)creates one row per configured symbol. Safe to call again.</summary>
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

            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.spacing = rowSpacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            for (int i = 0; i < config.Symbols.Count; i++)
                CreateRow(config.Symbols[i]);
        }

        private void CreateRow(SlotSymbol symbol)
        {
            var rowGo = new GameObject("Row_" + symbol.Id, typeof(RectTransform));
            rowGo.transform.SetParent(transform, false);

            var rowLayout = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(2, 2, 0, 0);
            rowLayout.spacing = 6f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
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

            // Multiplier comes straight from the same SlotSymbol the rules use.
            Text multiplierText = CreateText(rowGo.transform, "x" + symbol.PayoutMultiplier, multiplierColor, TextAnchor.MiddleRight);
            var multiplierFit = multiplierText.gameObject.AddComponent<LayoutElement>();
            multiplierFit.minWidth = multiplierWidth;
            multiplierFit.preferredWidth = multiplierWidth;
            multiplierFit.flexibleWidth = 0f;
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
