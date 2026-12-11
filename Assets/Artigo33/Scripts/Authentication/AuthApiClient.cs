using System;
using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class AuthApiClient
    {
        [Serializable] private sealed class Credentials { public string email, password; }
        [Serializable] private sealed class Registration { public string email, username, password; }
        [Serializable] private sealed class RefreshInput { public string refreshToken; }

        private readonly ApiClient api;
        public AuthApiClient(ApiClient api) { this.api = api; }

        public Task<TokenResponse> Login(string email, string password) =>
            api.Send<TokenResponse>("POST", "/auth/login", new Credentials { email = email, password = password }, false);
        public Task<TokenResponse> Register(string email, string username, string password) =>
            api.Send<TokenResponse>("POST", "/auth/register", new Registration { email = email, username = username, password = password }, false);
        public Task<TokenResponse> Refresh(string token) =>
            api.Send<TokenResponse>("POST", "/auth/refresh", new RefreshInput { refreshToken = token }, false);
        public Task Logout(string token) =>
            api.Send<object>("POST", "/auth/logout", new RefreshInput { refreshToken = token }, false);
        public Task<AccountProfile> Profile() => api.Send<AccountProfile>("GET", "/auth/me");
    }
}
