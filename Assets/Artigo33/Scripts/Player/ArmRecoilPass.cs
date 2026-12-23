using UnityEngine;

namespace Artigo33
{
    // LocalPistol (200) must sample the original muzzle before the visual offset.
    [DefaultExecutionOrder(210), DisallowMultipleComponent]
    public sealed class ArmRecoilPass : MonoBehaviour
    {
        internal ShoulderPose pose;
        void LateUpdate()
        {
            if (pose) pose.ApplyVisualRecoil(5.46f);
        }
    }
}
