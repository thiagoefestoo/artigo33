using System.Collections.Generic;
using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    public readonly struct InventoryEntry
    {
        public readonly ItemDefinition Item;
        public readonly int Owned;
        public readonly int Available;
        public readonly bool Equipped, Stored;

        public InventoryEntry(ItemDefinition item, int owned, int available, bool equipped, bool stored = false)
        {
            Item = item;
            Owned = owned;
            Available = available;
            Equipped = equipped;
            Stored = stored;
        }
    }

    [DisallowMultipleComponent]
    public sealed class InventoryController : MonoBehaviour
    {
        // Equipped units remain owned and count towards the stack limit.
        sealed class Slot
        {
            public ItemDefinition item;
            public int count;
            public bool equipped, stored;
            public bool wasEquipped;
        }

        readonly Dictionary<string, Slot> slots = new();
        readonly HashSet<string> loaded = new();
        internal OnlineLoadout Online { get; private set; }
        internal void BindOnline(OnlineLoadout source)
        {
            Online = source;
            slots.Clear();
            loaded.Clear();
        }

        internal void Receive(ItemDefinition item, int count, bool stored, bool equipped)
        {
            slots[item.Id] = new Slot { item = item, count = count, stored = stored, wasEquipped = equipped };
        }

        static string CountKey(ItemDefinition item) => "A33.Inventory." + item.Id + ".count";
        static string EquippedKey(ItemDefinition item) => "A33.Inventory." + item.Id + ".equipped";

        void EnsureLoaded(ItemDefinition item)
        {
            if (Online) return;
            if (!item || string.IsNullOrWhiteSpace(item.Id) || !loaded.Add(item.Id)) return;
            if (!slots.TryGetValue(item.Id, out var slot))
                slots.Add(item.Id, slot = new Slot { item = item });
            if (PlayerPrefs.HasKey(CountKey(item)))
                slot.count = Mathf.Clamp(PlayerPrefs.GetInt(CountKey(item)), 0, item.Limit);
            slot.stored = slot.count > 0 && PlayerPrefs.GetInt(CountKey(item) + ".stored") != 0;
            slot.wasEquipped = !slot.stored && PlayerPrefs.GetInt(EquippedKey(item), 0) != 0 && slot.count > 0;
        }

        void Save(ItemDefinition item, Slot slot)
        {
            if (Online) return;
            PlayerPrefs.SetInt(CountKey(item), slot.count);
            PlayerPrefs.SetInt(EquippedKey(item), slot.equipped ? 1 : slot.wasEquipped ? 1 : 0);
            PlayerPrefs.SetInt(CountKey(item) + ".stored", slot.stored ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void EnsureDefault(ItemDefinition item, int quantity = 1)
        {
            if (Online) return;
            if (!item || quantity <= 0) return;
            EnsureLoaded(item);
            if (Owned(item) == 0 && !PlayerPrefs.HasKey(CountKey(item)))
                Add(item, quantity);
        }

        public bool WasEquipped(ItemDefinition item)
        {
            EnsureLoaded(item);
            return Find(item)?.wasEquipped == true;
        }

        Slot Find(ItemDefinition item)
        {
            EnsureLoaded(item);
            return item && !string.IsNullOrWhiteSpace(item.Id)
                && slots.TryGetValue(item.Id, out var slot) && slot.item == item ? slot : null;
        }

        public int Owned(ItemDefinition item) => Find(item)?.count ?? 0;
        internal bool IsStored(ItemDefinition item) => Find(item)?.stored == true;
        public int Available(ItemDefinition item)
        {
            var slot = Find(item);
            return slot == null || slot.stored ? 0 : slot.count - (slot.equipped ? 1 : 0);
        }

        public void GetEntries(List<InventoryEntry> results)
        {
            if (results == null) return;
            results.Clear();
            foreach (var pair in slots)
            {
                var slot = pair.Value;
                if (!slot.item || slot.count <= 0) continue;
                results.Add(new InventoryEntry(slot.item, slot.count,
                    Available(slot.item), slot.equipped, slot.stored));
            }
        }

        public bool Collect(ItemDefinition item, int quantity = 1) => Add(item, quantity);

        public bool Add(ItemDefinition item, int quantity = 1)
        {
            if (Online) return false;
            if (!item || string.IsNullOrWhiteSpace(item.Id) || quantity <= 0 || quantity > item.Limit)
                return false;
            EnsureLoaded(item);
            if (!slots.TryGetValue(item.Id, out var slot))
                slots.Add(item.Id, slot = new Slot { item = item });
            if (slot.item != item || slot.count > item.Limit - quantity) return false;
            slot.count += quantity;
            Save(item, slot);
            return true;
        }

        public bool Remove(ItemDefinition item, int quantity = 1)
        {
            if (Online) return false;
            if (quantity <= 0 || Available(item) < quantity) return false;
            var slot = slots[item.Id];
            slot.count -= quantity;
            Save(item, slot);
            if (slot.count == 0) slots.Remove(item.Id);
            return true;
        }

        public bool TransferTo(InventoryController target, ItemDefinition item, int quantity = 1)
        {
            if (Online) return false;
            if (!target || target == this || quantity <= 0 || Available(item) < quantity)
                return false;
            return target.Add(item, quantity) && Remove(item, quantity);
        }

        public bool SetStored(ItemDefinition item, bool stored)
        {
            if (Online) return false;
            var slot = Find(item);
            if (slot == null || slot.count == 0 || slot.equipped) return false;
            slot.stored = stored;
            Save(item, slot);
            return true;
        }

        internal bool Reserve(ItemDefinition item)
        {
            var slot = Find(item);
            if (Online && slot?.wasEquipped != true) return false;
            if (slot == null || slot.count == 0 || slot.stored || slot.equipped || !item.Prefab) return false;
            slot.equipped = true;
            slot.wasEquipped = true;
            Save(item, slot);
            return true;
        }

        internal void Release(ItemDefinition item, bool remember = false)
        {
            var slot = Find(item);
            if (slot != null)
            {
                slot.equipped = false;
                slot.wasEquipped = remember;
                Save(item, slot);
            }
        }
    }
}
