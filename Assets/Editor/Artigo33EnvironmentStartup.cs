#if UNITY_EDITOR
using System;
using Artigo33;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Artigo33.EditorTools
{
    public static class Artigo33EnvironmentStartup
    {
        const string LoginScene = "Assets/Artigo33/Scenes/LoginScene.unity";
        const string ProductionOrigin = "https://artigo33.onrender.com";
        const string ProductionVariable = "ARTIGO33_USE_PRODUCTION_API";

        [MenuItem("ARTIGO33/Ambiente/Production API e LoginScene")]
        public static void UseProductionAndOpenLogin()
        {
            SelectEnvironment(true);
        }

        [MenuItem("ARTIGO33/Ambiente/QA-Development API e LoginScene")]
        public static void UseDevelopmentAndOpenLogin()
        {
            SelectEnvironment(false);
        }

        // Called by Tools/Start-Artigo33-Unity.ps1 after Unity starts with the chosen
        // process environment. It intentionally never opens Play Mode or authenticates.
        public static void OpenLoginForInheritedEnvironment()
        {
            OpenLogin(Environment.GetEnvironmentVariable(ProductionVariable) == "1");
        }

        static void SelectEnvironment(bool production)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Pare o Play Mode antes de trocar o endpoint.");

            Environment.SetEnvironmentVariable(ProductionVariable, production ? "1" : "0", EnvironmentVariableTarget.Process);
            ApiConfig.ResetAddressForEditor();
            OpenLogin(production);
        }

        static void OpenLogin(bool production)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Pare o Play Mode antes de abrir a LoginScene.");

            ApiConfig.ResetAddressForEditor();
            var endpoint = ApiConfig.Address();
            if (production && !string.Equals(endpoint, ProductionOrigin, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("O perfil Production não resolveu para o host oficial esperado.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.OpenScene(LoginScene, OpenSceneMode.Single);
            Debug.Log($"[ARTIGO33] Perfil {(production ? "PRODUCTION" : "QA / DEVELOPMENT")} ativo. Endpoint da API: {endpoint}. Autenticação permanece manual.");
        }
    }
}
#endif
