using System.Threading.Tasks;

namespace Artigo33
{
    public sealed class ProgressionManager
    {
        private readonly ApiClient api;
        public ProgressionManager(ApiClient api) { this.api = api; }
        public Task<ProgressionData> Load(string id) => api.Send<ProgressionData>("GET", "/progression/" + id);
        public Task<WalletData> LoadWallet(string id) => api.Send<WalletData>("GET", "/economy/" + id);
    }
}
