using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    [Serializable]
    public sealed class ItemCatalogResponse { public ItemCatalogEntry[] items; }

    [Serializable]
    public sealed class ItemCatalogEntry
    {
        public string id, code, assetKey, name, description, category, subcategory;
        public string iconKey, prefabKey, rarity, equipmentSlot, metadataJson;
        public int unitWeightGrams, stackLimit, maxDurability, referencePriceCents, definitionVersion;
        public bool hasUnitWeightGrams, hasMaxDurability, hasReferencePrice;
        public bool usable, equippable, storable, droppable, discardable, transferable, tradable, active;
    }

    internal static class ItemCatalogClient
    {
        internal static ItemDefinition[] Resolve(ItemCatalogResponse response)
        {
            if (response?.items == null) throw new ApiException(502, "Catálogo de itens indisponível.");
            var local = Resources.LoadAll<ItemDefinition>("InventoryEquipment")
                .Where(item => item && !string.IsNullOrWhiteSpace(item.Id))
                .GroupBy(item => item.Id, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            var result = new List<ItemDefinition>(response.items.Length);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in response.items)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.code) || !seen.Add(entry.code))
                    throw new ApiException(502, "O catálogo contém códigos de item inválidos ou duplicados.");
                if (!local.TryGetValue(entry.code, out var definition))
                {
                    definition = ScriptableObject.CreateInstance<ItemDefinition>();
                    definition.hideFlags = HideFlags.DontSave;
                    local.Add(entry.code, definition);
                }
                definition.ApplyCatalog(entry.code, entry.name, entry.description, entry.category, entry.subcategory,
                    entry.stackLimit, entry.hasUnitWeightGrams ? entry.unitWeightGrams : -1, entry.rarity,
                    entry.equipmentSlot, entry.hasMaxDurability ? entry.maxDurability : -1,
                    entry.usable, entry.equippable, entry.storable, entry.droppable, entry.discardable,
                    entry.transferable, entry.tradable, entry.hasReferencePrice ? entry.referencePriceCents : -1,
                    entry.definitionVersion, entry.iconKey, entry.prefabKey);
                result.Add(definition);
            }
            return result.ToArray();
        }
    }
}
