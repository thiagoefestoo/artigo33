using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class CharacterManager
    {
        public CharacterApiClient Api { get; }
        public CharacterData Selected { get; private set; }

        public CharacterManager(CharacterApiClient api) { Api = api; }
        public async Task Select(string id) => Selected = await Api.Select(id);
        public async Task Reload()
        {
            var previous = Selected;
            if (previous == null) return;
            var saved = await Api.Get(previous.id);
            if (Selected == previous && saved?.id == previous.id) Selected = saved;
        }
        public void Clear() => Selected = null;
    }
}
