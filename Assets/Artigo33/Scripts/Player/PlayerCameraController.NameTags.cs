using System.Collections.Generic;
using UnityEngine;

namespace Artigo33
{
    public sealed partial class PlayerCameraController
    {
        [Header("NameTags")]
        [SerializeField, Min(0)] float nameTagDistance = 30f;
        [SerializeField, Min(0)] float nameTagHeight = 0.36f;
        [SerializeField, Min(1)] int nameTagSize = 16;
        [SerializeField] LayerMask nameTagObstacles = Physics.DefaultRaycastLayers;

        readonly Dictionary<Transform, (Transform head, string id, GUIContent label)> nameTags = new();
        readonly RaycastHit[] nameTagHits = new RaycastHit[24];
        GUIStyle nameTagStyle;

        internal void RegisterNameTag(Transform body, Transform head, string id, string characterName)
        {
            if (!head || string.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(characterName)) return;
            nameTags[body] = (head, id, new GUIContent(characterName));
        }

        internal void UnregisterNameTag(Transform body) => nameTags.Remove(body);

        internal void DrawNameTags(Transform target)
        {
            if (Event.current.type != EventType.Repaint || nameTags.Count == 0 || !target ||
                !controlledCamera || !controlledCamera.isActiveAndEnabled) return;
            var game = GameManager.Instance;
            var owner = game ? game.Characters.Selected : null;
            if (owner == null) return;

            nameTagStyle ??= new GUIStyle { alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold, richText = false };
            nameTagStyle.fontSize = nameTagSize;
            foreach (var entry in nameTags)
            {
                var body = entry.Key;
                var (head, id, label) = entry.Value;
                if (!body || !body.gameObject.activeInHierarchy || !head || id == owner.id ||
                    head.IsChildOf(target) || (body.transform.position - target.position).sqrMagnitude >
                    nameTagDistance * nameTagDistance) continue;

                var anchor = head.position + Vector3.up * nameTagHeight;
                var screen = controlledCamera.WorldToScreenPoint(anchor);
                if (screen.z < controlledCamera.nearClipPlane || screen.z > controlledCamera.farClipPlane ||
                    !controlledCamera.pixelRect.Contains((Vector2)screen) ||
                    Blocked(head.position, body.transform) || Blocked(anchor, body.transform)) continue;

                var size = nameTagStyle.CalcSize(label);
                var rect = new Rect(screen.x - size.x / 2, Screen.height - screen.y - size.y / 2, size.x, size.y);
                nameTagStyle.normal.textColor = Color.black;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        if (x != 0 || y != 0)
                            GUI.Label(new Rect(rect.position + new Vector2(x, y), size), label, nameTagStyle);
                nameTagStyle.normal.textColor = Color.white;
                GUI.Label(rect, label, nameTagStyle);
            }
        }

        bool Blocked(Vector3 point, Transform remote)
        {
            var origin = controlledCamera.transform.position;
            var ray = point - origin;
            int count = Physics.RaycastNonAlloc(origin, ray, nameTagHits, ray.magnitude,
                nameTagObstacles, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = nameTagHits[i].collider.transform;
                if (!hit.IsChildOf(target) && !hit.IsChildOf(remote)) return true;
            }
            return count == nameTagHits.Length;
        }
    }
}
