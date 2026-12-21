#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Artigo33.Tests.Authentication
{
    public static class AuthSessionPersistenceProbe
    {
        [MenuItem("ARTIGO33/QA/Validate login required each launch")]
        public static void Run()
        {
            string directory = Application.persistentDataPath;
            Directory.CreateDirectory(directory);
            string legacy = Path.Combine(directory, "artigo33-session-qa-probe-" + Guid.NewGuid().ToString("N") + ".dat");
            File.WriteAllBytes(legacy, new byte[] { 1, 2, 3, 4 });
            var tokens = new TokenManager();
            try
            {
                if (tokens.Restore()) throw new InvalidOperationException("A legacy session was restored.");
                if (File.Exists(legacy)) throw new InvalidOperationException("A legacy token file was not removed.");
                tokens.Save(new TokenResponse { accessToken = "qa-memory-access", refreshToken = "qa-memory-refresh", expiresIn = 60 });
                if (!tokens.HasSession) throw new InvalidOperationException("An active in-memory login was not retained.");
                if (Directory.EnumerateFiles(directory, "artigo33-session-*.dat*", SearchOption.TopDirectoryOnly).Any())
                    throw new InvalidOperationException("A login token was persisted to disk.");
                tokens.Clear();
                if (tokens.HasSession) throw new InvalidOperationException("Logout did not clear the in-memory session.");
                Debug.Log("A33_AUTH_SESSION_OK: old session discarded; active tokens remain memory-only; clear/logout passed.");
            }
            finally
            {
                tokens.Clear();
                if (File.Exists(legacy)) File.Delete(legacy);
            }
        }
    }
}
#endif
