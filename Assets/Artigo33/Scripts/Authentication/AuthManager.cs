using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class AuthManager
    {
        private readonly TokenManager tokens;
        private readonly AuthApiClient api;
        public AuthManager(TokenManager tokens, AuthApiClient api)
        {
            this.tokens = tokens;
            this.api = api;
            tokens.RefreshRequest = api.Refresh;
        }

        public async Task<bool> Restore()
        {
            if (!tokens.Restore()) return false;
            try { await api.Profile(); return true; }
            catch (ApiException error) when (error.Status == 401) { tokens.Clear(); return false; }
        }

        public async Task Login(string email, string password) => tokens.Save(await api.Login(email.Trim(), password));
        public async Task Register(string email, string username, string password) =>
            tokens.Save(await api.Register(email.Trim(), username.Trim(), password));

        public async Task Logout()
        {
            try
            {
                if (tokens.RefreshToken != null) await api.Logout(tokens.RefreshToken);
            }
            catch (ApiException error) when (error.Status == 401) { }
            tokens.Clear();
        }

        public void ClearLocalSession() => tokens.Clear();
    }
}
