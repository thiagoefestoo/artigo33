using UnityEngine;

namespace Artigo33
{
    /// <summary>
    /// Receives the source locomotion clips' footstep events. Audio is intentionally left to a
    /// later character-audio system; consuming the event keeps the preview and character free
    /// of missing-receiver errors in the meantime.
    /// </summary>
    public sealed class CharacterAnimationEventReceiver : MonoBehaviour
    {
        public void OnFootstep(AnimationEvent animationEvent)
        {
            // The imported clip emits this event at each foot plant. No audio source is configured yet.
        }
    }
}
