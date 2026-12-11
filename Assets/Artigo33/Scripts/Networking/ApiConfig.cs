using System;
using UnityEngine;

namespace Artigo33
{
    [CreateAssetMenu(menuName = "ARTIGO33/Configuração da API")]
    public sealed class ApiConfig : ScriptableObject
    {
        [SerializeField] private string baseUrl = "";
        private static string activeAddress;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAddress() => activeAddress = null;

        public static string Address()
        {
#if UNITY_EDITOR
            var development = Environment.GetEnvironmentVariable("ARTIGO33_USE_PRODUCTION_API") != "1";
#elif DEVELOPMENT_BUILD
            const bool development = true;
#else
            const bool development = false;
#endif
            return activeAddress ??= ConfiguredAddress(development);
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
