#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Artigo33.Tests.InventoryEquipment;
using UnityEditor;
using UnityEngine;

namespace Artigo33Editor
{
    public sealed class ItemCatalogWindow : EditorWindow
    {
        [Serializable] sealed class CatalogFile { public int schemaVersion = 1; public ItemRecord[] items = Array.Empty<ItemRecord>(); }
        [Serializable] sealed class ItemRecord
        {
            public string code, name, description, category, subcategory, rarity, equipmentSlot, iconKey, prefabKey;
            public string iconAssetPath, prefabAssetPath, metadataJson;
            public int stackLimit, unitWeightGrams, maxDurability, referencePriceCents, definitionVersion;
            public bool usable, equippable, storable, droppable, discardable, transferable, tradable, active;
        }

        const string CatalogFolder = "Assets/Artigo33/Resources/InventoryEquipment";
        const string ExportPath = "Backend/catalog-sync/catalog.json";
        readonly List<ItemDefinition> assets = new();
        ItemDefinition selected;
        Editor selectedEditor;
        string search = "", newCode = "", status;
        Vector2 listScroll, inspectorScroll;

        [MenuItem("ARTIGO33/Itens/Catálogo Central")]
        static void Open() => GetWindow<ItemCatalogWindow>("Catálogo de Itens");

        void OnEnable() => Refresh();

        void OnDisable()
        {
            if (selectedEditor) DestroyImmediate(selectedEditor);
        }

