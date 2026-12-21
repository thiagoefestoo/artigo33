using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
        bool open, busy;
        string message;
        WorldPresence.WorldDropData nearest;
        internal bool IsOpen => open;
        internal bool HasNearby => FindNearest() != null;

        internal void Bind(WorldPresence presence)
        {
            world = presence;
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
            return true;
        }

        internal void Close()
        {
            if (!open) return;
            open = false;
            busy = false;
            GameplayInput.SetWorldInteractionOpen(false);
        }

        void Update()
        {
            if (!open) nearest = FindNearest();
            if (open && !Application.isFocused) Close();
        }

        void OnGUI()
        {
            if (!open)
            {
                if (nearest == null) return;
                var camera = Camera.main;
                if (!camera) return;
                var screen = camera.WorldToScreenPoint(nearest.Position + Vector3.up * .45f);
                if (screen.z <= 0) return;
                var rect = new Rect(screen.x - 125, Screen.height - screen.y - 52, 250, 48);
                GUI.Box(rect, nearest.itemName + "  × " + nearest.quantity + "\n[E] Recolher item");
                return;
            }
            float width = Mathf.Min(520, Screen.width - 32), height = Mathf.Min(340, Screen.height - 32);
            var panel = new Rect((Screen.width-width)*.5f, (Screen.height-height)*.5f, width, height);
            GUI.Box(panel, "Itens próximos");
            GUILayout.BeginArea(new Rect(panel.x+16, panel.y+36, panel.width-32, panel.height-50));
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            bool any = false;
            foreach (var drop in world.Drops)
            {
                if (drop == null || drop.quantity < 1 || Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(drop.x,drop.z)) > 4f) continue;
                any = true;
                GUILayout.BeginHorizontal("box");
                GUILayout.Label(drop.itemName + "  × " + drop.quantity, GUILayout.ExpandWidth(true));
                GUI.enabled = !busy;
                if (GUILayout.Button("Recolher 1", GUILayout.Width(100))) _ = Claim(drop, 1);
                if (GUILayout.Button("Todos", GUILayout.Width(80))) _ = Claim(drop, drop.quantity);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (!any) GUILayout.Label("Nenhum item disponível ao alcance.");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Cancelar", GUILayout.Height(34))) Close();
            GUILayout.EndArea();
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
