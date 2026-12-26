using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ConvoyGroup = Faction.ConvoyGroup;

namespace RexCL.MotorPool
{
    // The game's Ground Forces box only has room for its four platoon rows above the funds lines. The single vehicles
    // go in a box of their own beside it, the same height and style, with a list that scrolls inside it.
    internal static class SidePanel
    {
        private const string PanelName = "RexCL_MotorPoolPanel";
        private const float Width = 470f, Gap = 12f, TitleHeight = 40f, Margin = 8f, BarWidth = 4f;

        private static readonly AccessTools.FieldRef<ConvoyPurchaseOption, ConvoyGroup> groupRef =
            AccessTools.FieldRefAccess<ConvoyPurchaseOption, ConvoyGroup>("convoyGroup");
        private static readonly AccessTools.FieldRef<ContributeToFaction, TMP_Text> styleRef =
            AccessTools.FieldRefAccess<ContributeToFaction, TMP_Text>("currentFunds");
        private static readonly AccessTools.FieldRef<ContributeToFaction, FactionHQ> hqRef =
            AccessTools.FieldRefAccess<ContributeToFaction, FactionHQ>("localHq");
        private static readonly AccessTools.FieldRef<ConvoyPurchaseOption, Image> iconRef =
            AccessTools.FieldRefAccess<ConvoyPurchaseOption, Image>("icon");
        private static readonly AccessTools.FieldRef<ContributeToFaction, System.Collections.Generic.List<ConvoyPurchaseOption>> optionsRef =
            AccessTools.FieldRefAccess<ContributeToFaction, System.Collections.Generic.List<ConvoyPurchaseOption>>("convoyOptions");

        public static void Hide(Transform rows)
        {
            var panel = rows != null && rows.parent != null ? rows.parent.Find(PanelName) : null;
            if (panel != null) panel.gameObject.SetActive(false);
        }

        public static void Fill(ContributeToFaction screen, Transform rows)
        {
            var box = rows != null ? rows.parent as RectTransform : null;   // the Ground Forces box
            if (box == null) return;

            var content = Ensure(screen, box);
            content.parent.parent.gameObject.SetActive(true);
            foreach (Transform old in content) Object.Destroy(old.gameObject);

            // Move every single vehicle row the game just made out of the small box into ours.
            var options = rows.GetComponentsInChildren<ConvoyPurchaseOption>(true);
            var hq = hqRef(screen);
            foreach (var option in options)
            {
                var group = groupRef(option);
                if (!Catalog.IsOurs(group)) continue;
                var ship = group.Constituents.Count > 0 ? group.Constituents[0].Type as ShipDefinition : null;
                if (ship != null)
                {
                    // Only ships this mission has a sea lane for: no spot big enough, no row.
                    if (hq == null || !Naval.Offered(hq.faction, ship))
                    {
                        optionsRef(screen)?.Remove(option);   // the screen rechecks every row's cooldown every 5 seconds
                        Object.Destroy(option.gameObject);
                        continue;
                    }
                    var image = iconRef(option);
                    if (image != null) image.preserveAspect = true;
                }
                option.transform.SetParent(content, false);
            }

            var scroll = content.parent.GetComponent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private static Transform Ensure(ContributeToFaction screen, RectTransform box)
        {
            var existing = box.Find(PanelName);
            if (existing != null) return existing.Find("View/Rows");

            var panel = Rect(PanelName, box);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.sizeDelta = new Vector2(Width, 0f);
            panel.anchoredPosition = new Vector2(Gap, 0f);
            var background = panel.gameObject.AddComponent<Image>();
            var boxImage = box.GetComponent<Image>();
            if (boxImage != null)
            {
                background.sprite = boxImage.sprite;
                background.type = boxImage.type;
                background.color = boxImage.color;
                background.material = boxImage.material;
                background.pixelsPerUnitMultiplier = boxImage.pixelsPerUnitMultiplier;
            }
            else background.color = new Color(0f, 0f, 0f, 0.85f);

            var title = Rect("Title", panel);
            title.anchorMin = new Vector2(0f, 1f);
            title.anchorMax = new Vector2(1f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.sizeDelta = new Vector2(-2f * Margin, TitleHeight);
            title.anchoredPosition = Vector2.zero;
            var text = title.gameObject.AddComponent<TextMeshProUGUI>();
            var style = styleRef(screen);
            if (style != null)
            {
                text.font = style.font;
                text.fontSharedMaterial = style.fontSharedMaterial;
                text.color = style.color;
            }
            text.fontSize = 20f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = "SINGLE UNITS";

            var view = Rect("View", panel);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(Margin, Margin);
            view.offsetMax = new Vector2(-Margin, -TitleHeight);
            view.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // lets the mouse wheel work between rows
            view.gameObject.AddComponent<RectMask2D>();

            var content = Rect("Rows", view);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(-(BarWidth + 6f), 0f);
            content.anchoredPosition = new Vector2(-(BarWidth + 6f) / 2f, 0f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 0f;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = Bar(view);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        private static Scrollbar Bar(RectTransform view)
        {
            var bar = Rect("Bar", view);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.sizeDelta = new Vector2(BarWidth, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);

            var handle = Rect("Handle", bar);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.sizeDelta = Vector2.zero;
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(1f, 1f, 1f, 0.35f);

            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
