using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [DefaultExecutionOrder(120)]
    public sealed class WorldDropInteraction : MonoBehaviour
    {
        readonly Dictionary<string, GameObject> visuals = new();
        readonly List<string> stale = new();
        WorldPresence world;
        PlayerController movement;
        PlayerCameraController cameraController;
        LocalPistol pistol;
        PhoneInventoryTest phone;
        bool open, busy;
        string message;
        WorldPresence.WorldDropData nearest;
        internal bool IsOpen => open;
        internal bool HasNearby => FindNearest() != null && !(GetComponent<Artigo33.Economy.PersonalStorageInteraction>()?.HasNearby == true);

        internal void Bind(WorldPresence presence, PlayerController owner, PlayerCameraController camera,
            LocalPistol weapon, PhoneInventoryTest handset)
        {
            world = presence;
            movement = owner;
            cameraController = camera;
            pistol = weapon;
            phone = handset;
            if (world) world.DropsChanged += RefreshVisuals;
            RefreshVisuals();
        }

        WorldPresence.WorldDropData FindNearest()
        {
            if (!world || !world.HasWorldSnapshot || world.Drops == null) return null;
            WorldPresence.WorldDropData best = null;
            float distance = 4f;
            foreach (var drop in world.Drops)
            {
                if (drop == null || drop.quantity < 1) continue;
                float candidate = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(drop.x, drop.z));
                if (candidate < distance) { distance = candidate; best = drop; }
            }
            return best;
        }

        internal bool TryOpen()
        {
            nearest = FindNearest();
            if (nearest == null || open) return false;
            open = true;
            message = null;
            GameplayInput.SetWorldInteractionOpen(true);
            movement?.SetInputSuspended(true);
            if (phone) phone.MenuBlocked = true;
            if (pistol) pistol.MenuOpen = true;
            if (cameraController) cameraController.SetMenuOpen(true);
            else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            return true;
        }

        internal void Close()
        {
            if (!open) return;
            open = false;
            busy = false;
            GameplayInput.SetWorldInteractionOpen(false);
            movement?.SetInputSuspended(false);
            if (phone) phone.MenuBlocked = false;
            if (pistol) pistol.MenuOpen = false;
            if (cameraController) cameraController.SetMenuOpen(false);
            else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void Update()
        {
            if (!Application.isFocused && open) { Close(); return; }
            if (!open) nearest = FindNearest();
            else if (world && world.HasWorldSnapshot && CountNearby() == 0) Close();
        }

        void OnGUI()
        {
            using (Artigo33WorldUi.Begin())
            {
                if (!open)
                {
                    if (nearest == null || phone && phone.OwnsInput || GameplayInput.Blocked) return;
                    var camera = Camera.main;
                    if (!camera) return;
                    var screen = camera.WorldToScreenPoint(nearest.Position + Vector3.up * .45f);
                    if (screen.z <= 0) return;
                    float scale = Mathf.Clamp(Screen.height / 900f, .72f, 1.15f);
                    var rect = new Rect(screen.x - 150f * scale, Screen.height - screen.y - 37f * scale,
                        300f * scale, 62f * scale);
                    Artigo33WorldUi.DrawPrompt(rect, "E", nearest.itemName + " × " + nearest.quantity, "Recolher item");
                    return;
                }

                float scaleUi = Mathf.Clamp(Screen.height / 900f, .72f, 1.12f);
                float width = Mathf.Min(700f * scaleUi, Screen.width - 24f);
                float height = Mathf.Min(610f * scaleUi, Screen.height - 24f);
                var panel = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
                var dim = new Color(Artigo33UiTheme.Background.r, Artigo33UiTheme.Background.g,
                    Artigo33UiTheme.Background.b, .62f);
                Artigo33WorldUi.DrawOverlay(dim);
                GUI.Box(panel, GUIContent.none, Artigo33WorldUi.Panel);
                GUILayout.BeginArea(new Rect(panel.x + 22f * scaleUi, panel.y + 18f * scaleUi,
                    panel.width - 44f * scaleUi, panel.height - 36f * scaleUi));
                GUILayout.Label("ITENS PRÓXIMOS", Artigo33WorldUi.Title, GUILayout.Height(38f * scaleUi));
                GUILayout.Label("Itens confirmados pelo servidor ao alcance de recolhimento.",
                    GUI.skin.label, GUILayout.MinHeight(24f * scaleUi));
                if (!string.IsNullOrEmpty(message))
                    Artigo33WorldUi.DrawStatus(new Rect(panel.x + 22f * scaleUi, panel.y + 81f * scaleUi,
                        panel.width - 44f * scaleUi, 42f * scaleUi), message, message.StartsWith("Falha", StringComparison.Ordinal));

                float statusHeight = string.IsNullOrEmpty(message) ? 0 : 50f * scaleUi;
                float listHeight = Mathf.Max(100f * scaleUi, panel.height - (177f * scaleUi) - statusHeight);
                scroll = GUILayout.BeginScrollView(scroll, false, true,
                    GUILayout.Height(listHeight), GUILayout.ExpandWidth(true));
                var drops = world && world.Drops != null ? world.Drops : Array.Empty<WorldPresence.WorldDropData>();
                int shown = 0;
                foreach (var drop in drops)
                {
                    if (drop == null || drop.quantity < 1 ||
                        Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(drop.x, drop.z)) > 4f) continue;
                    shown++;
                    GUILayout.BeginVertical(Artigo33WorldUi.Card, GUILayout.ExpandWidth(true));
                    GUILayout.BeginHorizontal();
                    DrawBadge(drop, scaleUi);
                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                    GUILayout.Label(drop.itemName, Artigo33WorldUi.Title);
                    GUILayout.Label(FormatCategory(drop.category) + "  ·  Disponível: " + drop.quantity,
                        GUI.skin.label, GUILayout.MinHeight(20f * scaleUi));
                    GUILayout.EndVertical();
                    GUILayout.EndHorizontal();
                    GUILayout.Space(8f * scaleUi);
                    GUILayout.BeginHorizontal();
                    GUILayout.FlexibleSpace();
                    if (Artigo33WorldUi.Button(busy ? "Processando…" : "Recolher 1", false, false, !busy,
                            GUILayout.Width(145f * scaleUi))) _ = Claim(drop, 1);
                    GUILayout.Space(8f * scaleUi);
                    if (Artigo33WorldUi.Button("Recolher todos", true, false, !busy,
                            GUILayout.Width(160f * scaleUi))) _ = Claim(drop, drop.quantity);
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                    GUILayout.Space(8f * scaleUi);
                }
                GUILayout.EndScrollView();
                if (shown == 0) Artigo33WorldUi.DrawStatus(new Rect(panel.x + 22f * scaleUi,
                    panel.y + panel.height - 112f * scaleUi, panel.width - 44f * scaleUi, 34f * scaleUi),
                    "Os itens próximos foram recolhidos por outro jogador.");
                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (Artigo33WorldUi.Button("Fechar", false, false, !busy, GUILayout.Width(150f * scaleUi))) Close();
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
        }

        Vector2 scroll;
        int CountNearby()
        {
            if (!world || world.Drops == null) return 0;
            int count = 0;
            foreach (var drop in world.Drops)
                if (drop != null && drop.quantity > 0 && Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(drop.x, drop.z)) <= 4f) count++;
            return count;
        }

        static string FormatCategory(string category) => string.IsNullOrWhiteSpace(category)
            ? "Item" : char.ToUpperInvariant(category[0]) + category.Substring(1);

        static string CategoryGlyph(string category) => (category ?? string.Empty).ToLowerInvariant() switch
        {
            "drink" or "beverage" => "ÁG",
            "food" => "AL",
            "backpack" or "equipment" => "EQ",
            "clothing" or "clothes" => "VE",
            "material" => "MT",
            _ => "◆"
        };

        static void DrawBadge(WorldPresence.WorldDropData drop, float scale)
        {
            var rect = GUILayoutUtility.GetRect(44f * scale, 44f * scale,
                GUILayout.Width(44f * scale), GUILayout.Height(44f * scale));
            GUI.Box(rect, GUIContent.none, Artigo33WorldUi.Key);
            var icon = string.IsNullOrWhiteSpace(drop.iconKey)
                ? null : Resources.Load<Sprite>(Artigo33UiTheme.ItemIconResourcePath + drop.iconKey);
            if (icon && icon.texture)
                GUI.DrawTexture(new Rect(rect.x + 5f * scale, rect.y + 5f * scale,
                    rect.width - 10f * scale, rect.height - 10f * scale), icon.texture, ScaleMode.ScaleToFit, true);
            else
                GUI.Label(rect, CategoryGlyph(drop.category), Artigo33WorldUi.Key);
        }

        async Task Claim(WorldPresence.WorldDropData drop, int quantity)
        {
            if (busy || !world || drop == null) return;
            busy = true;
            try
            {
                bool accepted = await world.ClaimDropAsync(drop.id, quantity);
                message = accepted ? "Item recolhido." : "O servidor não confirmou a coleta.";
            }
            catch (Exception error) { message = "Falha ao recolher: " + error.GetType().Name; }
            finally { busy = false; }
        }

        void RefreshVisuals()
        {
            if (!world) return;
            stale.Clear();
            foreach (var key in visuals.Keys) stale.Add(key);
            foreach (var drop in world.Drops)
            {
                if (drop == null || string.IsNullOrEmpty(drop.id) || drop.quantity < 1) continue;
                stale.Remove(drop.id);
                if (!visuals.ContainsKey(drop.id)) visuals.Add(drop.id, CreateVisual(drop));
            }
            foreach (var id in stale)
            {
                if (visuals.TryGetValue(id,out var go) && go) Destroy(go);
                visuals.Remove(id);
            }
        }

        static GameObject CreateVisual(WorldPresence.WorldDropData drop)
        {
            ItemDefinition definition = null;
            foreach (var item in Resources.LoadAll<ItemDefinition>("InventoryEquipment"))
                if (item && item.Id == drop.itemCode) { definition = item; break; }
            GameObject go;
            if (definition && definition.Prefab) go = Instantiate(definition.Prefab);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Drop · " + drop.itemCode;
                var collider = go.GetComponent<Collider>();
                if (collider) Destroy(collider);
                var renderer = go.GetComponent<Renderer>();
                if (renderer)
                {
                    var hash = StableHash(drop.itemCode);
                    renderer.material.color = Color.HSVToRGB((hash % 1000) / 1000f, .62f, .9f);
                }
                go.transform.localScale = new Vector3(.18f,.14f,.18f);
            }
            go.name = "Drop · " + drop.itemName;
            if (definition && definition.Prefab)
            {
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                    float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (largest > .25f) go.transform.localScale *= .25f / largest;
                }
            }
            int idHash = StableHash(drop.id);
            float angle = (idHash % 6283) / 1000f;
            float radius = .10f + (idHash % 3) * .07f;
            go.transform.position = drop.Position + new Vector3(Mathf.Cos(angle) * radius, .13f, Mathf.Sin(angle) * radius);
            go.transform.rotation = Quaternion.identity;
            return go;
        }

        static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }

        void OnDestroy()
        {
            if (world) world.DropsChanged -= RefreshVisuals;
            Close();
            foreach (var go in visuals.Values) if (go) Destroy(go);
            visuals.Clear();
        }
    }
}
