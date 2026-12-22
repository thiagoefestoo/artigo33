#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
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

            // A short QA-only delay allows local login to complete while keeping both
            // independently started clients close enough for reciprocal motion sampling.
            var shortDelay = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("-a33-qa-motion-delay-seconds=", StringComparison.OrdinalIgnoreCase));
            DateTime startAt;
            if (shortDelay != null && int.TryParse(shortDelay.Substring(shortDelay.IndexOf('=') + 1), out int delay))
                startAt = DateTime.UtcNow.AddSeconds(Mathf.Clamp(delay, 10, 180));
            else
            {
                long interval = TimeSpan.FromMinutes(5).Ticks;
                long startTicks = (DateTime.UtcNow.Ticks / interval + 1) * interval + TimeSpan.FromSeconds(10).Ticks;
                startAt = new DateTime(startTicks, DateTimeKind.Utc);
            }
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
            if (clientB) yield return VehicleCycle();
            Debug.Log("[A33MotionQA] Cycle complete.");
        }

        sealed class ArmSample
        {
            public BodyAnimation body;
            public Quaternion left, right;
            public float leftMax, rightMax;
        }

        IEnumerator Phase(string name, Vector2 input, bool walk, float duration)
        {
            player.SetMotionPreviewInput(input, walk);
            Debug.Log($"[A33MotionQA] phase={name} start xyz={player.transform.position.ToString("F3")}");
            float end = Time.unscaledTime + duration;
            var arms = new Dictionary<int, ArmSample>();
            while (Time.unscaledTime < end)
            {
                Debug.Log($"[A33MotionQA] phase={name} xyz={player.transform.position.ToString("F3")} grounded={player.GetComponent<CharacterController>()?.isGrounded}");
                foreach (var body in FindObjectsByType<BodyAnimation>(FindObjectsSortMode.None))
                {
                    var animator = body ? body.VisualAnimator : null;
                    if (!animator || !animator.isHuman) continue;
                    var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    if (!left || !right) continue;
                    int key = body.GetHashCode();
                    if (!arms.TryGetValue(key, out var sample))
                    {
                        sample = new ArmSample { body = body, left = left.localRotation, right = right.localRotation };
                        arms.Add(key, sample);
                    }
                    sample.leftMax = Mathf.Max(sample.leftMax, Quaternion.Angle(sample.left, left.localRotation));
                    sample.rightMax = Mathf.Max(sample.rightMax, Quaternion.Angle(sample.right, right.localRotation));
                }
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log($"[A33MotionQA] phase={name} end xyz={player.transform.position.ToString("F3")}");
            foreach (var sample in arms.Values)
                Debug.Log($"[A33MotionQA][Arms] phase={name} side={(sample.body.IsLocal ? "local" : "remote")} mxm={sample.body.VisualMxMActive} speed={sample.body.VisualAnimator.GetFloat("MoveSpeed"):0.000} upperArmDeltaDegL={sample.leftMax:0.0} upperArmDeltaDegR={sample.rightMax:0.0}");
        }

        IEnumerator VehicleCycle()
        {
            var driver = player.GetComponent<VehicleDriver>();
            var camera = Camera.main;
            var car = FindObjectsByType<VehicleInteraction>(FindObjectsSortMode.None)
                .Where(c => c && c.IsDriver).OrderBy(c => (c.entry.position - player.transform.position).sqrMagnitude).FirstOrDefault();
            if (!driver || !camera || !car)
            {
                Debug.LogWarning("[A33MotionQA][Vehicle] skipped: local driver, camera, or vehicle unavailable.");
                yield break;
            }

            Debug.Log($"[A33MotionQA][Vehicle] approach-start player={player.transform.position:F3} entry={car.entry.position:F3}");
            float side = car.rightSide ? 1f : -1f;
            // Go around the front corner first. A straight line to the door marker can
            // terminate at the vehicle collider even though the player is still out of range.
            var outsideCorner = car.transform.TransformPoint(side * 3f, 0f, 1.65f);
            yield return NavigateTo(camera, outsideCorner, 24f);
            var doorApproach = car.transform.TransformPoint(side * 2.65f, 0f, -0.35f);
            yield return NavigateTo(camera, doorApproach, 12f);
            player.SetMotionPreviewInput(Vector2.zero, false);
            Debug.Log($"[A33MotionQA][Vehicle] near={car && car.Near(player.transform.position)} player={player.transform.position:F3} entry={car.entry.position:F3}");
            if (!driver.QaRequestNearestVehicle())
            {
                Debug.LogWarning("[A33MotionQA][Vehicle] entry request rejected by the standard proximity/availability checks.");
                yield break;
            }
            float enterDeadline = Time.unscaledTime + 12f;
            while (!driver.QaIsRiding && Time.unscaledTime < enterDeadline) yield return null;
            Debug.Log($"[A33MotionQA][Vehicle] seated={driver.QaIsRiding}");
            if (!driver.QaIsRiding) yield break;
            float drivingDeadline = Time.unscaledTime + 12f;
            while (!driver.QaIsDriving && Time.unscaledTime < drivingDeadline) yield return null;
            Debug.Log($"[A33MotionQA][Vehicle] driving={driver.QaIsDriving}");
            if (!driver.QaIsDriving) yield break;
            yield return new WaitForSeconds(2.5f);
            bool exitRequested = driver.QaRequestVehicleExit();
            Debug.Log($"[A33MotionQA][Vehicle] exit-requested={exitRequested}");
            float exitDeadline = Time.unscaledTime + 10f;
            while (driver.QaIsRiding && Time.unscaledTime < exitDeadline) yield return null;
            Debug.Log($"[A33MotionQA][Vehicle] released={ !driver.QaIsRiding }");
            float resumeDeadline = Time.unscaledTime + 3f;
            Func<bool> localMxMActive = () => FindObjectsByType<BodyAnimation>(FindObjectsSortMode.None)
                .Any(x => x && x.IsLocal && x.VisualMxMActive);
            while (Time.unscaledTime < resumeDeadline && !localMxMActive()) yield return null;
            Debug.Log($"[A33MotionQA][Vehicle] mxm-resumed={localMxMActive()}");
        }

        IEnumerator NavigateTo(Camera camera, Vector3 target, float timeout)
        {
            float deadline = Time.unscaledTime + timeout;
            while (Time.unscaledTime < deadline && Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude > .75f)
            {
                Vector3 to = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).normalized;
                Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                var input = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, forward)), 1f);
                player.SetMotionPreviewInput(input, false);
                yield return null;
            }
            Debug.Log($"[A33MotionQA][Vehicle] waypoint={target:F3} player={player.transform.position:F3} distance={Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude:0.00}");
        }
    }
}
#endif
