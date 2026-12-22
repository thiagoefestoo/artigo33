using System;
using UnityEngine;

namespace Artigo33
{
    [CreateAssetMenu(menuName = "ARTIGO33/Configuração da API")]
    public sealed class ApiConfig : ScriptableObject
    {
        [SerializeField] private string baseUrl = "";
        private static string activeAddress;

        public static bool IsDevelopmentEnvironment
        {
            get
            {
#if UNITY_EDITOR
                return Environment.GetEnvironmentVariable("ARTIGO33_USE_PRODUCTION_API") != "1";
#else
                return Debug.isDebugBuild;
#endif
            }
        }

        public static string EnvironmentLabel => IsDevelopmentEnvironment
            ? Application.isEditor ? "AMBIENTE QA / DEVELOPMENT" : "AMBIENTE QA"
            : "AMBIENTE PRODUCTION";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAddress() => activeAddress = null;

#if UNITY_EDITOR
        /// <summary>Clears the cached origin after the Editor environment is switched from its menu.</summary>
        public static void ResetAddressForEditor() => activeAddress = null;
#endif

        public static string Address()
        {
            return activeAddress ??= ConfiguredAddress(IsDevelopmentEnvironment);
        }

        public static string ConfiguredAddress(bool development)
        {
            var resource = development ? "Artigo33ApiDevelopment" : "Artigo33ApiProduction";
            var asset = Resources.Load<ApiConfig>(resource);
            if (!asset || !Uri.TryCreate(asset.baseUrl?.Trim(), UriKind.Absolute, out var uri) ||
                !string.IsNullOrEmpty(uri.UserInfo + uri.Query + uri.Fragment) || uri.AbsolutePath != "/")
                throw new InvalidOperationException($"Configure a origem da API em {resource}.");

            if (development && (uri.Scheme == Uri.UriSchemeHttps || (uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)))
                return uri.GetLeftPart(UriPartial.Authority);

            var host = uri.IdnHost.TrimEnd('.');
            if (!development && uri.Scheme == Uri.UriSchemeHttps && !uri.IsLoopback &&
                uri.HostNameType == UriHostNameType.Dns && host.Contains(".") &&
                !host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) &&
                !host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
                return uri.GetLeftPart(UriPartial.Authority);

            throw new InvalidOperationException($"Configure uma origem HTTPS pública em {resource}.");
        }
    }
}
