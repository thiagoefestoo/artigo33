using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Artigo33
{
    // Only gameplay consumers use this gate. UI input stays on the original devices.
    internal static class GameplayInput
    {
        static GameObject customEditor, selection;
        static InputField legacy;
        static TMP_InputField tmp;
        static int selectedAt, blockedAt;
        static bool systemMenuOpen;
        static bool worldInteractionOpen;
        static readonly HashSet<ButtonControl> held = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            selection = customEditor = null;
            legacy = null;
            tmp = null;
            selectedAt = blockedAt = -1;
            systemMenuOpen = false;
            worldInteractionOpen = false;
            held.Clear();
        }

        internal static void BeginEditing(GameObject owner)
        {
            customEditor = owner;
            Capture();
        }

        internal static void EndEditing(GameObject owner)
        {
            if (!owner || customEditor != owner) return;
            Capture();
            customEditor = null;
        }

        internal static bool Editing
        {
            get
            {
                if (customEditor && customEditor.activeInHierarchy) return true;
                var current = EventSystem.current;
                var selected = current ? current.currentSelectedGameObject : null;
                if (!selected || !selected.activeInHierarchy)
                {
                    selection = null;
                    return false;
                }
                if (selection != selected)
                {
                    selection = selected;
                    legacy = selected.GetComponent<InputField>();
                    tmp = selected.GetComponent<TMP_InputField>();
                    selectedAt = Time.frameCount;
                }
                // Activation is deferred to LateUpdate. Enter can end editing without deselection.
                bool activating = selectedAt == Time.frameCount;
                return (legacy && legacy.isActiveAndEnabled && legacy.IsInteractable() && (activating || legacy.isFocused)) ||
                       (tmp && tmp.isActiveAndEnabled && tmp.IsInteractable() && (activating || tmp.isFocused));
            }
        }

        static void Capture()
        {
            blockedAt = Time.frameCount;
            var keys = Keyboard.current;
            if (keys != null)
                foreach (var key in keys.allKeys)
                    if (key.isPressed) held.Add(key);
            var mouse = Mouse.current;
            if (mouse?.leftButton.isPressed == true) held.Add(mouse.leftButton);
            if (mouse?.rightButton.isPressed == true) held.Add(mouse.rightButton);
        }

        internal static bool Blocked
        {
            get
            {
                if (systemMenuOpen || worldInteractionOpen) return true;
                if (Editing && blockedAt != Time.frameCount) Capture();
                if (held.Count > 0) held.RemoveWhere(b => !b.device.added || !b.isPressed);
                return blockedAt == Time.frameCount;
            }
        }

        internal static void SetSystemMenuOpen(bool open)
        {
            if (systemMenuOpen == open) return;
            systemMenuOpen = open;
            Capture();
        }

        internal static void SetWorldInteractionOpen(bool open)
        {
            if (worldInteractionOpen == open) return;
            worldInteractionOpen = open;
            Capture();
        }

        internal static bool Pressed(ButtonControl button) =>
            button != null && button.isPressed && !Blocked && !held.Contains(button);
    }
}