        void Refresh()
        {
            assets.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { CatalogFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item) assets.Add(item);
            }
            assets.Sort((a, b) => string.Compare(a.Code, b.Code, StringComparison.OrdinalIgnoreCase));
            Repaint();
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                search = EditorGUILayout.TextField("Pesquisar", search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("Validar", EditorStyles.toolbarButton, GUILayout.Width(72))) ValidateCatalog();
                if (GUILayout.Button("Exportar QA", EditorStyles.toolbarButton, GUILayout.Width(92))) Export();
                if (GUILayout.Button("Importar", EditorStyles.toolbarButton, GUILayout.Width(72))) Import();
            }
            EditorGUILayout.HelpBox("As definições são assets locais. Exportar gera um pacote JSON; a sincronização com o servidor ocorre separadamente e só pelo comando QA.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Max(240, position.width * .34f))))
                {
                    newCode = EditorGUILayout.TextField("Novo código", newCode);
                    if (GUILayout.Button("Criar definição")) CreateDefinition();
                    EditorGUILayout.Space(4);
                    listScroll = EditorGUILayout.BeginScrollView(listScroll);
                    foreach (var item in Filtered())
                    {
                        string label = $"{item.Code}  ·  {item.DisplayName}";
                        if (GUILayout.Toggle(selected == item, label, "Button")) Select(item);
                    }
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
                    if (selected)
                    {
                        if (!selectedEditor || selectedEditor.target != selected)
                        {
                            if (selectedEditor) DestroyImmediate(selectedEditor);
                            selectedEditor = Editor.CreateEditor(selected);
                        }
                        selectedEditor.OnInspectorGUI();
                        EditorGUILayout.Space(8);
                        EditorGUILayout.LabelField("Ícone", EditorStyles.boldLabel);
                        if (selected.Icon) GUILayout.Label(AssetPreview.GetAssetPreview(selected.Icon) ?? selected.Icon.texture, GUILayout.Width(96), GUILayout.Height(96));
                        EditorGUILayout.LabelField("Prefab / modelo", selected.Prefab ? selected.Prefab.name : "Não associado");
                    }
                    else EditorGUILayout.HelpBox("Selecione uma definição ou crie uma usando um código permanente.", MessageType.None);
                    EditorGUILayout.EndScrollView();
                }
            }
            if (!string.IsNullOrWhiteSpace(status)) EditorGUILayout.HelpBox(status, MessageType.None);
        }

        IEnumerable<ItemDefinition> Filtered() => assets.Where(item =>
            string.IsNullOrWhiteSpace(search) ||
            item.Code.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
            (item.DisplayName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
            item.CategoryLabel.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);

        void Select(ItemDefinition item)
        {
            selected = item;
            Selection.activeObject = item;
            if (selectedEditor) DestroyImmediate(selectedEditor);
            selectedEditor = null;
        }

        void CreateDefinition()
        {
            string code = (newCode ?? "").Trim();
            if (!ValidCode(code) || assets.Any(item => item.Code == code))
            { status = "Informe um código permanente válido e ainda não utilizado."; return; }
            var item = CreateInstance<ItemDefinition>();
            var serialized = new SerializedObject(item);
            serialized.FindProperty("id").stringValue = code;
            serialized.FindProperty("displayName").stringValue = ObjectNames.NicifyVariableName(code.Replace('.', '_').Replace('-', '_'));
            serialized.FindProperty("description").stringValue = "";
            serialized.FindProperty("category").enumValueIndex = (int)Category.Other;
            serialized.FindProperty("catalogManaged").boolValue = true;
            serialized.FindProperty("active").boolValue = true;
            serialized.FindProperty("maxStack").intValue = 1;
            serialized.FindProperty("definitionVersion").intValue = 1;
            serialized.FindProperty("metadataJson").stringValue = "{}";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            string folder = CatalogFolder + "/Definitions";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(CatalogFolder, "Definitions");
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + code.Replace('.', '_') + ".asset");
            AssetDatabase.CreateAsset(item, path);
            AssetDatabase.SaveAssets();
            newCode = "";
            Refresh();
            Select(item);
            status = "Definição criada localmente. Valide e sincronize somente em QA.";
        }

        void ValidateCatalog()
        {
            var errors = new List<string>();
            foreach (var group in assets.GroupBy(item => item.Code, StringComparer.Ordinal))
                if (string.IsNullOrWhiteSpace(group.Key) || group.Count() > 1) errors.Add("Código ausente ou duplicado: " + group.Key);
            foreach (var item in assets)
            {
                if (!ValidCode(item.Code)) errors.Add(item.name + ": código inválido.");
                if (string.IsNullOrWhiteSpace(item.DisplayName) || item.DisplayName.Length > 80) errors.Add(item.Code + ": nome obrigatório (até 80 caracteres).");
                if (item.Limit < 1) errors.Add(item.Code + ": limite de empilhamento inválido.");
                if (item.Equippable && item.Slot == EquipmentSlot.None) errors.Add(item.Code + ": item equipável sem slot.");
                if (item.Equippable && !item.Prefab) errors.Add(item.Code + ": item equipável sem prefab local.");
                if (item.CatalogManaged && !item.Icon) errors.Add(item.Code + ": ícone ausente.");
                if (string.IsNullOrWhiteSpace(item.name)) errors.Add("Asset sem nome.");
            }
            status = errors.Count == 0 ? $"Catálogo válido: {assets.Count} definições, códigos únicos e referências exigidas presentes."
                : string.Join("\n", errors.Take(20));
            Debug.Log(errors.Count == 0 ? status : "Catálogo inválido:\n" + status);
        }

        void Export()
        {
            ValidateCatalog();
            if (status.Contains("inválido") || status.Contains("ausente") || status.Contains("duplicado")) return;
            var file = new CatalogFile { items = assets.Where(item => item.CatalogManaged).Select(ToRecord).ToArray() };
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ExportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(file, true));
            status = $"Exportadas {file.items.Length} definições em {ExportPath}. Nenhum backend foi alterado.";
            AssetDatabase.Refresh();
        }

        void Import()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ExportPath);
            if (!File.Exists(path)) { status = "Arquivo de sincronização QA não encontrado."; return; }
            CatalogFile file;
            try { file = JsonUtility.FromJson<CatalogFile>(File.ReadAllText(path)); }
            catch (Exception error) { status = "JSON inválido: " + error.GetType().Name; return; }
            if (file?.schemaVersion != 1 || file.items == null) { status = "Formato de catálogo desconhecido."; return; }
            if (file.items.Any(item => item == null) || file.items.GroupBy(item => item.code, StringComparer.Ordinal).Any(group => string.IsNullOrWhiteSpace(group.Key) || group.Count() != 1))
            { status = "Códigos duplicados ou vazios no JSON; nenhuma definição importada."; return; }
            if (file.items.Any(item => item == null) || file.items.GroupBy(item => item.code, StringComparer.Ordinal)
                    .Any(group => string.IsNullOrWhiteSpace(group.Key) || group.Count() != 1))
            { status = "Códigos duplicados ou vazios no JSON; nenhuma definição importada."; return; }
            foreach (var record in file.items)
            {
                if (!ValidCode(record.code) || string.IsNullOrWhiteSpace(record.name) || record.name.Length > 80 ||
                    record.stackLimit < 1 || record.definitionVersion < 1 || !ValidCategory(record.category) ||
                    (record.equippable && !ValidSlot(record.equipmentSlot)) ||
                    (!string.IsNullOrWhiteSpace(record.metadataJson) &&
                     (!record.metadataJson.TrimStart().StartsWith("{") || !record.metadataJson.TrimEnd().EndsWith("}"))))
                { status = "O JSON contém definição inválida; nenhuma alteração foi aplicada."; return; }
                if (!string.IsNullOrWhiteSpace(record.iconAssetPath) && AssetDatabase.LoadAssetAtPath<Sprite>(record.iconAssetPath) == null)
                { status = "Ícone ausente para " + record.code + "; nenhuma alteração foi aplicada."; return; }
                if (!string.IsNullOrWhiteSpace(record.prefabAssetPath) && AssetDatabase.LoadAssetAtPath<GameObject>(record.prefabAssetPath) == null)
                { status = "Prefab ausente para " + record.code + "; nenhuma alteração foi aplicada."; return; }
            }
            var byCode = assets.ToDictionary(item => item.Code, StringComparer.Ordinal);
            foreach (var record in file.items)
            {
                if (!ValidCode(record.code)) { status = "Código inválido: " + record.code; return; }
                if (!byCode.TryGetValue(record.code, out var item))
                {
                    item = CreateInstance<ItemDefinition>();
                    string folder = CatalogFolder + "/Definitions";
                    if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(CatalogFolder, "Definitions");
                    AssetDatabase.CreateAsset(item, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + record.code.Replace('.', '_') + ".asset"));
                    byCode.Add(record.code, item);
                }
                ApplyRecord(item, record);
            }
            AssetDatabase.SaveAssets();
            Refresh();
            status = $"Importadas {file.items.Length} definições do arquivo local. O backend continua inalterado.";
        }

        static ItemRecord ToRecord(ItemDefinition item) => new()
        {
            code = item.Code, name = item.DisplayName, description = item.Description,
            category = CategoryCode(item.Kind), subcategory = item.Subcategory, rarity = item.Rarity,
            equipmentSlot = SlotCode(item.Slot), iconKey = string.IsNullOrWhiteSpace(item.IconKey) ? item.Code.Split('.').Last() : item.IconKey,
            prefabKey = string.IsNullOrWhiteSpace(item.PrefabKey) && item.Prefab ? item.Prefab.name : item.PrefabKey,
            stackLimit = item.Limit,
            unitWeightGrams = item.UnitWeightGrams, maxDurability = item.MaxDurability,
            referencePriceCents = item.ReferencePriceCents, definitionVersion = item.DefinitionVersion,
            usable = item.Usable, equippable = item.Equippable, storable = item.Storable,
            droppable = item.Droppable, discardable = item.Discardable, transferable = item.Transferable,
            tradable = item.Tradable, active = item.Active, metadataJson = item.MetadataJson,
            iconAssetPath = AssetDatabase.GetAssetPath(item.Icon), prefabAssetPath = AssetDatabase.GetAssetPath(item.Prefab)
        };

        static void ApplyRecord(ItemDefinition item, ItemRecord record)
        {
            var serialized = new SerializedObject(item);
            serialized.FindProperty("id").stringValue = record.code;
            serialized.FindProperty("displayName").stringValue = record.name;
            serialized.FindProperty("description").stringValue = record.description;
            serialized.FindProperty("category").enumValueIndex = (int)ParseCategory(record.category);
            serialized.FindProperty("subcategory").stringValue = record.subcategory;
            serialized.FindProperty("iconKey").stringValue = record.iconKey;
            serialized.FindProperty("prefabKey").stringValue = record.prefabKey;
            serialized.FindProperty("equipmentSlot").enumValueIndex = (int)ParseSlot(record.equipmentSlot);
            serialized.FindProperty("maxStack").intValue = Mathf.Max(1, record.stackLimit);
            serialized.FindProperty("unitWeightGrams").intValue = record.unitWeightGrams;
            serialized.FindProperty("rarity").stringValue = record.rarity;
            serialized.FindProperty("maxDurability").intValue = record.maxDurability;
            serialized.FindProperty("usable").boolValue = record.usable;
            serialized.FindProperty("equippable").boolValue = record.equippable;
            serialized.FindProperty("storable").boolValue = record.storable;
            serialized.FindProperty("droppable").boolValue = record.droppable;
            serialized.FindProperty("discardable").boolValue = record.discardable;
            serialized.FindProperty("transferable").boolValue = record.transferable;
            serialized.FindProperty("tradable").boolValue = record.tradable;
            serialized.FindProperty("referencePriceCents").intValue = record.referencePriceCents;
            serialized.FindProperty("active").boolValue = record.active;
            serialized.FindProperty("catalogManaged").boolValue = true;
            serialized.FindProperty("metadataJson").stringValue = record.metadataJson;
            serialized.FindProperty("definitionVersion").intValue = Mathf.Max(1, record.definitionVersion);
            serialized.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(record.iconAssetPath);
            serialized.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(record.prefabAssetPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        static bool ValidCode(string code) => !string.IsNullOrWhiteSpace(code) && code.Length <= 96 &&
            ((code[0] >= 'a' && code[0] <= 'z') || (code[0] >= '0' && code[0] <= '9')) &&
            code.All(ch => char.IsLower(ch) || char.IsDigit(ch) || ch is '.' or '_' or '-');
        static bool ValidCategory(string value) => value is "weapon" or "clothing" or "accessory" or "shoes" or "backpack" or "food" or "drink" or "medicine" or "tool" or "equipment" or "document" or "key" or "material" or "commercial" or "other" or "special";
        static bool ValidSlot(string value) => value is "head" or "face" or "torso" or "legs" or "feet" or "accessory" or "backpack" or "utility" or "hand_right";
        static string CategoryCode(Category category) => category switch
        {
            Category.Weapon => "weapon", Category.Clothing => "clothing", Category.Accessory => "accessory",
            Category.Shoes => "shoes", Category.Backpack => "backpack", Category.Food => "food",
            Category.Drink => "drink", Category.Medicine => "medicine", Category.Tool => "tool",
            Category.Equipment => "equipment", Category.Document => "document", Category.Key => "key",
            Category.Material => "material", Category.Commercial => "commercial", Category.Special => "special", _ => "other"
        };
        static string SlotCode(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Head => "head", EquipmentSlot.Face => "face", EquipmentSlot.Torso => "torso",
            EquipmentSlot.Legs => "legs", EquipmentSlot.Feet => "feet", EquipmentSlot.Accessory => "accessory",
            EquipmentSlot.Backpack => "backpack", EquipmentSlot.Utility => "utility", EquipmentSlot.RightHand => "hand_right", _ => ""
        };

        static Category ParseCategory(string value) => value switch
        {
            "weapon" => Category.Weapon, "clothing" => Category.Clothing, "accessory" => Category.Accessory,
            "shoes" => Category.Shoes, "backpack" => Category.Backpack, "food" => Category.Food,
            "drink" => Category.Drink, "medicine" => Category.Medicine, "tool" => Category.Tool,
            "equipment" => Category.Equipment, "document" => Category.Document, "key" => Category.Key,
            "material" => Category.Material, "commercial" => Category.Commercial, "special" => Category.Special,
            _ => Category.Other
        };

        static EquipmentSlot ParseSlot(string value) => value switch
        {
            "head" => EquipmentSlot.Head, "face" => EquipmentSlot.Face, "torso" => EquipmentSlot.Torso,
            "legs" => EquipmentSlot.Legs, "feet" => EquipmentSlot.Feet, "accessory" => EquipmentSlot.Accessory,
            "backpack" => EquipmentSlot.Backpack, "utility" => EquipmentSlot.Utility,
            "hand_right" => EquipmentSlot.RightHand, _ => EquipmentSlot.None
        };
    }
}
#endif
