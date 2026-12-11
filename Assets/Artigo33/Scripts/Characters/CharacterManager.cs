using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class CharacterManager
    {
        public CharacterApiClient Api { get; }
        public CharacterData Selected { get; private set; }

        public CharacterManager(CharacterApiClient api) { Api = api; }
        public async Task Select(string id) => Selected = await Api.Select(id);
        public async Task Reload() => Selected = await Api.Get(Selected.id);
        public void Clear() => Selected = null;
    }
}
