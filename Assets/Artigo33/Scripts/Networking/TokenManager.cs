using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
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
        private static string FilePath
        {
            get
            {
                using var hash = SHA256.Create();
                var origin = Encoding.UTF8.GetBytes(ApiConfig.Address());
                var key = BitConverter.ToString(hash.ComputeHash(origin)).Replace("-", "");
                return Path.Combine(Application.persistentDataPath, $"artigo33-session-{key}.dat");
            }
        }
        public string RefreshToken => refresh;

        public bool Restore()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                if (File.Exists(FilePath)) refresh = Encoding.UTF8.GetString(Protect(File.ReadAllBytes(FilePath), false));
            }
            catch (Exception error) { Debug.LogWarning("Sessão protegida indisponível: " + error.GetType().Name); }
#endif
            return !string.IsNullOrEmpty(refresh);
        }

        public void Save(TokenResponse response)
        {
            if (response == null || string.IsNullOrEmpty(response.accessToken) || string.IsNullOrEmpty(response.refreshToken))
                throw new InvalidOperationException("A API retornou uma sessão inválida.");
            access = response.accessToken;
            refresh = response.refreshToken;
            expiry = DateTimeOffset.UtcNow.AddSeconds(response.expiresIn - 20);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                var temp = FilePath + ".tmp";
                File.WriteAllBytes(temp, Protect(Encoding.UTF8.GetBytes(refresh), true));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            }
            catch (Exception error) { Debug.LogWarning("Falha ao guardar a sessão: " + error.GetType().Name); }
#endif
        }

        public void Clear()
        {
            access = refresh = null;
            expiry = default;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try { File.Delete(FilePath); File.Delete(FilePath + ".tmp"); }
            catch (Exception error) { Debug.LogWarning("Falha ao remover a sessão local: " + error.GetType().Name); }
#endif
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

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct Blob { public int size; public IntPtr data; }

        [DllImport("Crypt32.dll", SetLastError = true)]
        private static extern bool CryptProtectData(ref Blob input, IntPtr description, IntPtr entropy,
            IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("Crypt32.dll", SetLastError = true)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy,
            IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("Kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);

        private static byte[] Protect(byte[] bytes, bool encrypt)
        {
            var input = new Blob { size = bytes.Length, data = Marshal.AllocHGlobal(bytes.Length) };
            Blob output = default;
            try
            {
                Marshal.Copy(bytes, 0, input.data, bytes.Length);
                var ok = encrypt
                    ? CryptProtectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output)
                    : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                var result = new byte[output.size];
                Marshal.Copy(output.data, result, 0, result.Length);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(input.data);
                if (output.data != IntPtr.Zero) LocalFree(output.data);
            }
        }
#endif
    }
}
