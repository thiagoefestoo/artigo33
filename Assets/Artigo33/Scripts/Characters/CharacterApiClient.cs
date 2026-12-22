using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class CharacterApiClient
    {
        [Serializable] private sealed class Creation { public string requestId, name; public Appearance appearance; }
        [Serializable] private sealed class UpdateAppearance { public int appearanceVersion; public Appearance appearance; }

        private readonly ApiClient api;
        public CharacterApiClient(ApiClient api) { this.api = api; }
        public async Task<CharacterData[]> List()
        {
            var response = await api.Send<CharacterList>("GET", "/characters");
            if (response?.items == null)
                throw new ApiException(502, "A API retornou uma lista de personagens inválida.");
            if (response.items.Length > 3 || Array.Exists(response.items, item => item == null ||
                !Guid.TryParse(item.id, out _) || string.IsNullOrWhiteSpace(item.name)))
                throw new ApiException(502, "A API retornou dados de personagem inválidos.");
            return response.items;
        }
        public async Task<CharacterData> Create(string name, Appearance appearance)
        {
            var input = new Creation
            {
                name = name.Trim(),
                appearance = new Appearance { body = appearance.body, hair = appearance.hair, outfitColor = appearance.outfitColor }
            };
            var account = await new AuthApiClient(api).Profile();
            if (!Guid.TryParse(account?.id, out var userId))
                throw new ApiException(502, "Perfil de conta inv\u00e1lido.");

            // Only a retry key is local. The server owns the character and validates the payload.
            using var hash = SHA256.Create();
            var scope = ApiConfig.Address() + "|" + userId + "|" + JsonUtility.ToJson(input);
            var key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(scope))).Replace("-", "");
            Directory.CreateDirectory(Application.persistentDataPath);
            var path = Path.Combine(Application.persistentDataPath, $"artigo33-create-{key}.dat");
            if (!File.Exists(path))
            {
                var temp = path + ".tmp";
                File.WriteAllText(temp, Guid.NewGuid().ToString());
                File.Move(temp, path);
            }
            input.requestId = Guid.Parse(File.ReadAllText(path)).ToString();
            var saved = await api.Send<CharacterData>("POST", "/characters", input);
            if (!Guid.TryParse(saved?.id, out _))
                throw new ApiException(502, "A API n\u00e3o confirmou a cria\u00e7\u00e3o do personagem.");
            if (File.Exists(path) && File.ReadAllText(path) == input.requestId) File.Delete(path);
            return saved;
        }
        public Task<CharacterData> Get(string id) => api.Send<CharacterData>("GET", CharacterRoute(id));
        public Task<CharacterData> Select(string id) => api.Send<CharacterData>("POST", CharacterRoute(id) + "/select");
        public Task<CharacterData> Update(string id, Appearance appearance, int appearanceVersion) =>
            api.Send<CharacterData>("PATCH", CharacterRoute(id), new UpdateAppearance { appearanceVersion = appearanceVersion, appearance = appearance });
        public Task Delete(string id) => api.Send<object>("DELETE", CharacterRoute(id));
        private static string CharacterRoute(string id)
        {
            if (!Guid.TryParse(id, out var parsed))
                throw new ApiException(502, "O identificador de personagem recebido da API n\u00e3o \u00e9 um UUID; nenhuma rota foi chamada.");
            return "/characters/" + parsed.ToString("D");
        }
    }
}
