#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Artigo33.Tests
{
    /// <summary>
    /// Temporary, opt-in QA geometry. It never runs in Release or without the explicit command-line flag.
    /// Both local QA clients create identical static geometry; it is not a network gameplay feature.
    /// </summary>
    internal static class QaVerticalRampScaffold
    {
        const string Flag = "-a33-qa-vertical-ramp";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Flag) < 0) return;
            var host = new GameObject("A33 QA vertical ramp scaffold (temporary)");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<RampInstaller>();
        }

        sealed class RampInstaller : MonoBehaviour
        {
            bool installed;

            void Update()
            {
                if (installed || SceneManager.GetActiveScene().name != SceneLoader.World) return;
                var presence = UnityEngine.Object.FindFirstObjectByType<WorldPresence>();
                if (!presence || !presence.isActiveAndEnabled) return;

                installed = true;
                BuildRamp();
            }

            static void BuildRamp()
            {
                const float width = 4f;
                const float rise = 2.4f;
                const float length = 8f;
                const float startZ = 1.5f;
                const float platformLength = 3f;
                const float groundY = .08f;
                var root = new GameObject("A33 QA ramp and raised platform").transform;
                root.position = new Vector3(0, groundY, startZ);

                var ramp = new GameObject("QA ramp — rise 2.4 m over 8 m");
                ramp.transform.SetParent(root, false);
                var mesh = new Mesh { name = "Temporary QA ramp mesh" };
                float half = width * .5f;
                mesh.vertices = new[]
                {
                    new Vector3(-half, 0, 0), new Vector3(half, 0, 0),
                    new Vector3(-half, rise, length), new Vector3(half, rise, length)
                };
                mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                ramp.AddComponent<MeshFilter>().sharedMesh = mesh;
                ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
                var rampRenderer = ramp.AddComponent<MeshRenderer>();

                var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.name = "QA raised platform — 2.4 m";
                platform.transform.SetParent(root, false);
                platform.transform.localPosition = new Vector3(0, rise - .15f, length + platformLength * .5f);
                platform.transform.localScale = new Vector3(width, .3f, platformLength);

                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = new Color(1f, .39f, .16f, 1f);
                rampRenderer.sharedMaterial = material;
                platform.GetComponent<MeshRenderer>().sharedMaterial = material;
                Debug.Log($"[WorldVerticalQA] Temporary ramp active at {root.position}; rise={rise}m, run={length}m, top={rise}m.");
            }
        }
    }
}
#endif
