using UnityEngine;

namespace Artigo33
{
    public sealed class PlayerCameraController : MonoBehaviour
    {
        public Transform Target { private get; set; }

        private void LateUpdate()
        {
            if (!Target) return;
            transform.position = Target.position + new Vector3(0, 5, -8);
            transform.LookAt(Target.position + Vector3.up);
        }
    }
}
