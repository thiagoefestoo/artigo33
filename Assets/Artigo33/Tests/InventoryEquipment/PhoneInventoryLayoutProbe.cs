#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Artigo33.Tests.InventoryEquipment
{
    /// <summary>In-memory layout probe; uses unique temporary item IDs and removes its local preference keys.</summary>
    public static class PhoneInventoryLayoutProbe
    {
        [MenuItem("ARTIGO33/QA/Validate inventory phone layout")]
        public static void Run()
        {
            var idPrefix = "qa.layout." + Guid.NewGuid().ToString("N") + ".";
            var root = new GameObject("Inventory layout probe", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(420, 850);
            scaler.matchWidthOrHeight = .5f;
            var page = new GameObject("Inventory page", typeof(RectTransform));
            page.transform.SetParent(root.transform, false);
            var pageRect = (RectTransform)page.transform;
            pageRect.anchorMin = Vector2.zero;
            pageRect.anchorMax = Vector2.one;
            pageRect.sizeDelta = Vector2.zero;

            var owner = new GameObject("In-memory inventory", typeof(InventoryController), typeof(EquipmentController));
            var inventory = owner.GetComponent<InventoryController>();
            var items = new ItemDefinition[12];
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    var item = ScriptableObject.CreateInstance<ItemDefinition>();
                    items[i] = item;
                    var serialized = new SerializedObject(item);
                    serialized.FindProperty("id").stringValue = idPrefix + i;
                    serialized.FindProperty("displayName").stringValue = i % 2 == 0
                        ? $"Item urbano {i + 1}"
                        : $"Item urbano de teste com nome deliberadamente extenso {i + 1}";
                    serialized.FindProperty("description").stringValue = i % 3 == 0
                        ? "Descrição curta para conferir o alinhamento do card."
                        : "Descrição de teste longa para verificar quebra de linha, altura dinâmica, limite de linhas e rolagem sem invadir o ícone, a categoria, a quantidade ou os botões do item.";
                    serialized.FindProperty("category").enumValueIndex = (int)Category.Other;
                    serialized.FindProperty("maxStack").intValue = 10;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    if (!inventory.Add(item, 1)) throw new InvalidOperationException("Não foi possível preparar item temporário.");
                }
                for (int i = 0; i < 3; i++)
                    if (!inventory.SetStored(items[i], true)) throw new InvalidOperationException("Não foi possível preparar aba Guardados.");

                var app = new PhoneInventoryApp(inventory, owner.GetComponent<EquipmentController>());
                app.Build(page.transform);
                ForceLayout(root.transform);
                var scroll = page.GetComponentsInChildren<ScrollRect>(true).FirstOrDefault(s => s.gameObject.activeInHierarchy);
                Require(scroll && scroll.content && scroll.viewport, "ScrollRect presente");
                var cards = scroll.content.Cast<Transform>().Where(t => t.name.StartsWith("Item ", StringComparison.Ordinal)).ToArray();
                Require(cards.Length == 9, "múltiplos itens disponíveis");
                Require(scroll.content.rect.height > scroll.viewport.rect.height, "rolagem para lista extensa");
                RequireNoCardOverlaps(cards);
                RequireTabsFit(page.transform);

                ClickTab(page.transform, "Equipados");
                ForceLayout(root.transform);
                Require(page.GetComponentsInChildren<TextMeshProUGUI>(true).Any(t => t.gameObject.activeInHierarchy && t.text == "Nenhum item nesta categoria"), "aba Equipados vazia");
                ClickTab(page.transform, "Guardados");
                ForceLayout(root.transform);
                scroll = page.GetComponentsInChildren<ScrollRect>(true).FirstOrDefault(s => s.gameObject.activeInHierarchy);
                cards = scroll.content.Cast<Transform>().Where(t => t.name.StartsWith("Item ", StringComparison.Ordinal)).ToArray();
                Require(cards.Length == 3, "aba Guardados com múltiplos itens");
                RequireNoCardOverlaps(cards);
                ClickTab(page.transform, "Equip.");
                ForceLayout(root.transform);
                Require(page.GetComponentsInChildren<TextMeshProUGUI>(true).Any(t => t.gameObject.activeInHierarchy && t.text == "Nenhum equipamento disponível"), "aba de equipamento sem item elegível");
                Debug.Log("A33_INVENTORY_LAYOUT_OK: 12 fixtures temporários; 9 disponíveis; 3 guardados; abas e rolagem validadas.");
            }
            finally
            {
                foreach (var item in items)
                {
                    if (!item) continue;
                    PlayerPrefs.DeleteKey("A33.Inventory." + item.Id + ".count");
                    PlayerPrefs.DeleteKey("A33.Inventory." + item.Id + ".count.stored");
                    PlayerPrefs.DeleteKey("A33.Inventory." + item.Id + ".equipped");
                    UnityEngine.Object.DestroyImmediate(item);
                }
                PlayerPrefs.Save();
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        static void ForceLayout(Transform root)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            Canvas.ForceUpdateCanvases();
        }

        static void ClickTab(Transform page, string label)
        {
            var action = page.GetComponentsInChildren<PhoneAction>(true).FirstOrDefault(a => a.name == label);
            Require(action && action.Activate != null, "aba " + label);
            action.Activate();
        }

        static void RequireTabsFit(Transform page)
        {
            foreach (var title in new[] { "Disponíveis", "Equipados", "Guardados", "Equip." })
            {
                var text = page.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t => t.gameObject.activeInHierarchy && t.text == title);
                Require(text && text.textWrappingMode == TextWrappingModes.NoWrap && text.overflowMode == TextOverflowModes.Truncate,
                    "texto de aba sem quebra e com elipse " + title);
            }
        }

        static void RequireNoCardOverlaps(Transform[] cards)
        {
            foreach (var card in cards)
            {
                var rows = card.Cast<Transform>().Select(t => (RectTransform)t).Where(r => r.rect.height > 0).ToArray();
                for (int i = 0; i < rows.Length; i++)
                    for (int j = i + 1; j < rows.Length; j++)
                        Require(!Overlaps(rows[i], rows[j]), "linhas do card sem sobreposição");
                var information = card.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.gameObject.activeInHierarchy);
                Require(information.All(t => t.overflowMode == TextOverflowModes.Truncate), "texto limitado ao retângulo");
            }
        }

        static bool Overlaps(RectTransform a, RectTransform b)
        {
            var ac = new Vector3[4];
            var bc = new Vector3[4];
            a.GetWorldCorners(ac);
            b.GetWorldCorners(bc);
            var ar = Rect.MinMaxRect(ac[0].x, ac[0].y, ac[2].x, ac[2].y);
            var br = Rect.MinMaxRect(bc[0].x, bc[0].y, bc[2].x, bc[2].y);
            return ar.Overlaps(br, true);
        }

        static void Require(bool condition, string check)
        {
            if (!condition) throw new InvalidOperationException("Phone inventory layout failed: " + check);
        }
    }
}
#endif
