using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    // Private projection of the selected character. Only server responses mutate it.
    public sealed class OnlineLoadout : MonoBehaviour
    {
        [Serializable] internal sealed class Entry
        {
            public string key;
            public int count;
            public bool stored, equipped;
        }

        [Serializable] internal sealed class Snapshot
        {
            public int revision;
            public bool accepted;
            public Entry[] items;
            public double gameSeconds, dayMinutes;
            public ItemCatalogEntry[] catalog;
        }

        [Serializable] sealed class Command
        {
            public string action, key;
            public int revision;
        }
        [Serializable] sealed class DropInput { public string requestId, itemCode; public int quantity; }
        [Serializable] sealed class DropResult { public bool accepted; public string id; }

        ApiClient api;
        string character;
        InventoryController inventory;
        EquipmentController gear;
        ItemDefinition[] catalog;
        bool busy;
        int revision;
        double nextSync;
        internal event Action Changed;

        void OnDestroy()
        {
            if (catalog == null) return;
            foreach (var definition in catalog)
                if (definition && (definition.hideFlags & HideFlags.DontSave) != 0) Destroy(definition);
        }

        static async Task<Snapshot> Request(ApiClient api, string id, Command command)
        {
            double start = Time.realtimeSinceStartupAsDouble;
            var state = await api.Send<Snapshot>("POST","/inventory/"+id+"/loadout",command);
            if (state?.items == null || state.dayMinutes <= 0 || state.revision < 1)
                throw new ApiException(502,"Inventário online indisponível.");
            double transit = Math.Min(1,(Time.realtimeSinceStartupAsDouble-start)/2);
            state.gameSeconds += transit * 1440d/state.dayMinutes;
            return state;
        }

        internal static async Task<Snapshot> Join(ApiClient api,string id)
        {
            var definitions = await api.Send<ItemCatalogResponse>("GET", "/inventory/catalog");
            var state = await Request(api,id,new Command { action="sync",key="" });
            state.catalog = definitions?.items;
            return state;
        }

        internal void Bind(ApiClient client,string id,Snapshot state)
        {
            api=client;
            character=id;
            inventory=GetComponent<InventoryController>();
            gear=GetComponent<EquipmentController>();
            catalog=ItemCatalogClient.Resolve(new ItemCatalogResponse { items = state.catalog });
            inventory.BindOnline(this);
            Apply(state);
        }

        void Apply(Snapshot state)
        {
            nextSync=Time.realtimeSinceStartupAsDouble+20;
            if (GameClock.Instance) GameClock.Instance.Synchronize(state.gameSeconds,state.dayMinutes);
            if (revision>state.revision) return;
            revision=state.revision;
            ItemDefinition selected=null;
            bool changed=false;
            foreach (var item in catalog)
            {
                var row=Array.Find(state.items,e=>e.key==item.Id);
                int count=row?.count ?? 0;
                bool stored=row?.stored==true, equipped=row?.equipped==true;
                if (equipped) selected=item;
                if (inventory.Owned(item)==count && inventory.WasEquipped(item)==equipped &&
                    inventory.IsStored(item)==stored) continue;
                if (gear.Equipped==item) gear.Unequip();
                inventory.Receive(item,count,stored,equipped);
                changed=true;
            }
            if (gear.Initialized && selected && !gear.Equipped) gear.Equip(selected);
            if (changed) Changed?.Invoke();
        }

        void Update()
        {
            if (api!=null && !busy && Time.realtimeSinceStartupAsDouble>=nextSync)
                _=Change("sync",null);
        }

        internal async Task<bool> Change(string action,ItemDefinition item)
        {
            if (busy || !isActiveAndEnabled) return false;
            busy=true;
            try
            {
                var state=await Request(api,character,new Command
                    { action=action,key=item ? item.Id : "",revision=revision });
                if (!this || !isActiveAndEnabled || !GameManager.Instance ||
                    GameManager.Instance.Characters.Selected?.id!=character) return false;
                Apply(state);
                return state.accepted;
            }
            catch (ApiException e)
            {
                nextSync=Time.realtimeSinceStartupAsDouble+5;
                Debug.LogWarning("Falha ao sincronizar inventário: "+e.Message);
                return false;
            }
            finally { busy=false; }
        }

        internal async Task<bool> Drop(ItemDefinition item, int quantity)
        {
            if (busy || !isActiveAndEnabled || !item || !item.Droppable || quantity < 1 || quantity > inventory.Available(item)) return false;
            busy = true;
            try
            {
                var result = await api.Send<DropResult>("POST", "/characters/" + character + "/drops",
                    new DropInput { requestId = Guid.NewGuid().ToString(), itemCode = item.Code, quantity = quantity });
                if (!this || !isActiveAndEnabled || !GameManager.Instance || GameManager.Instance.Characters.Selected?.id != character) return false;
                if (result == null || !result.accepted) return false;
                var state = await Request(api, character, new Command { action = "sync", key = "", revision = revision });
                Apply(state);
                return true;
            }
            catch (ApiException e) { Debug.LogWarning("Falha ao soltar item: " + e.Message); return false; }
            finally { busy = false; }
        }
    }
}
