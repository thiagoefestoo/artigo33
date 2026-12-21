using UnityEngine;

namespace Artigo33
{
    public sealed class LoadingSpinner : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
    }
}
