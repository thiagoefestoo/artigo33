using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    [RequireComponent(typeof(InventoryController), typeof(EquipmentController))]
    public sealed class InventoryEquipmentTest : MonoBehaviour
    {
        public Animator rig;
        public ItemDefinition item;
        public Camera view;
        InventoryController inventory;
        EquipmentController equipment;
        Transform hand;
        bool close, walking, ready;
        float orbit = 30f;
        int cycles;

        void Start()
        {
            inventory = GetComponent<InventoryController>();
            equipment = GetComponent<EquipmentController>();
            ready = item && item.Prefab && inventory.Add(item) && equipment.Initialize(inventory, rig);
            if (!ready)
            {
                Debug.LogError("Falha na configuração do item, Animator, camada ou socket.", this);
                return;
            }
            hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        }

        void LateUpdate()
        {
            if (!ready) return;
            Vector3 focus = close ? hand.position : transform.position + Vector3.up * 0.95f;
            Vector3 direction = Quaternion.Euler(0, orbit, 0) * Vector3.forward;
            view.transform.position = focus + direction * (close ? 0.58f : 2.9f);
            view.transform.LookAt(focus);
        }

        void OnGUI()
        {
            if (!ready) return;
            GUILayout.BeginArea(new Rect(12, 12, 225, 280), GUI.skin.box);
            GUILayout.Label("INVENTÁRIO   /   4.4C");
            GUILayout.Label(new GUIContent(item.DisplayName, item.Icon ? item.Icon.texture : null));
            GUILayout.Label(item.Description);
            GUILayout.Label($"Disponível {inventory.Available(item)}   •   Total {inventory.Owned(item)}");
            GUILayout.Label(equipment.Equipped ? "Equipada na mão direita" : "Desarmado");
            if (GUILayout.Button(equipment.Equipped ? "Desequipar" : "Equipar"))
            {
                if (!equipment.Equipped) equipment.Equip(item);
                else if (equipment.Unequip()) cycles++;
            }
            if (GUILayout.Button(close ? "Corpo inteiro" : "Detalhe da mão")) close = !close;
            GUILayout.Label("Girar câmera");
            orbit = GUILayout.HorizontalSlider(orbit, -180f, 180f);
            if (GUILayout.Button(walking ? "Parar" : "Caminhar no lugar"))
            {
                walking = !walking;
                rig.SetFloat("MoveSpeed", walking ? 0.45f : 0f);
            }
            GUILayout.Label($"Ciclos completos   {cycles}");
            GUILayout.EndArea();
        }
    }
}
