using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class TokenManager
    {
        private string access;
        private string refresh;
        private DateTimeOffset expiry;
        private Task<string> pending;
        public Func<string, Task<TokenResponse>> RefreshRequest { private get; set; }
        public string RefreshToken => refresh;
        public bool HasSession => !string.IsNullOrEmpty(refresh);

        public bool Restore()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Older builds persisted a DPAPI-protected refresh token. Delete it without
            // reading or using it, including stale files for other configured API origins.
            try
            {
                string directory = Application.persistentDataPath;
                if (Directory.Exists(directory))
                    foreach (string file in Directory.EnumerateFiles(directory, "artigo33-session-*.dat*", SearchOption.TopDirectoryOnly))
                        File.Delete(file);
            }
            catch (Exception error) { Debug.LogWarning("Sessões persistidas antigas não puderam ser removidas: " + error.GetType().Name); }
#endif
            access = refresh = null;
            expiry = default;
            return false;
        }

        public void Save(TokenResponse response)
        {
            if (response == null || string.IsNullOrEmpty(response.accessToken) || string.IsNullOrEmpty(response.refreshToken))
                throw new InvalidOperationException("A API retornou uma sessão inválida.");
            access = response.accessToken;
            refresh = response.refreshToken;
            expiry = DateTimeOffset.UtcNow.AddSeconds(response.expiresIn - 20);
        }

        public void Clear()
        {
            access = refresh = null;
            expiry = default;
        }

        public Task<string> Access() => access != null && DateTimeOffset.UtcNow < expiry ? Task.FromResult(access) : Renew(access);

        public async Task<string> Renew(string stale)
        {
            if (access != null && access != stale && DateTimeOffset.UtcNow < expiry) return access;
            if (pending != null) return await pending;
            if (string.IsNullOrEmpty(refresh)) throw new ApiException(401, "Entre na sua conta.");
            pending = Rotate(refresh);
            try { return await pending; }
            finally { pending = null; }
        }

        private async Task<string> Rotate(string previous)
        {
            try
            {
                var response = await RefreshRequest(previous);
                if (refresh != previous) throw new ApiException(401, "Sessão encerrada.");
                Save(response);
                return access;
            }
            catch (ApiException error) when (error.Status == 401)
            {
                if (refresh == previous) Clear();
                throw;
            }
        }

    }
}
