using UnityEngine;

namespace Artigo33.Combat
{
    public sealed class PistolConfig : ScriptableObject
    {
        [Min(1)] public int capacity;
        [Min(0)] public int startingReserve;
        [Min(0.01f)] public float interval;
        [Min(1f)] public float range;
        public LayerMask layers;
        public RuntimeAnimatorController controller;
        public AnimationClip reload;
        public AudioClip shotSound, reloadSound;
    }
}
