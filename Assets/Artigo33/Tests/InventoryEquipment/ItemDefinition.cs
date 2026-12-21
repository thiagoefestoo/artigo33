using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    // Stable client presentation record for the server-owned item code.
    public enum Category
    {
        Weapon = 0, Other = 1, Clothing = 2, Accessory = 3, Shoes = 4,
        Backpack = 5, Food = 6, Drink = 7, Medicine = 8, Tool = 9,
        Equipment = 10, Document = 11, Key = 12, Material = 13,
        Commercial = 14, Special = 15
    }

    public enum EquipmentSlot { None, Head, Face, Torso, Legs, Feet, Accessory, Backpack, Utility, RightHand }

    [CreateAssetMenu(menuName = "ARTIGO33/Itens/Definição de item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField, TextArea] string description;
        [SerializeField] Category category;
        [SerializeField] string subcategory;
        [SerializeField] Sprite icon;
        [SerializeField] GameObject prefab;
        [SerializeField] string iconKey, prefabKey;
        [SerializeField, Min(1)] int maxStack = 1;
        [SerializeField] EquipmentSlot equipmentSlot;
        [SerializeField, Min(-1)] int unitWeightGrams = -1;
        [SerializeField] string rarity;
        [SerializeField, Min(-1)] int maxDurability = -1;
        [SerializeField] bool usable, equippable, storable = true, droppable, discardable, transferable, tradable;
        [SerializeField, Min(-1)] int referencePriceCents = -1;
        [SerializeField] bool active = true;
        [SerializeField] bool catalogManaged = true;
        [SerializeField, TextArea] string metadataJson = "{}";
        [SerializeField, Min(1)] int definitionVersion = 1;
        [SerializeField] Vector3 socketPosition, socketEuler;

        public string Id => id;
        public string Code => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Category Kind => category;
        public string Subcategory => subcategory;
        public Sprite Icon => icon;
        public GameObject Prefab => prefab;
        public int Limit => Mathf.Max(1, maxStack);
        public EquipmentSlot Slot => equipmentSlot;
        public int UnitWeightGrams => unitWeightGrams;
        public string Rarity => rarity;
        public int MaxDurability => maxDurability;
        public bool Usable => usable;
        public bool Equippable => equippable;
        public bool Storable => storable;
        public bool Droppable => droppable;
        public bool Discardable => discardable;
        public bool Transferable => transferable;
        public bool Tradable => tradable;
        public int ReferencePriceCents => referencePriceCents;
        public bool Active => active;
        public bool CatalogManaged => catalogManaged;
        public int DefinitionVersion => definitionVersion;
        public string MetadataJson => metadataJson;
        public string IconKey => iconKey;
        public string PrefabKey => prefabKey;
        public Vector3 SocketPosition => socketPosition;
        public Quaternion SocketRotation => Quaternion.Euler(socketEuler);

        public string CategoryLabel => category switch
        {
            Category.Weapon => "Armas",
            Category.Clothing => "Roupas",
            Category.Accessory => "Acessórios",
            Category.Shoes => "Calçados",
            Category.Backpack => "Mochilas",
            Category.Food => "Alimentos",
            Category.Drink => "Bebidas",
            Category.Medicine => "Medicamentos",
            Category.Tool => "Ferramentas",
            Category.Equipment => "Equipamentos",
            Category.Document => "Documentos",
            Category.Key => "Chaves",
            Category.Material => "Materiais",
            Category.Commercial => "Produtos comerciais",
            Category.Special => "Itens especiais",
            _ => "Diversos"
        };

        internal void ApplyCatalog(string code, string name, string itemDescription, string serverCategory,
            string serverSubcategory, int stackLimit, int weightGrams, string serverRarity, string serverSlot,
            int durability, bool canUse, bool canEquip, bool canStore, bool canDrop, bool canDiscard,
            bool canTransfer, bool canTrade, int priceCents, int version, string iconResource, string prefabResource)
        {
            id = code;
            displayName = name;
            description = itemDescription;
            category = ParseCategory(serverCategory);
            subcategory = serverSubcategory;
            maxStack = Mathf.Max(1, stackLimit);
            unitWeightGrams = weightGrams;
            rarity = serverRarity;
            equipmentSlot = ParseSlot(serverSlot);
            maxDurability = durability;
            usable = canUse;
            equippable = canEquip;
            storable = canStore;
            droppable = canDrop;
            discardable = canDiscard;
            transferable = canTransfer;
            tradable = canTrade;
            referencePriceCents = priceCents;
            definitionVersion = Mathf.Max(1, version);
            if (!string.IsNullOrWhiteSpace(iconResource)) iconKey = iconResource;
            if (!string.IsNullOrWhiteSpace(prefabResource)) prefabKey = prefabResource;
            if (!icon && !string.IsNullOrWhiteSpace(iconResource)) icon = Resources.Load<Sprite>(Artigo33UiTheme.ItemIconResourcePath + iconResource);
            if (!prefab && !string.IsNullOrWhiteSpace(prefabResource)) prefab = Resources.Load<GameObject>("InventoryModels/" + prefabResource);
        }

        public static Category ParseCategory(string value) => value switch
        {
            "weapon" => Category.Weapon, "clothing" => Category.Clothing,
            "accessory" => Category.Accessory, "shoes" => Category.Shoes,
            "backpack" => Category.Backpack, "food" => Category.Food,
            "drink" => Category.Drink, "medicine" => Category.Medicine,
            "tool" => Category.Tool, "equipment" => Category.Equipment,
            "document" => Category.Document, "key" => Category.Key,
            "material" => Category.Material, "commercial" => Category.Commercial,
            "special" => Category.Special, _ => Category.Other
        };

        public static EquipmentSlot ParseSlot(string value) => value switch
        {
            "head" => EquipmentSlot.Head, "face" => EquipmentSlot.Face,
            "torso" => EquipmentSlot.Torso, "legs" => EquipmentSlot.Legs,
            "feet" => EquipmentSlot.Feet, "accessory" => EquipmentSlot.Accessory,
            "backpack" => EquipmentSlot.Backpack, "utility" => EquipmentSlot.Utility,
            "hand_right" => EquipmentSlot.RightHand, _ => EquipmentSlot.None
        };

#if UNITY_EDITOR
        void OnValidate()
        {
            if (id != null) id = id.Trim();
            if (maxStack < 1) maxStack = 1;
            if (definitionVersion < 1) definitionVersion = 1;
            if (string.IsNullOrWhiteSpace(metadataJson)) metadataJson = "{}";
        }
#endif
    }
}
