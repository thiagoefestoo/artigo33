using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33.Economy
{
    [DefaultExecutionOrder(114)]
    public sealed class PersonalStorageInteraction : MonoBehaviour
    {
        [Serializable] sealed class NearbyResponse { public Point[] items; }
        [Serializable] sealed class Point { public string id,code,name; public float x,y,z,interactionRadius; public int capacitySlots,capacityWeightGrams; }
        [Serializable] sealed class Item { public string code,name,description,category,iconKey; public int quantity,unitWeightGrams; public bool storable,equipped,stored; }
        [Serializable] sealed class State { public string id,code,name; public int capacitySlots,capacityWeightGrams,usedSlots,usedWeightGrams; public Item[] inventory,items; }
        [Serializable] sealed class MoveInput { public string operationId,itemCode; public int quantity; }
        [Serializable] sealed class MoveResult { public string action,itemCode; public int quantity,usedSlots,capacitySlots,usedWeightGrams,capacityWeightGrams; }

        readonly Dictionary<string,int> quantities=new();
        ApiClient api;
        string character,message;
        PlayerController movement;
        PlayerCameraController cameraController;
        LocalPistol pistol;
        PhoneInventoryTest phone;
        Point[] nearby=Array.Empty<Point>();
        State state;
        bool open,busy,loading,messageError;
        double nextPoll;
        Vector2 inventoryScroll,storageScroll;
        internal bool IsOpen=>open;
        internal bool HasNearby=>nearby!=null&&nearby.Length>0;

        internal void Bind(ApiClient client,string characterId,PlayerController owner,PlayerCameraController camera,LocalPistol weapon,PhoneInventoryTest handset)
        {api=client;character=characterId;movement=owner;cameraController=camera;pistol=weapon;phone=handset;nextPoll=0;}

        void Update()
        {
            if(!isActiveAndEnabled||api==null||!GameManager.Instance||GameManager.Instance.Characters.Selected?.id!=character)return;
            if(!Application.isFocused&&open){Close();return;}
            if(!open&&Time.realtimeSinceStartupAsDouble>=nextPoll&&!loading)_=RefreshNearby();
            else if(open&&(nearby==null||nearby.Length==0)){Close();}
        }

        async Task RefreshNearby()
        {
            loading=true;nextPoll=Time.realtimeSinceStartupAsDouble+1.1;
            try{var result=await api.Send<NearbyResponse>("GET","/characters/"+character+"/storage/nearby");nearby=result?.items??Array.Empty<Point>();}
            catch(ApiException){nearby=Array.Empty<Point>();}
            finally{loading=false;}
        }

        internal bool TryOpen()
        {
            if(open||!HasNearby||GameplayInput.Blocked||phone&&phone.OwnsInput)return false;
            open=true;state=null;message="Carregando armazenamento…";messageError=false;quantities.Clear();CaptureControls();_ = Load();return true;
        }

        void CaptureControls()
        {
            GameplayInput.SetWorldInteractionOpen(true);movement?.SetInputSuspended(true);
            if(phone)phone.MenuBlocked=true;if(pistol)pistol.MenuOpen=true;
            if(cameraController)cameraController.SetMenuOpen(true);else{Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        }

        internal void Close()
        {
            if(!open)return;open=false;state=null;quantities.Clear();GameplayInput.SetWorldInteractionOpen(false);movement?.SetInputSuspended(false);
            if(phone)phone.MenuBlocked=false;if(pistol)pistol.MenuOpen=false;
            if(cameraController)cameraController.SetMenuOpen(false);else{Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        }

        async Task Load()
        {
            if(nearby==null||nearby.Length==0){Close();return;}
            try{state=await api.Send<State>("GET","/characters/"+character+"/storage/"+nearby[0].code);message=null;messageError=false;}
            catch(ApiException ex){message=ex.Message;messageError=true;}
        }

        async Task Move(string action,Item item)
        {
            if(busy||!open||item==null||state==null)return;
            int quantity=Mathf.Clamp(quantities.TryGetValue(item.code,out var value)?value:1,1,Mathf.Max(1,item.quantity));
            busy=true;message="Confirmando movimentação no servidor…";messageError=false;
            try
            {
                var result=await api.Send<MoveResult>("POST","/characters/"+character+"/storage/"+state.code+"/"+action,
                    new MoveInput{operationId=Guid.NewGuid().ToString(),itemCode=item.code,quantity=quantity});
                if(!this||!open)return;
                message=(action=="deposit"?"Depósito confirmado: ":"Retirada confirmada: ")+result.quantity+" × "+item.name;
                messageError=false;await Load();
            }
            catch(ApiException ex){message=ex.Message;messageError=true;}
            finally{busy=false;}
        }

        int Quantity(Item item)
        {
            if(!quantities.TryGetValue(item.code,out var value)){value=1;quantities[item.code]=value;}
            value=Mathf.Clamp(value,1,Mathf.Max(1,item.quantity));
            GUILayout.BeginHorizontal();
            if(Artigo33WorldUi.Button("−",false,false,!busy&&value>1,GUILayout.Width(34),GUILayout.Height(34)))value--;
            GUILayout.Label(value.ToString(),Artigo33WorldUi.Title,GUILayout.Width(32),GUILayout.Height(34));
            if(Artigo33WorldUi.Button("+",false,false,!busy&&value<item.quantity,GUILayout.Width(34),GUILayout.Height(34)))value++;
            GUILayout.EndHorizontal();quantities[item.code]=value;return value;
        }

        void OnGUI()
        {
            using(Artigo33WorldUi.Begin())
            {
                if(!open)
                {
                    if(!HasNearby||phone&&phone.OwnsInput||GameplayInput.Blocked||!Camera.main)return;
                    var point=nearby[0];var screen=Camera.main.WorldToScreenPoint(new Vector3(point.x,point.y,point.z));
                    if(screen.z>0)Artigo33WorldUi.DrawPrompt(new Rect(Screen.width*.5f-190,Screen.height*.78f,380,56),"E",point.name,"Acessar armazenamento");
                    return;
                }
                float scale=Mathf.Clamp(Screen.height/900f,.72f,1.1f);
                float width=Mathf.Min(1120*scale,Screen.width-24),height=Mathf.Min(760*scale,Screen.height-24);
                var panel=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
                Artigo33WorldUi.DrawOverlay(new Color(Artigo33UiTheme.Background.r,Artigo33UiTheme.Background.g,Artigo33UiTheme.Background.b,.76f));
                Artigo33WorldUi.DrawPanel(panel);
                GUILayout.BeginArea(new Rect(panel.x+20*scale,panel.y+16*scale,panel.width-40*scale,panel.height-32*scale));
                GUILayout.BeginHorizontal();GUILayout.Label("ARMAZENAMENTO PESSOAL",Artigo33WorldUi.Title);GUILayout.FlexibleSpace();if(Artigo33WorldUi.Button("Fechar",false,false,!busy,GUILayout.Width(100*scale)))Close();GUILayout.EndHorizontal();
                if(state==null){Artigo33WorldUi.DrawStatus(GUILayoutUtility.GetRect(200,38),message??"Carregando…",messageError);GUILayout.EndArea();return;}
                GUILayout.Label(state.name+"  ·  "+state.usedSlots+"/"+state.capacitySlots+" slots  ·  "+(state.usedWeightGrams/1000f).ToString("0.0")+"/"+(state.capacityWeightGrams/1000f).ToString("0.0")+" kg",Artigo33WorldUi.Status,GUILayout.Height(30*scale));
                GUILayout.BeginHorizontal();
                DrawPanel("INVENTÁRIO DO PERSONAGEM",state.inventory??Array.Empty<Item>(),ref inventoryScroll,true,scale);
                DrawPanel("ARMAZENADO",state.items??Array.Empty<Item>(),ref storageScroll,false,scale);
                GUILayout.EndHorizontal();
                if(!string.IsNullOrEmpty(message))Artigo33WorldUi.DrawStatus(GUILayoutUtility.GetRect(200,38*scale),message,messageError);
                GUILayout.EndArea();
            }
        }

        void DrawPanel(string title,Item[] items,ref Vector2 scroll,bool deposit,float scale)
        {
            GUILayout.BeginVertical(Artigo33WorldUi.Card,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            GUILayout.Label(title,Artigo33WorldUi.Title,GUILayout.Height(32*scale));
            scroll=GUILayout.BeginScrollView(scroll,false,true,GUILayout.ExpandHeight(true));
            if(items.Length==0)GUILayout.Label(deposit?"Inventário vazio.":"Nenhum item armazenado.",Artigo33WorldUi.Status,GUILayout.Height(60*scale));
            foreach(var item in items)
            {
                GUILayout.BeginVertical(Artigo33WorldUi.Card,GUILayout.ExpandWidth(true));GUILayout.BeginHorizontal();
                var icon=string.IsNullOrWhiteSpace(item.iconKey)?null:Resources.Load<Sprite>("InventoryIcons/"+item.iconKey);
                if(icon)GUILayout.Label(icon.texture,GUILayout.Width(48*scale),GUILayout.Height(48*scale));
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));GUILayout.Label(item.name,Artigo33WorldUi.Title);GUILayout.Label(item.description+" · "+item.category,Artigo33WorldUi.Status);GUILayout.Label("Quantidade: "+item.quantity+" · Peso un.: "+(item.unitWeightGrams/1000f).ToString("0.###")+" kg",Artigo33WorldUi.Status);GUILayout.EndVertical();
                GUILayout.EndHorizontal();GUILayout.BeginHorizontal();
                int amount=Quantity(item);GUILayout.FlexibleSpace();
                bool canMove=!busy&&item.quantity>0&&(deposit?item.storable&&!item.equipped:true);
                if(Artigo33WorldUi.Button(deposit?"Depositar":"Retirar",true,false,canMove,GUILayout.Width(145*scale),GUILayout.Height(42*scale)))_ = Move(deposit?"deposit":"withdraw",item);
                GUILayout.EndHorizontal();GUILayout.EndVertical();GUILayout.Space(6*scale);
            }
            GUILayout.EndScrollView();GUILayout.EndVertical();
        }
    }
}
