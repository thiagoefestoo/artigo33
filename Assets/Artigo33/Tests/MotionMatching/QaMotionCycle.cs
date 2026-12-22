#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Artigo33.Tests.MotionMatching
{
    /// <summary>Opt-in QA-only motion sequence. Drives the real local CharacterController and network path.</summary>
    internal sealed class QaMotionCycle : MonoBehaviour
    {
        static bool requested;
        PlayerController player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartOptIn()
        {
            requested = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-a33-qa-motion-cycle", StringComparison.OrdinalIgnoreCase));
            if (!requested) return;
            var host = new GameObject("[QA] Motion Matching cycle");
            DontDestroyOnLoad(host);
            host.AddComponent<QaMotionCycle>();
            Debug.Log("[A33MotionQA] Opt-in cycle enabled; using the production PlayerController/CharacterController path.");
        }

        IEnumerator Start()
        {
            while (!player)
            {
                player = FindObjectsByType<PlayerController>(FindObjectsSortMode.None).FirstOrDefault(p => p && p.WorldReady);
                yield return new WaitForSeconds(0.25f);
            }

            // Both clients independently compute the same next five-minute UTC boundary.
            // This gives the operator time to enter both sessions and aligns the motion traces.
            long interval = TimeSpan.FromMinutes(5).Ticks;
            long startTicks = (DateTime.UtcNow.Ticks / interval + 1) * interval + TimeSpan.FromSeconds(10).Ticks;
            var startAt = new DateTime(startTicks, DateTimeKind.Utc);
            Debug.Log($"[A33MotionQA] paired-cycle scheduled UTC={startAt:O}");
            while (DateTime.UtcNow < startAt) yield return null;

            bool clientB = Environment.GetCommandLineArgs().Any(a => a == "-a33-qa-motion-client-b");
            yield return Phase("separate-players", clientB ? Vector2.right : Vector2.left, true, 0.35f);
            yield return Phase("walk-up-ramp", Vector2.up, true, 4.5f);
            yield return Phase("stop-on-platform", Vector2.zero, false, 1.5f);
            yield return Phase("walk-down-ramp", Vector2.down, true, 4.5f);
            yield return Phase("stop-on-ground", Vector2.zero, false, 1.25f);
            yield return Phase("run-up-platform", Vector2.up, false, 2f);
            yield return Phase("run-off-platform", Vector2.up, false, 1.4f);
            yield return Phase("fall-and-land", Vector2.zero, false, 2f);
            yield return Phase("turn-right", Vector2.right, false, 1f);
            yield return Phase("turn-left", Vector2.left, false, 1f);
            yield return Phase("final-stop", Vector2.zero, false, 2f);
            player.SetMotionPreviewInput(Vector2.zero, false);
            Debug.Log("[A33MotionQA] Cycle complete.");
        }

        IEnumerator Phase(string name, Vector2 input, bool walk, float duration)
        {
            player.SetMotionPreviewInput(input, walk);
            Debug.Log($"[A33MotionQA] phase={name} start xyz={player.transform.position.ToString("F3")}");
            float end = Time.unscaledTime + duration;
            while (Time.unscaledTime < end)
            {
                Debug.Log($"[A33MotionQA] phase={name} xyz={player.transform.position.ToString("F3")} grounded={player.GetComponent<CharacterController>()?.isGrounded}");
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log($"[A33MotionQA] phase={name} end xyz={player.transform.position.ToString("F3")}");
        }
    }
}
#endif
