using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    [DisallowMultipleComponent]
    public sealed class EquipmentController : MonoBehaviour
    {
        InventoryController inventory;
        Animator animator;
        Transform socket;
        GameObject model, existingPistol;
        int layer = -1;
        public ItemDefinition Equipped { get; private set; }
        internal bool Initialized => inventory != null;
        bool hiddenForPhone;
        public bool HandOccupied => Equipped && !hiddenForPhone;

        public void SetPhoneActive(bool active)
        {
            hiddenForPhone = active;
            if (model) model.SetActive(!active);
            if (animator && layer > 0) animator.SetLayerWeight(layer,
                HandOccupied && Equipped.Kind == Category.Weapon ? 1f : 0f);
        }

        public bool Initialize(InventoryController owner, Animator rig)
        {
            if (inventory || !owner || !rig || !rig.isHuman || !rig.isInitialized) return false;
            socket = rig.GetBoneTransform(HumanBodyBones.RightHand)?.Find("WeaponSocket_RightHand");
            layer = rig.GetLayerIndex("RightHandGunPose_Test");
            if (!socket || layer <= 0) return false;
            existingPistol = socket.Find("Pistol_Compact_East.Rig")?.gameObject;
            if (existingPistol) existingPistol.SetActive(false);
            inventory = owner;
            animator = rig;
            animator.SetLayerWeight(layer, 0f);
            return true;
        }

        public bool Equip(ItemDefinition item)
        {
            if (!isActiveAndEnabled || Equipped || !inventory || !animator || !socket ||
                !item || !item.Prefab || !inventory.Reserve(item)) return false;
            Equipped = item;
            try
            {
                model = existingPistol && item.Prefab.name == existingPistol.name
                    ? existingPistol : Instantiate(item.Prefab, socket, false);
                if (model != existingPistol)
                    model.transform.SetLocalPositionAndRotation(item.SocketPosition, item.SocketRotation);
                SetPhoneActive(hiddenForPhone);
                return true;
            }
            catch
            {
                Unequip();
                throw;
            }
        }

        public bool Unequip() => Clear(false);

        bool Clear(bool remember)
        {
            if (!Equipped) return false;
            if (model)
            {
                model.SetActive(false);
                if (model != existingPistol)
                {
                    model.transform.SetParent(null, false);
                    Destroy(model);
                }
                model = null;
            }
            if (animator) animator.SetLayerWeight(layer, 0f);
            if (inventory) inventory.Release(Equipped, remember);
            Equipped = null;
            return true;
        }

        void OnDisable() => Clear(true);

        void OnEnable()
        {
            if (!inventory) return;
            var entries = new System.Collections.Generic.List<InventoryEntry>();
            inventory.GetEntries(entries);
            foreach (var entry in entries)
                if (inventory.WasEquipped(entry.Item)) Equip(entry.Item);
        }
    }
}
