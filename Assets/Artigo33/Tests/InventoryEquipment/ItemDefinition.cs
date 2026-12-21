using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    public enum Category { Weapon, Other }

    [CreateAssetMenu(menuName = "Artigo33/Tests/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField, TextArea] string description;
        [SerializeField] Category category;
        [SerializeField] Sprite icon;
        [SerializeField] GameObject prefab;
        [SerializeField, Min(1)] int maxStack = 1;
        [SerializeField] Vector3 socketPosition, socketEuler;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Category Kind => category;
        public Sprite Icon => icon;
        public GameObject Prefab => prefab;
        public int Limit => category == Category.Weapon ? 1 : Mathf.Max(1, maxStack);
        public Vector3 SocketPosition => socketPosition;
        public Quaternion SocketRotation => Quaternion.Euler(socketEuler);

#if UNITY_EDITOR
        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id)) id = System.Guid.NewGuid().ToString("N");
        }
#endif
    }
}
