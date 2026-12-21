using System;
using UnityEngine;
using Artigo33.Tests.InventoryEquipment;

namespace Artigo33.Economy
{
    [Serializable]
    public sealed class StoreProductDefinition
    {
        public string itemCode;
        public ItemDefinition item;
        [Min(1)] public int buyPriceReais=1;
        [Min(1)] public int sellPriceReais=1;
        [Min(0)] public int stock=10;
        [Min(1)] public int maxBuyQuantity=10;
        [Min(1)] public int maxSellQuantity=10;
        public bool enabled=true;
        public bool arbitrageApproved;
    }

    [CreateAssetMenu(menuName="ARTIGO33/Economia/Estabelecimento",fileName="StoreDefinition")]
    public sealed class StoreDefinition : ScriptableObject
    {
        public string code;
        public string displayName;
        [TextArea] public string description;
        public string category="convenience";
        public Vector3 interactionPoint;
        [Min(1)] public float interactionRadius=3;
        public bool active=true;
        [Min(1)] public int configurationVersion=1;
        public bool qaOnly=true;
        public StoreProductDefinition[] products=Array.Empty<StoreProductDefinition>();
    }
}
