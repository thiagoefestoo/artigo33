using System;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Economy;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [Serializable] internal sealed class StoreListResponse { public StoreInteraction.StoreData[] items; }
    [DefaultExecutionOrder(115)]
    public sealed class StoreInteraction : MonoBehaviour
    {
        [Serializable] sealed class StoreList { public StoreData[] items; }
        [Serializable] internal sealed class StoreData { public string id,code,name,description,category; public float x,y,z,interactionRadius; }
        [Serializable] sealed class StoreCatalog
        { public string id,code,name,description,category; public int balance; public StoreProduct[] products; }
        [Serializable] sealed class StoreProduct
        {
            public string code,name,description,category,iconKey,assetKey,metadataJson;
            public int buyPriceReais,sellPriceReais,stock,maxBuyQuantity,maxSellQuantity,stackLimit,ownedQuantity;
            public bool canBuy,canSell,tradable,ownedEquipped,ownedStored;
        }
        [Serializable] sealed class TradeInput { public string requestId,storeCode,itemCode; public int quantity; }
        [Serializable] sealed class TradeResult { public string direction,itemCode; public int quantity,unitPriceReais,totalReais,balance,inventoryQuantity,stock; }

        ApiClient api;
        string character;
        PlayerController movement;
        PlayerCameraController cameraController;
        LocalPistol pistol;
        PhoneInventoryTest phone;
        WorldPresence world;
        OnlineLoadout loadout;
        StoreData[] nearby = Array.Empty<StoreData>();
        StoreData selected;
        StoreCatalog catalog;
        bool open,busy,loading;
        bool messageError;
        bool sellTab;
        int quantity=1;
        string search="",categoryFilter="Todas",confirmCode,confirmAction;
        string message;
        double nextPoll;
        Vector2 scroll;
        internal bool IsOpen => open;
        internal bool HasNearby => nearby != null && nearby.Length > 0 && !(GetComponent<PersonalStorageInteraction>()?.HasNearby == true);

        internal void Bind(ApiClient client,string id,WorldPresence presence,PlayerController owner,
            PlayerCameraController camera,LocalPistol weapon,PhoneInventoryTest handset,OnlineLoadout onlineLoadout)
        {
            api=client; character=id; world=presence; movement=owner; cameraController=camera;
            pistol=weapon; phone=handset; loadout=onlineLoadout;
            nextPoll=0;
        }

        void Update()
        {
            if (!isActiveAndEnabled || api==null || !GameManager.Instance || GameManager.Instance.Characters.Selected?.id!=character) return;
            if (!Application.isFocused && open) { Close(); return; }
            if (!open && world && world.HasWorldSnapshot && Time.realtimeSinceStartupAsDouble>=nextPoll && !loading)
                _=RefreshNearby();
        }

        async Task RefreshNearby()
        {
            if (loading || api==null) return;
            loading=true; nextPoll=Time.realtimeSinceStartupAsDouble+1.25;
            try { var result=await api.Send<StoreList>("GET","/characters/"+character+"/stores/nearby"); nearby=result?.items??Array.Empty<StoreData>(); }
            catch (ApiException) { nearby=Array.Empty<StoreData>(); }
            finally { loading=false; }
        }

        internal bool TryOpen()
        {
            if (open || !HasNearby || GameplayInput.Blocked || phone && phone.OwnsInput) return false;
            selected=nearby[0]; open=true; catalog=null; message="Carregando catálogo…"; quantity=1; sellTab=false; confirmCode=null;
            GameplayInput.SetWorldInteractionOpen(true); movement?.SetInputSuspended(true);
            if (phone) phone.MenuBlocked=true; if (pistol) pistol.MenuOpen=true;
            if (cameraController) cameraController.SetMenuOpen(true); else { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
            _=LoadCatalog(); return true;
        }

        async Task LoadCatalog()
        {
            try { catalog=await api.Send<StoreCatalog>("GET","/characters/"+character+"/stores/"+selected.code); message=null; messageError=false; }
            catch (ApiException error) { message=error.Message; messageError=true; }
        }

        internal void Close()
        {
            if (!open) return;
            open=false; busy=false; selected=null; catalog=null; confirmCode=null;
            GameplayInput.SetWorldInteractionOpen(false); movement?.SetInputSuspended(false);
            if (phone) phone.MenuBlocked=false; if (pistol) pistol.MenuOpen=false;
            if (cameraController) cameraController.SetMenuOpen(false); else { Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
        }

        void OnGUI()
        {
            using (Artigo33WorldUi.Begin())
            {
                if (!open)
                {
                    if (!HasNearby || phone && phone.OwnsInput || GameplayInput.Blocked || !Camera.main) return;
                    var screen=Camera.main.WorldToScreenPoint(new Vector3(nearby[0].x,nearby[0].y,nearby[0].z));
                    if (screen.z>0) Artigo33WorldUi.DrawPrompt(new Rect(Screen.width*.5f-165,Screen.height*.78f,330,56),"E",nearby[0].name,"Acessar loja");
                    return;
                }
                float scale=Mathf.Clamp(Screen.height/900f,.72f,1.12f);
                float width=Mathf.Min(920*scale,Screen.width-24),height=Mathf.Min(720*scale,Screen.height-24);
                var panel=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
                Artigo33WorldUi.DrawOverlay(new Color(Artigo33UiTheme.Background.r,Artigo33UiTheme.Background.g,Artigo33UiTheme.Background.b,.72f));
                Artigo33WorldUi.DrawPanel(panel);
                GUILayout.BeginArea(new Rect(panel.x+22*scale,panel.y+17*scale,panel.width-44*scale,panel.height-34*scale));
                GUILayout.BeginHorizontal();
                GUILayout.Label(catalog?.name??selected?.name??"LOJA",Artigo33WorldUi.Title,GUILayout.ExpandWidth(true),GUILayout.Height(38*scale));
                if (Artigo33WorldUi.Button("Fechar",false,false,!busy,GUILayout.Width(120*scale),GUILayout.Height(38*scale))) Close();
                GUILayout.EndHorizontal();
                GUILayout.Label("SALDO EM MÃOS  R$ "+(catalog?.balance??0).ToString("N0"),Artigo33WorldUi.Status,GUILayout.Height(28*scale));
                GUILayout.BeginHorizontal();
                if (Artigo33WorldUi.Button("Comprar",!sellTab,false,true,GUILayout.Width(130*scale))) { sellTab=false; confirmCode=null; quantity=1; }
                if (Artigo33WorldUi.Button("Vender",sellTab,false,true,GUILayout.Width(130*scale))) { sellTab=true; confirmCode=null; quantity=1; }
                GUILayout.Label("Pesquisar",Artigo33WorldUi.Status,GUILayout.Width(75*scale));
                search=GUILayout.TextField(search??"",GUI.skin.textField,GUILayout.ExpandWidth(true),GUILayout.Height(32*scale));
                if (Artigo33WorldUi.Button(categoryFilter,false,false,true,GUILayout.Width(145*scale)))
                {
                    var categories=new System.Collections.Generic.List<string>{"Todas"};
                    if(catalog?.products!=null) foreach(var product in catalog.products)
                        if(!categories.Contains(product.category)) categories.Add(product.category);
                    int index=categories.IndexOf(categoryFilter); categoryFilter=categories[(index+1)%categories.Count];
                }
                GUILayout.EndHorizontal();
                if (!string.IsNullOrEmpty(message)) Artigo33WorldUi.DrawStatus(new Rect(0,74*scale,panel.width-44*scale,38*scale),message,messageError);
                if (catalog?.products!=null)
                {
                    scroll=GUILayout.BeginScrollView(scroll,false,true,GUILayout.ExpandHeight(true));
                    foreach (var product in catalog.products)
                        if (((!sellTab&&product.canBuy)||(sellTab&&product.canSell&&product.ownedQuantity>0)) &&
                            (string.IsNullOrWhiteSpace(search)||product.name.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0||product.code.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0||product.category.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0) &&
                            (categoryFilter=="Todas"||product.category==categoryFilter)) DrawProduct(product,scale);
                    GUILayout.EndScrollView();
                }
                GUILayout.EndArea();
            }
        }

        void DrawProduct(StoreProduct product,float scale)
        {
            GUILayout.BeginVertical(Artigo33WorldUi.Card,GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal();
            var icon=string.IsNullOrWhiteSpace(product.iconKey)?null:Resources.Load<Sprite>("InventoryIcons/"+product.iconKey);
            if (icon) GUILayout.Label(icon.texture,GUILayout.Width(54*scale),GUILayout.Height(54*scale));
            else Artigo33WorldUi.DrawStatus(GUILayoutUtility.GetRect(54*scale,54*scale),product.category,false);
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label(product.name,Artigo33WorldUi.Title);
            GUILayout.Label(product.description+"  ·  "+product.category,Artigo33WorldUi.Status);
            string stock=product.stock<0?"Sem limite de estoque":"Estoque: "+product.stock;
            GUILayout.Label(stock+"  ·  Possui: "+product.ownedQuantity,Artigo33WorldUi.Status);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(GUILayout.Width(230*scale));
            int maximum=sellTab?Mathf.Min(product.maxSellQuantity,product.ownedQuantity):Mathf.Min(product.maxBuyQuantity,product.stackLimit,product.stock<0?int.MaxValue:product.stock);
            quantity=Mathf.Clamp(quantity,1,Mathf.Max(1,maximum));
            int unitPrice=sellTab?product.sellPriceReais:product.buyPriceReais;
            GUILayout.Label((sellTab?"Recebe":"Total")+"  R$ "+((long)unitPrice*quantity).ToString("N0"),Artigo33WorldUi.Status);
            GUILayout.BeginHorizontal();
            if (Artigo33WorldUi.Button("−",false,false,!busy&&quantity>1,GUILayout.Width(40*scale))) quantity--;
            GUILayout.Label(quantity.ToString(),Artigo33WorldUi.Title,GUILayout.Width(36*scale),GUILayout.Height(38*scale));
            if (Artigo33WorldUi.Button("+",false,false,!busy&&quantity<Mathf.Max(1,maximum),GUILayout.Width(40*scale))) quantity++;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            string action=sellTab?"sell":"purchase",label=sellTab?"venda":"compra";
            bool eligible=sellTab?product.canSell&&product.ownedQuantity>0&&!product.ownedEquipped&&!product.ownedStored:product.canBuy;
            if (confirmCode==product.code&&confirmAction==action)
            {
                GUILayout.Label($"Confirmar {quantity} × {product.name}?",Artigo33WorldUi.Status);
                if (Artigo33WorldUi.Button("Confirmar "+label,true,false,!busy&&eligible&&quantity<=maximum,GUILayout.Width(160*scale))) _=Trade(action,product);
                if (Artigo33WorldUi.Button("Cancelar",false,false,!busy,GUILayout.Width(110*scale))) confirmCode=null;
            }
            else if (Artigo33WorldUi.Button(sellTab?"Selecionar venda":"Selecionar compra",true,false,!busy&&eligible&&maximum>0,GUILayout.Width(170*scale)))
            { confirmCode=product.code; confirmAction=action; }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical(); GUILayout.Space(7*scale);
        }

        async Task Trade(string action,StoreProduct product)
        {
            if (busy || product==null) return;
            if (!loadout) loadout=GetComponent<OnlineLoadout>();
            busy=true; message="Confirmando operação no servidor…";
            try
            {
                var result=await api.Send<TradeResult>("POST","/characters/"+character+"/stores/"+selected.code+"/"+action,
                    new TradeInput{requestId=Guid.NewGuid().ToString(),storeCode=selected.code,itemCode=product.code,quantity=quantity});
                if (!this || !open || result==null) return;
                if (loadout) await loadout.Change("sync",null);
                catalog=await api.Send<StoreCatalog>("GET","/characters/"+character+"/stores/"+selected.code);
                quantity=1;
                message=(action=="purchase"?"Compra confirmada":"Venda confirmada")+": "+result.quantity+" × "+product.name+" · saldo R$ "+result.balance.ToString("N0"); messageError=false; confirmCode=null;
            }
            catch (ApiException error) { message=error.Message; messageError=true; }
            finally { busy=false; }
        }
    }
}
