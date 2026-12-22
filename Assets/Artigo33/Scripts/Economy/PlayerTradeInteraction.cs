using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Economy;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [Serializable] internal sealed class PlayerTradeNearbyResponse { public PlayerTradeNearby[] items; }
    [Serializable] internal sealed class PlayerTradeActiveResponse { public PlayerTradeData[] items; }
    [Serializable] internal sealed class PlayerTradeNearby { public string characterId,name; }
    [Serializable] internal sealed class PlayerTradeOfferItem { public string itemCode; public int quantity; }
    [Serializable] internal sealed class PlayerTradeRequestInput { public string requestId,targetCharacterId; }
    [Serializable] internal sealed class PlayerTradeRespondInput { public string characterId; public bool accept; public int version; }
    [Serializable] internal sealed class PlayerTradeOfferInput { public int version,money; public PlayerTradeOfferItem[] items; }
    [Serializable] internal sealed class PlayerTradeVersionInput { public int version; }
    [Serializable] internal sealed class PlayerTradeInventoryResponse { public PlayerTradeInventoryEntry[] items; }
    [Serializable] internal sealed class PlayerTradeInventoryEntry { public int quantity; public bool equipped,stored; public PlayerTradeItemDefinition item; }
    [Serializable] internal sealed class PlayerTradeItemDefinition { public string code,name,description,category,iconKey; public bool tradable,transferable; }
    [Serializable] internal sealed class PlayerTradeData
    {
        public string id,state,expiresAt,cancelReason;
        public int version;
        public PlayerTradeParticipant initiator,target;
        public PlayerTradeOfferedItem[] offers;
    }
    [Serializable] internal sealed class PlayerTradeParticipant { public string id,name; public int money; public bool confirmed; }
    [Serializable] internal sealed class PlayerTradeOfferedItem { public string characterId,code,name,description,category,iconKey; public int quantity; }

    [DefaultExecutionOrder(112)]
    public sealed class PlayerTradeInteraction : MonoBehaviour
    {
        ApiClient api;
        string character;
        PlayerController movement;
        PlayerCameraController cameraController;
        LocalPistol pistol;
        PhoneInventoryTest phone;
        StoreInteraction stores;
        WorldDropInteraction drops;
        HUDController hud;
        PlayerTradeNearby[] nearby = Array.Empty<PlayerTradeNearby>();
        PlayerTradeData trade;
        PlayerTradeInventoryEntry[] inventory = Array.Empty<PlayerTradeInventoryEntry>();
        readonly Dictionary<string,int> localOffer = new();
        string moneyText="0",message;
        bool open,busy,loading,error,cancelWhenIdle;
        double nextPoll,terminalUntil;
        Vector2 scroll,initiatorScroll,targetScroll;
        internal bool IsOpen => open;
        internal bool HasNearby => nearby!=null&&nearby.Length>0&&!(GetComponent<PersonalStorageInteraction>()?.HasNearby==true)&&!(stores&&stores.HasNearby)&&!(drops&&drops.HasNearby);

        internal void Bind(ApiClient client,string id,PlayerController owner,PlayerCameraController camera,LocalPistol weapon,
            PhoneInventoryTest handset,StoreInteraction storePanel,WorldDropInteraction dropPanel,HUDController ownerHud)
        { api=client;character=id;movement=owner;cameraController=camera;pistol=weapon;phone=handset;stores=storePanel;drops=dropPanel;hud=ownerHud; }

        void Update()
        {
            if(!isActiveAndEnabled||api==null||!GameManager.Instance||GameManager.Instance.Characters.Selected?.id!=character)return;
            if(open&&!Application.isFocused){Close(false);return;}
            if(Time.realtimeSinceStartupAsDouble>=nextPoll&&!loading&&!busy)_=Refresh();
        }

        void OnDisable(){if(open)Close(false);}

        internal bool TryOpen()
        {
            if(open||!HasNearby||GameplayInput.Blocked||phone&&phone.OwnsInput)return false;
            _=Request();return true;
        }

        async Task Refresh()
        {
            if(loading||api==null||!worldReady())return;
            loading=true;nextPoll=Time.realtimeSinceStartupAsDouble+1.25;
            try
            {
                var found=await api.Send<PlayerTradeNearbyResponse>("GET","/characters/"+character+"/trades/nearby");
                nearby=found?.items??Array.Empty<PlayerTradeNearby>();
                var active=await api.Send<PlayerTradeActiveResponse>("GET","/characters/"+character+"/trades/active");
                var current=active?.items?.FirstOrDefault(x=>x!=null&&(x.state=="REQUESTED"||x.state=="OPEN"));
                if(current!=null)
                {
                    if(trade==null||trade.id!=current.id){trade=current;moneyText="0";message=null;error=false;terminalUntil=0;}
                    else
                    {
                        if(current.version>trade.version)
                        {message="A oferta foi alterada. As confirmações foram removidas; revise e confirme novamente.";error=false;}
                        else if(trade.state=="REQUESTED"&&current.state=="OPEN")
                        {message="Solicitação aceita. Revise as ofertas.";error=false;}
                        trade=current;
                    }
                    if(!open&&CanCaptureUi()){open=true;CaptureControls();_ = LoadInventory();}
                }
                else if(trade!=null)
                {
                    string previousState=trade.state;
                    var state=await api.Send<PlayerTradeData>("GET","/characters/"+character+"/trades/"+trade.id);
                    if(state!=null)trade=state;
                    if(trade.state!="REQUESTED"&&trade.state!="OPEN")
                    {
                        if(previousState!="COMPLETED"&&trade.state=="COMPLETED")
                        {message="Negociação concluída pelo servidor. Inventário e saldo atualizados.";error=false;_ = LoadInventory();if(hud)_ = hud.RefreshWalletAfterTrade(character);}
                        else if(previousState=="REQUESTED"&&trade.state=="EXPIRED")
                        {message="A solicitação de negociação expirou.";error=false;}
                        else if(previousState!="CANCELLED"&&trade.state=="CANCELLED")
                        {message=trade.cancelReason=="PARTICIPANT_UNAVAILABLE"?"Negociação cancelada: participante indisponível.":"Negociação cancelada.";error=false;}
                        if(terminalUntil<=0)terminalUntil=Time.realtimeSinceStartupAsDouble+4;
                        if(Time.realtimeSinceStartupAsDouble>=terminalUntil)Close(false);
                    }
                }
                else if(trade!=null&&trade.state=="REQUESTED"&&Expired(trade))Close(false);
            }
            catch(ApiException ex){if(open){message=ex.Message;error=true;}}
            finally{loading=false;}
        }

        bool worldReady()=>TryGetComponent<WorldPresence>(out var presence)&&presence.HasWorldSnapshot;
        bool CanCaptureUi()=>!GameplayInput.Blocked&&!(phone&&phone.OwnsInput)&&!(stores&&stores.IsOpen)&&!(drops&&drops.IsOpen);
        static bool Expired(PlayerTradeData value)=>DateTime.TryParse(value?.expiresAt,out var expiry)&&expiry<=DateTime.UtcNow;

        async Task Request()
        {
            if(busy||nearby.Length==0||!HasNearby)return;
            busy=true;nextPoll=Time.realtimeSinceStartupAsDouble+1.25;
            try
            {
                trade=await api.Send<PlayerTradeData>("POST","/characters/"+character+"/trades",
                    new PlayerTradeRequestInput{requestId=Guid.NewGuid().ToString(),targetCharacterId=nearby[0].characterId});
                if(!this||trade==null)return;
                open=true;CaptureControls();message="Solicitação enviada para "+(trade.target?.name??nearby[0].name)+".";error=false;_ = LoadInventory();
            }
            catch(ApiException ex){message=ex.Message;error=true;terminalUntil=Time.realtimeSinceStartupAsDouble+3;}
            finally{busy=false;}
        }

        void CaptureControls()
        {
            GameplayInput.SetWorldInteractionOpen(true);movement?.SetInputSuspended(true);
            if(phone)phone.MenuBlocked=true;if(pistol)pistol.MenuOpen=true;
            if(cameraController)cameraController.SetMenuOpen(true);else{Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        }

        internal void Close(bool cancel=true)
        {
            if(!open)return;
            open=false;localOffer.Clear();
            GameplayInput.SetWorldInteractionOpen(false);movement?.SetInputSuspended(false);
            if(phone)phone.MenuBlocked=false;if(pistol)pistol.MenuOpen=false;
            if(cameraController)cameraController.SetMenuOpen(false);else{Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
            if(cancel&&trade!=null&&(trade.state=="OPEN"||trade.state=="REQUESTED"))
            {
                if(busy)cancelWhenIdle=true;
                else _ = Cancel();
            }
        }

        async Task LoadInventory()
        {
            try{var response=await api.Send<PlayerTradeInventoryResponse>("GET","/inventory/"+character);inventory=response?.items??Array.Empty<PlayerTradeInventoryEntry>();}
            catch(ApiException ex){message=ex.Message;error=true;terminalUntil=Time.realtimeSinceStartupAsDouble+3;}
        }

        async Task Respond(bool accept)
        {
            if(busy||trade==null)return;busy=true;
            try{trade=await api.Send<PlayerTradeData>("POST","/trades/"+trade.id+"/respond",new PlayerTradeRespondInput{characterId=character,accept=accept,version=trade.version});
                if(!accept){message="Solicitação recusada.";error=false;terminalUntil=Time.realtimeSinceStartupAsDouble+3;}
                else{message=null;error=false;await LoadInventory();}}
            catch(ApiException ex){message=ex.Message;error=true;}
            finally{busy=false;if(cancelWhenIdle){cancelWhenIdle=false;_ = Cancel();}}
        }

        async Task SetOffer()
        {
            if(busy||trade==null||trade.state!="OPEN")return;
            if(!int.TryParse(moneyText,out int money)||money<0){message="Valor em dinheiro inválido.";error=true;return;}
            busy=true;
            try
            {
                trade=await api.Send<PlayerTradeData>("POST","/characters/"+character+"/trades/"+trade.id+"/offer",
                    new PlayerTradeOfferInput{version=trade.version,money=money,items=localOffer.Where(x=>x.Value>0).Select(x=>new PlayerTradeOfferItem{itemCode=x.Key,quantity=x.Value}).ToArray()});
                message="Oferta atualizada; ambos precisam confirmar novamente.";error=false;
            }
            catch(ApiException ex){message=ex.Message;error=true;}
            finally{busy=false;if(cancelWhenIdle){cancelWhenIdle=false;_ = Cancel();}}
        }

        async Task Confirm()
        {
            if(busy||trade==null||trade.state!="OPEN")return;busy=true;
            try{trade=await api.Send<PlayerTradeData>("POST","/characters/"+character+"/trades/"+trade.id+"/confirm",new PlayerTradeVersionInput{version=trade.version});
                if(trade.state=="COMPLETED"){message="Negociação concluída pelo servidor.";error=false;await LoadInventory();if(hud)await hud.RefreshWalletAfterTrade(character);terminalUntil=Time.realtimeSinceStartupAsDouble+4;}
                else{message="Confirmação registrada. Aguardando o outro jogador.";error=false;}}
            catch(ApiException ex){message=ex.Message;error=true;}
            finally{busy=false;if(cancelWhenIdle){cancelWhenIdle=false;_ = Cancel();}}
        }

        async Task Cancel()
        {
            if(busy||trade==null)return;busy=true;
            try{trade=await api.Send<PlayerTradeData>("POST","/characters/"+character+"/trades/"+trade.id+"/cancel");message="Negociação cancelada.";error=false;terminalUntil=Time.realtimeSinceStartupAsDouble+3;}
            catch(ApiException ex){message=ex.Message;error=true;}
            finally{busy=false;}
        }

        void OnGUI()
        {
            using(Artigo33WorldUi.Begin())
            {
                if(!open)
                {
                    if(!HasNearby||GameplayInput.Blocked||phone&&phone.OwnsInput)return;
                    Artigo33WorldUi.DrawPrompt(new Rect(Screen.width*.5f-165,Screen.height*.79f,330,54),"E",nearby[0].name,"Negociar");
                    if(!string.IsNullOrEmpty(message)&&terminalUntil>Time.realtimeSinceStartupAsDouble)
                        Artigo33WorldUi.DrawStatus(new Rect(Screen.width*.5f-230,Screen.height*.72f,460,40),message,error);
                    return;
                }
                float scale=Mathf.Clamp(Screen.height/900f,.68f,1.15f),width=Mathf.Min(980*scale,Screen.width-24),height=Mathf.Min(760*scale,Screen.height-24);
                var panel=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
                Artigo33WorldUi.DrawOverlay(new Color(Artigo33UiTheme.Background.r,Artigo33UiTheme.Background.g,Artigo33UiTheme.Background.b,.78f));
                Artigo33WorldUi.DrawPanel(panel);
                GUILayout.BeginArea(new Rect(panel.x+20*scale,panel.y+16*scale,panel.width-40*scale,panel.height-32*scale));
                GUILayout.BeginHorizontal();GUILayout.Label("NEGOCIAÇÃO ENTRE JOGADORES",Artigo33WorldUi.Title,GUILayout.ExpandWidth(true));
                if(Artigo33WorldUi.Button("Fechar",false,false,!busy,GUILayout.Width(110*scale),GUILayout.Height(38*scale)))Close();GUILayout.EndHorizontal();
                if(trade==null){GUILayout.Label(message??"Conectando…",Artigo33WorldUi.Status);GUILayout.EndArea();return;}
                GUILayout.Label((trade.initiator?.name??"Jogador")+"  ↔  "+(trade.target?.name??"Jogador"),Artigo33WorldUi.Status);
                GUILayout.Label("Estado: "+StateLabel(trade.state)+"  ·  expira "+Remaining(trade.expiresAt),Artigo33WorldUi.Status);
                if(trade.state=="REQUESTED")DrawRequest(scale);
                else if(trade.state=="OPEN")DrawOpen(scale);
                else GUILayout.Label(message??StateLabel(trade.state),error?Artigo33WorldUi.Danger:Artigo33WorldUi.Status);
                if(!string.IsNullOrEmpty(message))Artigo33WorldUi.DrawStatus(new Rect(0,panel.height-92*scale,panel.width-40*scale,34*scale),message,error);
                GUILayout.EndArea();
            }
        }

        void DrawRequest(float scale)
        {
            bool incoming=trade.target?.id==character;
            GUILayout.Space(24*scale);
            GUILayout.Label(incoming?$"{trade.initiator?.name} quer negociar com você.":$"Solicitação enviada para {trade.target?.name}.",Artigo33WorldUi.Title);
            GUILayout.FlexibleSpace();GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
            if(incoming){if(Artigo33WorldUi.Button("Aceitar",true,false,!busy,GUILayout.Width(180*scale),GUILayout.Height(48*scale)))_ = Respond(true);
                if(Artigo33WorldUi.Button("Recusar",false,true,!busy,GUILayout.Width(180*scale),GUILayout.Height(48*scale)))_ = Respond(false);}
            else if(Artigo33WorldUi.Button("Cancelar solicitação",false,true,!busy,GUILayout.Width(220*scale),GUILayout.Height(48*scale)))Close();
            GUILayout.FlexibleSpace();GUILayout.EndHorizontal();GUILayout.Space(70*scale);
        }

        void DrawOpen(float scale)
        {
            bool initiator=trade.initiator?.id==character;
            GUILayout.BeginHorizontal();DrawSide(initiator?trade.initiator:trade.target,initiator?"Minha oferta":"Oferta de "+(trade.target?.name??"jogador"),scale);
            DrawSide(initiator?trade.target:trade.initiator,initiator?"Oferta de "+(trade.target?.name??"jogador"):"Minha oferta",scale);GUILayout.EndHorizontal();
            GUILayout.Label("Minha oferta em dinheiro  R$",Artigo33WorldUi.Status);
            moneyText=GUILayout.TextField(moneyText??"0",GUILayout.Width(170*scale),GUILayout.Height(34*scale));
            GUILayout.Label("Itens disponíveis (não equipados/guardados)",Artigo33WorldUi.Status);
            scroll=GUILayout.BeginScrollView(scroll,GUILayout.Height(Mathf.Min(240*scale,Screen.height*.28f)));
            foreach(var entry in inventory??Array.Empty<PlayerTradeInventoryEntry>())
            {
                var item=entry?.item;if(item==null||!item.tradable||!item.transferable||entry.equipped||entry.stored||entry.quantity<=0)continue;
                localOffer.TryGetValue(item.code,out int count);GUILayout.BeginHorizontal(Artigo33WorldUi.Card);
                var icon=string.IsNullOrWhiteSpace(item.iconKey)?null:Resources.Load<Sprite>("InventoryIcons/"+item.iconKey);
                if(icon)GUILayout.Label(icon.texture,GUILayout.Width(38*scale),GUILayout.Height(38*scale));
                GUILayout.Label($"{item.name}  ·  {entry.quantity} disponível",Artigo33WorldUi.Status,GUILayout.ExpandWidth(true));
                if(Artigo33WorldUi.Button("−",false,false,!busy&&count>0,GUILayout.Width(38*scale)))localOffer[item.code]=Mathf.Max(0,count-1);
                GUILayout.Label(count.ToString(),Artigo33WorldUi.Title,GUILayout.Width(28*scale));
                if(Artigo33WorldUi.Button("+",false,false,!busy&&count<entry.quantity,GUILayout.Width(38*scale)))localOffer[item.code]=Mathf.Min(entry.quantity,count+1);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
            if(Artigo33WorldUi.Button("Enviar oferta",true,false,!busy,GUILayout.Width(170*scale),GUILayout.Height(44*scale)))_ = SetOffer();
            var me=initiator?trade.initiator:trade.target;
            if(Artigo33WorldUi.Button(me.confirmed?"Confirmado":"Confirmar negociação",true,false,!busy&&!me.confirmed,GUILayout.Width(220*scale),GUILayout.Height(44*scale)))_ = Confirm();
            if(Artigo33WorldUi.Button("Cancelar negociação",false,true,!busy,GUILayout.Width(210*scale),GUILayout.Height(44*scale)))_ = Cancel();
            GUILayout.FlexibleSpace();GUILayout.EndHorizontal();
        }

        void DrawSide(PlayerTradeParticipant side,string title,float scale)
        {
            GUILayout.BeginVertical(Artigo33WorldUi.Card,GUILayout.ExpandWidth(true),GUILayout.Height(210*scale));
            GUILayout.Label(title,Artigo33WorldUi.Title);GUILayout.Label("Dinheiro: R$ "+(side?.money??0).ToString("N0"),Artigo33WorldUi.Status);
            bool confirmed=side?.confirmed==true;GUILayout.Label(confirmed?"CONFIRMADO":"Aguardando confirmação",confirmed?Artigo33WorldUi.Positive:Artigo33WorldUi.Status);
            bool initiator=side?.id==trade.initiator?.id;
            var sideScroll=GUILayout.BeginScrollView(initiator?initiatorScroll:targetScroll,GUILayout.Height(120*scale));
            foreach(var offer in trade.offers??Array.Empty<PlayerTradeOfferedItem>())
            {
                if(offer.characterId!=side?.id)continue;
                GUILayout.BeginHorizontal();
                var icon=string.IsNullOrWhiteSpace(offer.iconKey)?null:Resources.Load<Sprite>("InventoryIcons/"+offer.iconKey);
                if(icon)GUILayout.Label(icon.texture,GUILayout.Width(30*scale),GUILayout.Height(30*scale));
                GUILayout.Label($"{offer.quantity} × {offer.name}\n{offer.category} · {offer.description}",Artigo33WorldUi.Status,GUILayout.ExpandWidth(true),GUILayout.MinHeight(40*scale));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if(initiator)initiatorScroll=sideScroll;else targetScroll=sideScroll;
            GUILayout.EndVertical();
        }

        static string StateLabel(string state)=>state switch{"REQUESTED"=>"Aguardando resposta","OPEN"=>"Em negociação","COMPLETED"=>"Concluída","EXPIRED"=>"Expirada",_=>"Cancelada"};
        static string Remaining(string value)=>DateTime.TryParse(value,out var expiry)?Mathf.Max(0,(int)(expiry.ToUniversalTime()-DateTime.UtcNow).TotalSeconds)+" s":"—";
    }
}
