using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RexCL.MotorPool
{
    // A FACTORIES box to the left of the Contribute dialog: one row per factory of your side, the game's own dropdown
    // style to pick what the chosen factory builds (or funds), and a second dropdown to send vehicles out of stock for free.
    internal static class FactoryPanel
    {
        private const string PanelName = "RexCL_FactoryOrdersPanel";
        private const float Width = 470f, Gap = 12f, TitleHeight = 40f, Margin = 8f, BarWidth = 4f, RowHeight = 42f,
                             Line = 32f, Label = 20f, SendWidth = 110f;
        private const float Bottom = Margin + Line + 4f + Label + 6f + Line + 4f + Label + 8f;   // everything under the rows

        private static readonly AccessTools.FieldRef<ContributeToFaction, TMP_Text> styleRef =
            AccessTools.FieldRefAccess<ContributeToFaction, TMP_Text>("currentFunds");
        private static readonly AccessTools.FieldRef<ContributeToFaction, FactionHQ> hqRef =
            AccessTools.FieldRefAccess<ContributeToFaction, FactionHQ>("localHq");
        private static readonly AccessTools.FieldRef<ContributeToFaction, TMP_Dropdown> dropdownRef =
            AccessTools.FieldRefAccess<ContributeToFaction, TMP_Dropdown>("aircraftDropdown");
        private static readonly AccessTools.FieldRef<ContributeToFaction, Button> confirmRef =
            AccessTools.FieldRefAccess<ContributeToFaction, Button>("giveVehicleConfirm");

        public static void Show(ContributeToFaction screen)
        {
            var existing = screen.transform.Find(PanelName);
            if (!Factories.Active)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }
            var hq = hqRef(screen);
            var records = Factories.For(hq);
            var board = existing != null ? existing.GetComponent<Board>() : Build(screen);
            board.gameObject.SetActive(true);
            board.Fill(hq, records);
        }

        private static Board Build(ContributeToFaction screen)
        {
            var root = (RectTransform)screen.transform;
            var style = styleRef(screen);

            var panel = Rect(PanelName, root);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.sizeDelta = new Vector2(Width, 0f);
            panel.anchoredPosition = new Vector2(-Gap, 0f);
            var background = panel.gameObject.AddComponent<Image>();
            var rootImage = root.GetComponent<Image>();
            if (rootImage != null)
            {
                background.sprite = rootImage.sprite;
                background.type = rootImage.type;
                background.color = rootImage.color;
                background.material = rootImage.material;
                background.pixelsPerUnitMultiplier = rootImage.pixelsPerUnitMultiplier;
            }
            else background.color = new Color(0f, 0f, 0f, 0.85f);

            var title = Text("Title", panel, style, 20f, TextAlignmentOptions.Center);
            Place(title.rectTransform, 1f, TitleHeight, 0f);
            title.text = "FACTORIES";

            var view = Rect("View", panel);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(Margin, Bottom);
            view.offsetMax = new Vector2(-Margin, -TitleHeight);
            view.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // lets the mouse wheel work between rows
            view.gameObject.AddComponent<RectMask2D>();

            var rows = Rect("Rows", view);
            rows.anchorMin = new Vector2(0f, 1f);
            rows.anchorMax = new Vector2(1f, 1f);
            rows.pivot = new Vector2(0.5f, 1f);
            rows.sizeDelta = new Vector2(-(BarWidth + 6f), 0f);
            rows.anchoredPosition = new Vector2(-(BarWidth + 6f) / 2f, 0f);
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 2f;
            var fitter = rows.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = rows;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = Bar(view);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            // From the bottom up: stock dropdown and SEND, its label, the factory order dropdown, its label.
            float y = Margin;
            var stock = Dropdown(screen, panel, "Stock");
            if (stock != null) Place((RectTransform)stock.transform, 0f, Line, y, SendWidth + 6f);
            var send = SendButton(screen, panel);
            if (send != null)
            {
                var rect = (RectTransform)send.transform;
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(1f, 0f);
                rect.sizeDelta = new Vector2(SendWidth, Line);
                rect.anchoredPosition = new Vector2(-Margin, y);
            }
            y += Line + 4f;
            var stockHint = Text("StockHint", panel, style, 14f, TextAlignmentOptions.Left);
            Place(stockHint.rectTransform, 0f, Label, y);
            stockHint.text = "Send out from stock, free:";
            y += Label + 6f;
            var order = Dropdown(screen, panel, "Order");
            if (order != null) Place((RectTransform)order.transform, 0f, Line, y);
            y += Line + 4f;
            var hint = Text("Hint", panel, style, 14f, TextAlignmentOptions.Left);
            Place(hint.rectTransform, 0f, Label, y);
            hint.text = "Orders for the factory picked above:";

            var board = panel.gameObject.AddComponent<Board>();
            board.Rows = rows;
            board.OrderBox = order;
            board.StockBox = stock;
            board.Send = send;
            board.Hint = hint;
            board.Style = style;
            return board;
        }

        // A copy of the game's aircraft dropdown, with the game's own listener left behind.
        private static TMP_Dropdown Dropdown(ContributeToFaction screen, Transform parent, string name)
        {
            var source = dropdownRef(screen);
            if (source == null) return null;
            var copy = Object.Instantiate(source.gameObject, parent, false);
            copy.name = name;
            copy.SetActive(true);
            var dropdown = copy.GetComponent<TMP_Dropdown>();
            dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
            var element = copy.GetComponent<LayoutElement>();
            if (element != null) element.ignoreLayout = true;
            return dropdown;
        }

        // A copy of the game's confirm button, relabelled.
        private static Button SendButton(ContributeToFaction screen, Transform parent)
        {
            var source = confirmRef(screen);
            if (source == null) return null;
            var copy = Object.Instantiate(source.gameObject, parent, false);
            copy.name = "Send";
            copy.SetActive(true);
            var button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            foreach (var label in copy.GetComponentsInChildren<TMP_Text>(true)) label.text = "SEND";
            foreach (var label in copy.GetComponentsInChildren<UnityEngine.UI.Text>(true)) label.text = "SEND";
            var element = copy.GetComponent<LayoutElement>();
            if (element != null) element.ignoreLayout = true;
            return button;
        }

        // Full width (less the margins and any room kept free on the right), anchored at the top or bottom.
        private static void Place(RectTransform rect, float top, float height, float y, float rightRoom = 0f)
        {
            rect.anchorMin = new Vector2(0f, top);
            rect.anchorMax = new Vector2(1f, top);
            rect.pivot = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(-2f * Margin - rightRoom, height);
            rect.anchoredPosition = new Vector2(Margin, top > 0.5f ? -y : y);
        }

        // Keeps the rows' text current while the box is open and passes the dropdowns' picks on.
        internal sealed class Board : MonoBehaviour
        {
            public RectTransform Rows;
            public TMP_Dropdown OrderBox, StockBox;
            public Button Send;
            public TMP_Text Hint, Style;

            private FactionHQ hq;
            private List<Factories.Record> records = new List<Factories.Record>();
            private readonly List<(Image back, TMP_Text text)> rowParts = new List<(Image, TMP_Text)>();
            private readonly List<VehicleDefinition> stock = new List<VehicleDefinition>();
            private string stockKey;
            private int selected;
            private float nextRefresh;

            public void Fill(FactionHQ side, List<Factories.Record> list)
            {
                hq = side;
                var keep = selected >= 0 && selected < records.Count ? records[selected] : null;
                records = list;
                selected = Mathf.Max(0, records.IndexOf(keep));

                foreach (Transform old in Rows) Destroy(old.gameObject);
                rowParts.Clear();
                for (int i = 0; i < records.Count; i++) rowParts.Add(MakeRow(i));
                if (records.Count == 0) Note("No factories on your side in this mission.");

                if (OrderBox != null)
                {
                    OrderBox.onValueChanged.RemoveAllListeners();
                    OrderBox.onValueChanged.AddListener(Pick);
                }
                if (Send != null)
                {
                    Send.onClick.RemoveAllListeners();
                    Send.onClick.AddListener(SendOut);
                }
                stockKey = null;
                Select(selected);
            }

            private void Note(string message)
            {
                var row = Rect("Note", Rows);
                row.sizeDelta = new Vector2(0f, RowHeight);
                var text = Text("Text", row, Style, 15f, TextAlignmentOptions.MidlineLeft);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(8f, 0f);
                text.rectTransform.offsetMax = new Vector2(-8f, 0f);
                text.text = message;
            }

            private (Image, TMP_Text) MakeRow(int index)
            {
                var row = Rect("Row", Rows);
                row.sizeDelta = new Vector2(0f, RowHeight);
                var back = row.gameObject.AddComponent<Image>();
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = back;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.4f, 1.4f, 1.4f, 1f);
                colors.pressedColor = new Color(1.8f, 1.8f, 1.8f, 1f);
                colors.colorMultiplier = 1f;
                button.colors = colors;
                button.onClick.AddListener(() => Select(index));

                var text = Text("Text", row, Style, 15f, TextAlignmentOptions.MidlineLeft);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(8f, 2f);
                text.rectTransform.offsetMax = new Vector2(-8f, -2f);
                text.richText = true;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                return (back, text);
            }

            private void Select(int index)
            {
                if (OrderBox != null) OrderBox.interactable = records.Count > 0;
                if (records.Count == 0)
                {
                    if (OrderBox != null) { OrderBox.ClearOptions(); OrderBox.AddOptions(new List<string> { "No factory to give orders to" }); }
                    if (Hint != null) Hint.text = "Orders for the factory picked above:";
                    Refresh();
                    return;
                }
                selected = Mathf.Clamp(index, 0, records.Count - 1);
                var record = records[selected];
                if (OrderBox != null)
                {
                    OrderBox.ClearOptions();
                    OrderBox.AddOptions(record.Options.Select(o => o.Label).ToList());
                    OrderBox.SetValueWithoutNotify(Factories.Current(record));
                    OrderBox.RefreshShownValue();
                }
                if (Hint != null) Hint.text = "Orders for " + record.Name + ":";
                Refresh();
            }

            private void Pick(int index)
            {
                if (selected < 0 || selected >= records.Count) return;
                try { Factories.Apply(records[selected], index); }
                catch (System.Exception e) { Fail(e); return; }
                if (OrderBox != null) OrderBox.SetValueWithoutNotify(Factories.Current(records[selected]));
                Refresh();
            }

            private void SendOut()
            {
                if (StockBox == null || StockBox.value < 0 || StockBox.value >= stock.Count) return;
                try { Delivery.SendFromStock(hq, stock[StockBox.value]); }
                catch (System.Exception e) { Fail(e); return; }
                stockKey = null;
                Refresh();
            }

            private void Fail(System.Exception e)
            {
                Factories.Broken = true;
                Plugin.Log.LogError("Factory orders switched off after an error: " + e);
                gameObject.SetActive(false);
            }

            private void Update()
            {
                if (Time.unscaledTime < nextRefresh) return;
                Refresh();
            }

            private void Refresh()
            {
                nextRefresh = Time.unscaledTime + 1f;
                if (!Factories.Active) { gameObject.SetActive(false); return; }
                for (int i = 0; i < records.Count && i < rowParts.Count; i++)
                {
                    var (back, text) = rowParts[i];
                    back.color = i == selected ? new Color(1f, 1f, 1f, 0.18f) : new Color(1f, 1f, 1f, 0.05f);
                    text.text = $"<b>{records[i].Name}</b>\n<size=13><alpha=#B4>{Status(records[i])}</size>";
                }
                RefreshStock();
            }

            // The vehicles in the side's stock, rebuilt only when the counts change and the list is closed.
            private void RefreshStock()
            {
                if (StockBox == null || StockBox.IsExpanded) return;
                var counts = new List<(VehicleDefinition def, int count)>();
                if (hq != null)
                    foreach (var entry in hq.VehicleSupply)
                        if (entry.Key != null && entry.Value.Count > 0) counts.Add((entry.Key, entry.Value.Count));
                counts.Sort((a, b) => string.CompareOrdinal(a.def.unitName, b.def.unitName));
                bool depot = Delivery.HasDepot(hq);
                string key = (depot ? "d" : "n") + string.Join(",", counts.Select(c => c.def.jsonKey + ":" + c.count));
                if (key == stockKey) return;
                stockKey = key;

                var keep = StockBox.value >= 0 && StockBox.value < stock.Count ? stock[StockBox.value] : null;
                stock.Clear();
                stock.AddRange(counts.Select(c => c.def));
                StockBox.ClearOptions();
                if (counts.Count == 0)
                    StockBox.AddOptions(new List<string> { "Nothing in stock" });
                else
                    StockBox.AddOptions(counts.Select(c => $"{c.def.unitName}: {c.count} in stock").ToList());
                StockBox.SetValueWithoutNotify(Mathf.Max(0, stock.IndexOf(keep)));
                StockBox.RefreshShownValue();
                StockBox.interactable = counts.Count > 0;
                if (Send != null) Send.interactable = counts.Count > 0 && depot;
            }

            private static string Status(Factories.Record record)
            {
                var factory = record.Factory;
                var unit = factory != null ? factory.attachedUnit : null;
                if (unit == null || unit.disabled) return "Destroyed";
                if (unit.NetworkHQ != record.Owner) return "Lost to the enemy";
                if (record.Funds) return $"On funds, {UnitConverter.ValueReading(Factories.FundsPerMinute(record))} a minute";
                if (factory.factoryType == Factory.FactoryType.None || factory.productionUnit == null) return "Idle";
                string order = factory.productionUnit == record.Original ? " (mission order)" : "";
                return $"Building {factory.productionUnit.unitName}{order}, next in {Factories.Clock(factory.GetNextProduction(true))}";
            }
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_Text style, float size, TextAlignmentOptions align)
        {
            var rect = Rect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (style != null)
            {
                text.font = style.font;
                text.fontSharedMaterial = style.fontSharedMaterial;
                text.color = style.color;
            }
            text.fontSize = size;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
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
