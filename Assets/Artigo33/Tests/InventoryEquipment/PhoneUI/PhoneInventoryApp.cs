using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33.Tests.InventoryEquipment
{
    internal sealed class PhoneInventoryApp
    {
        enum Section { Available, Equipped, Stored, Equipment }
        static readonly string[] Titles = { "Disponíveis", "Equipados", "Guardados", "Equip." };
        readonly InventoryController inventory;
        readonly EquipmentController equipment;
        readonly List<InventoryEntry> entries = new();
        readonly List<RectTransform> pendingCardLayouts = new();
        readonly Stack<Section> history = new();
        Section section;
        Transform page;
        RectTransform content;
        string notice;
        ItemDefinition noticeItem;
        ItemDefinition pendingDrop;
        int dropQuantity = 1;
        bool dropBusy;

        internal PhoneInventoryApp(InventoryController inventory, EquipmentController equipment)
        {
            this.inventory = inventory;
            this.equipment = equipment;
            if (inventory.Online) inventory.Online.Changed += Reconcile;
        }

        void Reconcile()
        {
            if (page && page.gameObject.activeInHierarchy) Refresh();
        }

        async System.Threading.Tasks.Task Change(string action, ItemDefinition item, Section next)
        {
            var before = section;
            var current = page;
            bool accepted = await inventory.Online.Change(action, item);
            if (!current || current != page || !current.gameObject.activeInHierarchy || section != before) return;
            noticeItem = item;
            notice = accepted ? ActionMessage(action, item) : "O servidor não confirmou a alteração.";
            if (accepted && section != next) Select(next); else Refresh();
        }

        internal void Build(Transform parent)
        {
            page = parent;
            Icon(page, Glyph.Bag, Hex(0x6854fd), -155, 108, 64);
            var heading = Label(page, "Inventário", 34, 107, 288, 38, null, TextAlignmentOptions.Left, true);
            heading.overflowMode = TextOverflowModes.Truncate;
            history.Clear();
            section = Section.Available;
            Refresh();
        }

        internal bool Back()
        {
            if (history.Count == 0) return false;
            section = history.Pop();
            Refresh();
            return true;
        }

        void Select(Section next)
        {
            if (section == next) return;
            history.Push(section);
            section = next;
            Refresh();
        }

        void Refresh()
        {
            pendingCardLayouts.Clear();
            if (content)
            {
                content.gameObject.SetActive(false);
                Object.Destroy(content.gameObject);
            }

            content = Rect(page, "Conteúdo", 0, 425, 420, 850);
            var tabs = Panel(content, "Abas", 0, 197, 394, 62, 23, Hex(0x0b1029, .82f));
            const float tabWidth = 95f;
            const float tabStride = 98f;
            for (int i = 0; i < Titles.Length; i++)
            {
                var tab = (Section)i;
                var tile = Panel(tabs, Titles[i], (i - 1.5f) * tabStride, 31, tabWidth, 52, 16,
                    tab == section ? Hex(0x6956ed) : Color.clear);
                var title = Label(tile, Titles[i], 0, 26, tabWidth - 8, 14,
                    tab == section ? Color.white : Hex(0xc0c7e5));
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.overflowMode = TextOverflowModes.Truncate;
                Bind(tile, () => Select(tab));
            }

            if (!string.IsNullOrWhiteSpace(notice))
            {
                var toast = Panel(content, "Resultado da operação", 0, 263, 372, 54, 12, Hex(0x303655));
                if (noticeItem) DrawNoticeIcon(toast, noticeItem);
                var text = Label(toast, notice, noticeItem ? 20 : 0, 27, noticeItem ? 282 : 340, 14,
                    notice.StartsWith("O servidor", System.StringComparison.Ordinal)
                        ? Hex(0xff9b91) : Hex(0x91dfaa), TextAlignmentOptions.Left, true);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Truncate;
                text.maxVisibleLines = 2;
                text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, 42f);
            }

            if (pendingDrop)
            {
                BuildDropConfirmation();
                return;
            }

            inventory.GetEntries(entries);
            var filtered = new List<InventoryEntry>();
            if (section != Section.Equipment)
            {
                foreach (var entry in entries)
                    if ((entry.Equipped ? Section.Equipped : entry.Stored ? Section.Stored : Section.Available) == section)
                        filtered.Add(entry);
            }

            bool hasNotice = !string.IsNullOrWhiteSpace(notice);
            float listTop = hasNotice ? 326f : 259f;
            float listHeight = 780f - listTop;
            var viewport = Rect(content, "Lista rolável", 0, listTop + listHeight * .5f, 390, listHeight);
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = .12f;

            var list = new GameObject("Conteúdo da lista", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            list.layer = viewport.gameObject.layer;
            list.transform.SetParent(viewport, false);
            var listRect = (RectTransform)list.transform;
            listRect.anchorMin = new Vector2(0, 1);
            listRect.anchorMax = new Vector2(1, 1);
            listRect.pivot = new Vector2(.5f, 1);
            listRect.anchoredPosition = Vector2.zero;
            listRect.sizeDelta = Vector2.zero;

            var layout = list.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(7, 7, 8, 8);
            layout.spacing = 9;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = list.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = listRect;

            AddListLabel(list.transform, section == Section.Equipment
                ? "EQUIPAMENTO ATUAL" : section == Section.Available
                    ? $"DISPONÍVEIS  ·  {filtered.Count}" : $"{Titles[(int)section].ToUpperInvariant()}  ·  {filtered.Count}",
                16, Hex(0xb0b6d4), 22, true);

            if (section == Section.Equipment)
            {
                BuildEquipment(list.transform, entries);
                ResolveCardLayouts();
                return;
            }
            if (filtered.Count == 0)
            {
                AddListLabel(list.transform, "Nenhum item nesta categoria", 15, Hex(0xc3c9df), 52);
                return;
            }
            foreach (var entry in filtered) BuildItemCard(list.transform, entry);
            ResolveCardLayouts();
        }

        void BuildItemCard(Transform parent, InventoryEntry entry)
        {
            var item = entry.Item;
            var card = CreateCard(parent, item ? item.DisplayName : "Item");
            AddItemInformation(card, item, entry.Owned,
                entry.Equipped ? "Equipado" : entry.Stored ? "Guardado" : "Disponível");

            bool canEquip = item && (entry.Equipped || (!entry.Stored && item.Kind == Category.Weapon));
            if (!entry.Equipped && !entry.Stored)
            {
                var actions = CreateActionRow(card);
                if (canEquip)
                    AddAction(actions, "Equipar", Hex(0x6956ed), () =>
                    {
                        if (inventory.Online) _ = Change("equip", item, Section.Equipped);
                        else if (equipment.Equip(item)) { SetNotice(item, "Item equipado."); Select(Section.Equipped); }
                    });
                AddAction(actions, "Guardar", Hex(0x444d74), () =>
                {
                    if (inventory.Online) _ = Change("store", item, Section.Stored);
                    else if (inventory.SetStored(item, true)) { SetNotice(item, "Item guardado."); Select(Section.Stored); }
                });
                if (item && item.Droppable && inventory.Online)
                    AddAction(actions, "Soltar", Hex(0xa34a3d), () => { pendingDrop = item; dropQuantity = 1; Refresh(); });
            }
            else
            {
                var actions = CreateActionRow(card);
                if (entry.Equipped)
                    AddAction(actions, "Desequipar", Hex(0x6956ed), () =>
                    {
                        if (inventory.Online) _ = Change("unequip", item, Section.Available);
                        else if (equipment.Equipped == item && equipment.Unequip())
                        { SetNotice(item, "Equipamento desequipado."); Select(Section.Available); }
                    });
                else
                    AddAction(actions, "Retirar", Hex(0x444d74), () =>
                    {
                        if (inventory.Online) _ = Change("retrieve", item, Section.Available);
                        else if (inventory.SetStored(item, false)) { SetNotice(item, "Item retirado."); Select(Section.Available); }
                    });
            }
            FinalizeCard(card);
        }

        void BuildDropConfirmation()
        {
            var panel = Panel(content, "Confirmar drop", 0, 457, 366, 302, 22, Hex(0x25262c), Hex(0x1b1c21));
            Label(panel, "Soltar item", 0, 34, 318, 21, Hex(0xf4f4f0), TextAlignmentOptions.Center, true);
            var itemName = Label(panel, pendingDrop.DisplayName, 0, 80, 318, 17, Hex(0xabb0bc), TextAlignmentOptions.Center);
            itemName.textWrappingMode = TextWrappingModes.Normal;
            itemName.maxVisibleLines = 2;
            itemName.rectTransform.sizeDelta = new Vector2(itemName.rectTransform.sizeDelta.x, 40f);
            Label(panel, "Quantidade: " + dropQuantity, 0, 127, 300, 17, Hex(0xf4f4f0), TextAlignmentOptions.Center, true);
            var adjust = CreateActionRow(panel);
            PositionActionRow(adjust, 0, 169);
            AddAction(adjust, "−", Hex(0x444d74), () => { if (!dropBusy) { dropQuantity = Mathf.Max(1, dropQuantity - 1); Refresh(); } });
            AddAction(adjust, "+", Hex(0x444d74), () => { if (!dropBusy) { dropQuantity = Mathf.Min(inventory.Available(pendingDrop), dropQuantity + 1); Refresh(); } });
            var actions = CreateActionRow(panel);
            PositionActionRow(actions, 0, 229);
            AddAction(actions, dropBusy ? "Enviando…" : "Confirmar", Hex(0xa34a3d), () => { if (!dropBusy) _ = ConfirmDrop(); });
            AddAction(actions, "Cancelar", Hex(0x444d74), () => { if (!dropBusy) { pendingDrop = null; Refresh(); } });
        }

        async System.Threading.Tasks.Task ConfirmDrop()
        {
            var item = pendingDrop;
            if (!item || !inventory.Online || dropBusy) return;
            dropBusy = true;
            Refresh();
            string result;
            try
            {
                bool accepted = await inventory.Online.Drop(item, dropQuantity);
                result = accepted ? item.DisplayName + " solto no mundo." : "O servidor recusou o descarte.";
            }
            catch (System.Exception error) { result = "Falha ao soltar: " + error.GetType().Name; }
            finally { dropBusy = false; }
            if (item) SetNotice(item, result);
            pendingDrop = null;
            Refresh();
        }

        void BuildEquipment(Transform parent, List<InventoryEntry> all)
        {
            var slot = equipment ? equipment.Equipped : null;
            if (slot)
            {
                var equippedEntry = all.Find(e => e.Item == slot && e.Equipped);
                var card = CreateCard(parent, "Mão direita — arma");
                AddItemInformation(card, slot, equippedEntry.Item ? equippedEntry.Owned : 1, "Equipamento ativo");
                var actions = CreateActionRow(card);
                AddAction(actions, "Desequipar", Hex(0x6956ed), () =>
                {
                    if (inventory.Online) _ = Change("unequip", slot, Section.Equipment);
                    else if (equipment.Unequip()) { SetNotice(slot, "Equipamento desequipado."); Refresh(); }
                });
                FinalizeCard(card);
                return;
            }

            var candidate = all.Find(e => !e.Stored && e.Available > 0 && e.Item &&
                e.Item.Kind == Category.Weapon && e.Item.Prefab);
            if (!candidate.Item)
            {
                AddListLabel(parent, "Nenhum equipamento disponível", 15, Hex(0xc3c9df), 52);
                return;
            }

            var available = CreateCard(parent, "Mão direita — arma");
            AddItemInformation(available, candidate.Item, candidate.Owned, "Slot disponível");
            var equipAction = CreateActionRow(available);
            AddAction(equipAction, "Equipar", Hex(0x6956ed), () =>
            {
                if (inventory.Online) _ = Change("equip", candidate.Item, Section.Equipment);
                else if (equipment.Equip(candidate.Item)) { SetNotice(candidate.Item, "Item equipado."); Refresh(); }
            });
            FinalizeCard(available);
        }

        static RectTransform CreateCard(Transform parent, string objectName)
        {
            var card = Panel(parent, "Item " + objectName, 0, 0, 376, 100, 18, Hex(0x303655), Hex(0x242a45));
            card.anchorMin = new Vector2(0, 1);
            card.anchorMax = new Vector2(1, 1);
            card.pivot = new Vector2(.5f, 1);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(0, 0);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(13, 13, 12, 12);
            layout.spacing = 9;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var size = card.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 100;
            size.preferredHeight = -1;
            size.flexibleHeight = 0;
            return card;
        }

        static void AddItemInformation(Transform card, ItemDefinition item, int quantity, string state)
        {
            var rowObject = new GameObject("Ícone e informações", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowObject.layer = card.gameObject.layer;
            rowObject.transform.SetParent(card, false);
            var row = rowObject.GetComponent<HorizontalLayoutGroup>();
            row.spacing = 12;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var rowSize = rowObject.AddComponent<LayoutElement>();
            rowSize.minHeight = 64;
            rowSize.preferredHeight = -1;

            var icon = Panel(rowObject.transform, "Ícone", 0, 0, 64, 64, 14, Hex(0x444d74));
            var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
            iconLayout.minWidth = iconLayout.preferredWidth = 64;
            iconLayout.minHeight = iconLayout.preferredHeight = 64;
            DrawIcon(icon, item);

            var detailsObject = new GameObject("Detalhes do item", typeof(RectTransform), typeof(VerticalLayoutGroup));
            detailsObject.layer = card.gameObject.layer;
            detailsObject.transform.SetParent(rowObject.transform, false);
            var detailsLayout = detailsObject.GetComponent<VerticalLayoutGroup>();
            detailsLayout.spacing = 2;
            detailsLayout.childControlWidth = true;
            detailsLayout.childControlHeight = true;
            detailsLayout.childForceExpandWidth = true;
            detailsLayout.childForceExpandHeight = false;
            var flexible = detailsObject.AddComponent<LayoutElement>();
            flexible.flexibleWidth = 1;

            AddListLabel(detailsObject.transform, item ? item.DisplayName : "Item", 17, Color.white, 23, true, 3);
            AddListLabel(detailsObject.transform, item ? item.Description : "", 14, Hex(0xc3c9df), 20, false, 5);
            string category = item ? item.CategoryLabel : "Item";
            AddListLabel(detailsObject.transform, $"{category}  ·  Quantidade {Mathf.Max(0, quantity)}  ·  {state}",
                13, Hex(0xb0b6d4), 19, false, 3);
        }

        static void DrawIcon(Transform parent, ItemDefinition item)
        {
            var rect = Rect(parent, "Ícone individual", 0, 32, 50, 50);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = item ? item.Icon : null;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = false;
            if (!image.sprite) Symbol(parent, Glyph.Bag, 0, 32, 40, Hex(0xc0c7e5));
        }

        static void DrawNoticeIcon(Transform parent, ItemDefinition item)
        {
            var icon = Rect(parent, "Ícone da notificação", -157, 20, 28, 28);
            var image = icon.gameObject.AddComponent<Image>();
            image.sprite = item ? item.Icon : null;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (!image.sprite) Symbol(parent, Glyph.Bag, -157, 20, 24, Hex(0xc0c7e5));
        }

        static RectTransform CreateActionRow(Transform parent)
        {
            var row = new GameObject("Ações do item", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = parent.gameObject.layer;
            row.transform.SetParent(parent, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var element = row.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 46;
            return row.GetComponent<RectTransform>();
        }

        static void PositionActionRow(RectTransform row, float x, float y)
        {
            row.anchorMin = row.anchorMax = new Vector2(.5f, 1);
            row.pivot = new Vector2(.5f, 1);
            row.anchoredPosition = new Vector2(x, -y);
            row.sizeDelta = new Vector2(Mathf.Min(320f, row.parent.GetComponent<RectTransform>().rect.width - 24f), 46f);
        }

        static void AddAction(Transform parent, string label, Color tint, System.Action action)
        {
            var rect = Panel(parent, label, 0, 0, 120, 46, 13, tint);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 46;
            element.flexibleWidth = 1;
            Bind(rect, action);
            var text = Label(rect, label, 0, 23, 112, 15, Color.white, TextAlignmentOptions.Center, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
        }

        static TextMeshProUGUI AddListLabel(Transform parent, string value, float fontSize, Color color,
            float minimumHeight, bool bold = false, int maxLines = 3)
        {
            var label = Label(parent, value, 0, 0, 340, fontSize, color, TextAlignmentOptions.Left, bold);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.maxVisibleLines = maxLines;
            var fitter = label.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var element = label.gameObject.AddComponent<LayoutElement>();
            element.minHeight = minimumHeight;
            element.flexibleWidth = 1;
            return label;
        }

        void FinalizeCard(RectTransform card)
        {
            var element = card.GetComponent<LayoutElement>();
            if (!element) element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 100;
            element.preferredHeight = -1;
            element.flexibleHeight = 0;
            pendingCardLayouts.Add(card);
        }

        void ResolveCardLayouts()
        {
            // Resolve once after the full list is built so every item measures against its final width.
            Canvas.ForceUpdateCanvases();
            foreach (var card in pendingCardLayouts)
            {
                if (!card) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                var element = card.GetComponent<LayoutElement>();
                float preferred = LayoutUtility.GetPreferredHeight(card);
                if (float.IsNaN(preferred) || float.IsInfinity(preferred)) preferred = 0;
                element.minHeight = element.preferredHeight = Mathf.Max(116f, preferred);
                LayoutRebuilder.MarkLayoutForRebuild(card);
            }
            Canvas.ForceUpdateCanvases();
            pendingCardLayouts.Clear();
        }

        void SetNotice(ItemDefinition item, string text)
        {
            noticeItem = item;
            notice = text;
        }

        static string ActionMessage(string action, ItemDefinition item)
        {
            string name = item ? item.DisplayName : "item";
            return action switch
            {
                "equip" => name + " equipado.",
                "unequip" => name + " desequipado.",
                "store" => name + " guardado.",
                "retrieve" => name + " retirado.",
                _ => name + " atualizado."
            };
        }
    }
}
