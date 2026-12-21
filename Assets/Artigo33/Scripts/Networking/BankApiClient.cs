using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33
{
    // Exists only on the local player. No bank data goes through WorldPresence.
    public sealed class BankApiClient : MonoBehaviour
    {
        [Serializable] public sealed class Account
        {
            public string name, pixKey, balance;
            public Transfer pending;
        }
        [Serializable] public sealed class Recipient { public string name, pixKey; }
        [Serializable] public sealed class Transfer
        {
            public string id, senderKey, recipientKey, senderName, recipientName, cents, createdAt;
        }
        [Serializable] public sealed class SearchPage { public Recipient[] items; public string next; }
        [Serializable] public sealed class HistoryPage { public Transfer[] items; public string next; }
        [Serializable] sealed class Order { public string requestId, recipientKey, cents; }

        ApiClient api;
        string character, route, shown;
        Canvas banner;
        TMPro.TextMeshProUGUI notification;
        float nextPoll, until;
        bool polling, displayed;
        int revision;
        internal event Action<Account> Updated;
        internal bool Current => this && isActiveAndEnabled && GameManager.Instance &&
            GameManager.Instance.Characters.Selected?.id == character && api != null;

        internal void Bind(ApiClient client, string id)
        {
            api = client;
            character = id;
            route = "/bank/" + id;
        }

        internal static string Money(string cents) => "R$ " +
            (long.Parse(cents, CultureInfo.InvariantCulture) / 100m).ToString("N2", CultureInfo.GetCultureInfo("pt-BR"));

        async Task<T> Request<T>(string method, string path, object data = null)
        {
            if (!Current) throw new OperationCanceledException();
            var response = await api.Send<T>(method, route + path, data);
            if (!Current) throw new OperationCanceledException();
            return response;
        }

        internal Task<Account> Load() => Request<Account>("GET", "");
        internal Task<SearchPage> Search(string q, string before) =>
            Request<SearchPage>("GET", "/recipients?q=" + Uri.EscapeDataString(q) + Cursor(before, "&"));
        internal Task<HistoryPage> History(string before) =>
            Request<HistoryPage>("GET", "/history" + Cursor(before, "?"));
        static string Cursor(string id, string separator) => string.IsNullOrEmpty(id) ? "" : separator + "before=" + id;

        internal async Task<Transfer> SendPix(string sender, string key, string cents)
        {
            // Keep only an opaque retry ID across a lost response or a full client restart.
            using var hash = SHA256.Create();
            var fingerprint = hash.ComputeHash(Encoding.UTF8.GetBytes(ApiConfig.Address()+"|"+sender+"|"+key+"|"+cents));
            var path = Path.Combine(Application.persistentDataPath, "bb-" + BitConverter.ToString(fingerprint) + ".dat");
            Directory.CreateDirectory(Application.persistentDataPath);
            if (!File.Exists(path))
            {
                File.WriteAllText(path+".tmp", Guid.NewGuid().ToString());
                File.Move(path+".tmp",path);
            }
            var order = new Order { requestId = Guid.Parse(File.ReadAllText(path)).ToString(), recipientKey = key, cents = cents };
            var receipt = await Request<Transfer>("POST", "/pix", order);
            if (receipt == null || receipt.senderKey != sender || receipt.recipientKey != key ||
                receipt.cents != cents || !Guid.TryParse(receipt.id, out _)) throw new ApiException(502, "Confirmação pendente.");
            if (File.Exists(path) && File.ReadAllText(path) == order.requestId) File.Delete(path);
            revision++;
            nextPoll = 0;
            return receipt;
        }

        async void Update()
        {
            if (banner && banner.enabled && (!Current || Time.unscaledTime >= until)) banner.enabled = false;
            if (!Current || polling || Time.unscaledTime < nextPoll) return;
            polling = true;
            nextPoll = Time.unscaledTime + 5;
            var version = revision;
            try
            {
                var state = await Load();
                if (version != revision || state == null || string.IsNullOrEmpty(state.pixKey)) return;
                Updated?.Invoke(state);
                var t = state.pending;
                if (string.IsNullOrEmpty(t?.id)) return;
                if (shown != t.id)
                {
                    ShowReceipt(t);
                    shown = t.id;
                    displayed = false;
                    until = Time.unscaledTime + 4.5f;
                }
                // Keep the receipt pending until the local canvas has built its text.
                while (Current && !displayed && Time.unscaledTime < until)
                {
                    await Task.Yield();
                    displayed = banner && banner.isActiveAndEnabled && notification.textInfo.characterCount > 0;
                }
                if (!displayed) { shown = null; return; }
                await Request<object>("POST", "/notifications/" + t.id + "/read");
            }
            catch (ApiException) { /* Retry on the next authenticated poll. */ }
            catch (OperationCanceledException) { }
            finally { polling = false; }
        }

        void ShowReceipt(Transfer transfer)
        {
            if (!banner)
            {
                banner = new GameObject("BB • Aviso privado", typeof(Canvas)).GetComponent<Canvas>();
                banner.renderMode = RenderMode.ScreenSpaceOverlay;
                banner.sortingOrder = 300;
                var panel = Panel(banner.transform, "Pix recebido", 0, 62, 378, 84, 22, Hex(0x0758f9));
                Label(panel, "BB   •   Pix recebido", 0, 23, 340, 18, Color.white, TMPro.TextAlignmentOptions.Center, true);
                notification = Label(panel, "", 0, 55, 340, 19);
                notification.enableAutoSizing = true;
                notification.fontSizeMin = 12;
                notification.fontSizeMax = 19;
            }
            banner.enabled = true;
            notification.text = Money(transfer.cents) + "   •   " + transfer.senderName;
        }

        void OnDisable() { if (banner) banner.enabled = false; }
        void OnDestroy() { if (banner) Destroy(banner.gameObject); }
    }
}
