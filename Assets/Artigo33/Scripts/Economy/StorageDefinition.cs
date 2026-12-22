using UnityEngine;

namespace Artigo33.Economy
{
    [CreateAssetMenu(menuName="ARTIGO33/Economia/Armazenamento pessoal",fileName="StorageDefinition")]
    public sealed class StorageDefinition : ScriptableObject
    {
        public string code="qa.personal.deposit";
        public string displayName="Depósito pessoal QA";
        public string type="PERSONAL";
        public Vector3 interactionPoint;
        [Min(1)] public float interactionRadius=4.5f;
        [Min(1)] public int capacitySlots=30;
        [Min(0)] public int capacityWeightGrams=50000;
        public bool active=true;
        [Min(1)] public int configurationVersion=1;
        public bool qaOnly=true;
    }
}
