using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class InventoryPickup : MonoBehaviour
    {
        [SerializeField] ItemDefinition item;
        [SerializeField, Min(1)] int quantity = 1;
        [SerializeField] bool destroyOnCollect = true;

        public bool TryCollect(InventoryController inventory)
        {
            if (!inventory || !item || !inventory.Collect(item, quantity)) return false;
            if (destroyOnCollect) Destroy(gameObject);
            return true;
        }

        void OnTriggerEnter(Collider other)
        {
            var inventory = other.GetComponentInParent<InventoryController>();
            TryCollect(inventory);
        }
    }
}
