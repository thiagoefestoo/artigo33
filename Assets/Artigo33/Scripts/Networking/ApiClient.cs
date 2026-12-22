using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Artigo33
{
    public sealed class ApiClient
    {
        private readonly TokenManager tokens;
        public ApiClient(TokenManager tokens) { this.tokens = tokens; }
        internal Task<string> WorldAccess(string stale = null) =>
            stale == null ? tokens.Access() : tokens.Renew(stale);

        public async Task<T> Send<T>(string method, string path, object body = null, bool authenticated = true)
        {
            var access = authenticated ? await tokens.Access() : null;
            try { return await Request<T>(method, path, body, access); }
            catch (ApiException error) when (authenticated && error.Status == 401)
            {
                return await Request<T>(method, path, body, await tokens.Renew(access));
            }
        }

        private static async Task<T> Request<T>(string method, string path, object data, string access)
        {
            using var request = new UnityWebRequest(ApiConfig.Address() + path, method);
            request.timeout = 15;
            request.redirectLimit = 0;
            request.downloadHandler = new DownloadHandlerBuffer();
            if (data != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(access)) request.SetRequestHeader("Authorization", "Bearer " + access);
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
            var json = request.downloadHandler.text;
            if (request.result != UnityWebRequest.Result.Success)
            {
                if (request.responseCode <= 0) throw new ApiException(0, "Falha de conex\u00e3o com a API. Tente novamente.");
                string message = null;
                try { message = JsonUtility.FromJson<ApiError>(json)?.message; }
                catch (ArgumentException) { }
                if (!string.IsNullOrEmpty(message) && message.IndexOf("uuid", StringComparison.OrdinalIgnoreCase) >= 0)
                    Debug.LogError($"API UUID validation failed: {method} {DiagnosticRoute(path)} status={request.responseCode}. Request credentials and body omitted.");
                throw new ApiException(request.responseCode, message ?? $"A API recusou a opera\u00e7\u00e3o ({request.responseCode}).");
            }
            if (string.IsNullOrWhiteSpace(json)) return default;
            if (typeof(T) == typeof(CharacterList) || typeof(T) == typeof(Artigo33.Tests.InventoryEquipment.ItemCatalogResponse) ||
                typeof(T) == typeof(StoreListResponse) || typeof(T) == typeof(PlayerTradeNearbyResponse) ||
                typeof(T) == typeof(PlayerTradeActiveResponse) || typeof(T) == typeof(PlayerTradeInventoryResponse))
                json = "{\"items\":" + json + "}";
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { throw new ApiException(request.responseCode, "Resposta inv\u00e1lida da API."); }
        }

        private static string DiagnosticRoute(string path)
        {
            var parts = (path ?? string.Empty).Split('/');
            for (int i = 0; i < parts.Length; i++)
                if (Guid.TryParse(parts[i], out _)) parts[i] = "{uuid}";
            return "/" + string.Join("/", parts).TrimStart('/');
        }
    }
}