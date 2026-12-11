using System;
using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class CharacterApiClient
    {
        [Serializable] private sealed class Creation { public string name; public Appearance appearance; }
        [Serializable] private sealed class UpdateAppearance { public Appearance appearance; }

        private readonly ApiClient api;
        public CharacterApiClient(ApiClient api) { this.api = api; }
        public async Task<CharacterData[]> List() => (await api.Send<CharacterList>("GET", "/characters")).items;
        public Task<CharacterData> Create(string name, Appearance appearance) =>
            api.Send<CharacterData>("POST", "/characters", new Creation { name = name.Trim(), appearance = appearance });
        public Task<CharacterData> Get(string id) => api.Send<CharacterData>("GET", "/characters/" + id);
        public Task<CharacterData> Select(string id) => api.Send<CharacterData>("POST", "/characters/" + id + "/select");
        public Task<CharacterData> Update(string id, Appearance appearance) =>
            api.Send<CharacterData>("PATCH", "/characters/" + id, new UpdateAppearance { appearance = appearance });
        public Task Delete(string id) => api.Send<object>("DELETE", "/characters/" + id);
    }
}
