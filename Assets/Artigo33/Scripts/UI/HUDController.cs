using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Economy;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [DefaultExecutionOrder(-100)]
    public sealed class HUDController : GameScreen
    {
        private ProgressionData progression;
        private WalletData wallet;
        private GameObject player;
        private PlayerCameraController cameraController;
        private LocalPistol pistol;
        private WorldSystemMenu systemMenu;
        private WorldDropInteraction dropInteraction;
        private PlayerTradeInteraction playerTradeInteraction;
        private StoreInteraction storeInteraction;
        private PersonalStorageInteraction storageInteraction;
        private bool menuOpen;
        private bool waitForAimRelease;
        private bool reportedMissingServices;
        private PhoneInventoryTest phoneInventory;
        internal bool ShowMinimap => isActiveAndEnabled && player && !menuOpen &&
            !(systemMenu && systemMenu.IsOpen) &&
            !(phoneInventory && phoneInventory.OwnsInput);
        private InventoryController inventory;
        private EquipmentController equipment;
        private readonly System.Collections.Generic.List<InventoryEntry> entries = new();
        private int hovered = -1, page;
        private Category category;
        private UnityEngine.Rendering.Volume wheelVolume;
        private const int Slots = 8;
        private const int PerPage = Slots-1;
        private static Vector2 WheelCenter => new Vector2(Screen.width*.5f,Screen.height*.53f);
        private static float Radius => Mathf.Min(Screen.width*.344f,Screen.height*.315f);
        private static Rect Centered(Vector2 p,float w,float h) => new Rect(p.x-w/2,p.y-h/2,w,h);

        private void OnEnable()
        {
            if (player && cameraController && player.TryGetComponent<PlayerController>(out var movement))
                BindLocalCamera(movement);
        }

        private void Update()
        {
            if (!player) return;
            var rawKeyboard = Keyboard.current;
            if (storageInteraction && storageInteraction.IsOpen)
            {
                if (rawKeyboard?.escapeKey.wasPressedThisFrame == true) storageInteraction.Close();
                return;
            }
            if (playerTradeInteraction && playerTradeInteraction.IsOpen)
            {
                if (rawKeyboard?.escapeKey.wasPressedThisFrame == true) playerTradeInteraction.Close();
                return;
            }
            if (storeInteraction && storeInteraction.IsOpen)
            {
                if (rawKeyboard?.escapeKey.wasPressedThisFrame == true) storeInteraction.Close();
                return;
            }
            if (dropInteraction && dropInteraction.IsOpen)
            {
                if (rawKeyboard?.escapeKey.wasPressedThisFrame == true) dropInteraction.Close();
                return;
            }
            if (systemMenu && systemMenu.IsOpen)
            {
                if (rawKeyboard?.escapeKey.wasPressedThisFrame == true) systemMenu.Close();
                return;
            }
            // The handset owns ESC until its close animation finishes. A second press opens ESC.
            if (phoneInventory && phoneInventory.OwnsInput) return;
            var keys = GameplayInput.Blocked ? null : Keyboard.current;
            var mouse = Mouse.current;
            if (!menuOpen && keys?.escapeKey.wasPressedThisFrame == true)
            {
                if (systemMenu) systemMenu.Open();
                return;
            }
            if (keys?.iKey.wasPressedThisFrame == true && phoneInventory && phoneInventory.Ready)
            {
                if (menuOpen || waitForAimRelease) SetWheel(false,false);
                return;
            }
            if (!menuOpen)
            {
                if (keys?.tabKey.wasPressedThisFrame == true && equipment && phoneInventory.Ready)
                {
                    SetCategory(Category.Weapon);
                    SetWheel(true,false);
                }
                else if (waitForAimRelease && mouse?.rightButton.isPressed != true && mouse?.leftButton.isPressed != true)
                    SetWheel(false,false);
                return;
            }

            bool cancel = keys == null || keys.escapeKey.wasPressedThisFrame || !Application.isFocused;
            if (!cancel && mouse != null)
            {
                var point = mouse.position.ReadValue();
                point.y = Screen.height-point.y;
                float scroll = mouse.scroll.ReadValue().y;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (TabRect(0).Contains(point)) SetCategory(Category.Weapon);
                    if (TabRect(1).Contains(point)) SetCategory(Category.Other);
                }
                if (scroll != 0)
                {
                    int pages = Mathf.Max(1,(entries.Count+PerPage-1)/PerPage);
                    if (pages == 1) SetCategory(category == Category.Weapon ? Category.Other : Category.Weapon);
                    else page = (page + (scroll < 0 ? 1 : -1) + pages) % pages;
                }
                hovered = SlotAt(point);
            }
            if (!cancel && keys.tabKey.isPressed) return;
            if (!cancel && mouse != null && hovered >= 0) SelectSlot(hovered);
            SetWheel(false,mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed));
        }

        private void SetWheel(bool open,bool wait)
        {
            menuOpen = open;
            waitForAimRelease = wait;
            bool blocked = open || wait;
            if (phoneInventory) phoneInventory.MenuBlocked = blocked;
            if (pistol) pistol.MenuOpen = blocked;
            if (cameraController) cameraController.SetMenuOpen(blocked);
            if (open && !wheelVolume)
            {
                var host = new GameObject("Radial blur");
                host.transform.SetParent(transform,false);
                wheelVolume = host.AddComponent<UnityEngine.Rendering.Volume>();
                wheelVolume.isGlobal = true;
                wheelVolume.priority = 1000;
                var blur = wheelVolume.profile.Add<UnityEngine.Rendering.Universal.DepthOfField>();
                blur.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian);
                blur.gaussianStart.Override(0);
                blur.gaussianEnd.Override(.3f);
                blur.gaussianMaxRadius.Override(1.5f);
            }
            if (wheelVolume) wheelVolume.enabled = open;
        }

        private void OnDisable()
        {
            if (menuOpen || waitForAimRelease) SetWheel(false,false);
        }

        private void SetCategory(Category value)
        {
            category = value;
            page = 0;
            hovered = -1;
            inventory.GetEntries(entries);
            entries.RemoveAll(e => e.Stored || e.Item.Kind != value || (!e.Equipped && e.Available <= 0));
        }

        private ItemDefinition SlotItem(int slot)
        {
            int i = page*PerPage + slot-1;
            return slot > 0 && i < entries.Count ? entries[i].Item : null;
        }

        private void SelectSlot(int slot)
        {
            var selected = SlotItem(slot);
            var previous = equipment.Equipped;
            if (selected == previous || (slot != 0 && (!selected || !selected.Prefab || inventory.Available(selected)<=0))) return;
            if (inventory.Online)
            {
                _ = inventory.Online.Change(selected ? "equip" : "unequip", selected ? selected : previous);
                return;
            }
            if (previous && !equipment.Unequip()) return;
            if (selected && !equipment.Equip(selected) && previous) equipment.Equip(previous);
        }

        private static Rect TabRect(int index) => Centered(
            new Vector2(Screen.width*.5f + (index-.5f)*Radius*.78f,Screen.height*.088f), Radius*.74f, Radius*.18f);

        private static Vector2 SlotCenter(int i)
        {
            float angle = i*Mathf.PI/4;
            return WheelCenter + new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*Radius;
        }

        private static int SlotAt(Vector2 point)
        {
            var delta = point-WheelCenter;
            if (delta.magnitude < Radius*.46f || delta.magnitude > Radius*1.32f ||
                TabRect(0).Contains(point) || TabRect(1).Contains(point)) return -1;
            return (Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.y)*4/Mathf.PI)+Slots)%Slots;
        }

        private static void Fill(Rect rect,Color color,float round=0)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,round);
        }

        private ItemDefinition unarmed;

        private void DrawIcon(ItemDefinition item,Vector2 center,float size)
        {
            var definition = item ? item : unarmed;
            var sprite = definition ? definition.Icon : null;
            if (sprite)
            {
                var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                float scale = Mathf.Min(size*1.44f/sprite.rect.width,size*.9f/sprite.rect.height);
                GUI.DrawTextureWithTexCoords(Centered(center,sprite.rect.width*scale,sprite.rect.height*scale),
                    sprite.texture,Rect.MinMaxRect(uv.x,uv.y,uv.z,uv.w));
                return;
            }
            void Shape(float x,float y,float w,float h) =>
                Fill(Centered(center+new Vector2(x,y)*size,w*size,h*size),Color.white,size*.025f);
            if (item)
            {
                Shape(0,.08f,.65f,.45f);
                Shape(0,-.235f,.7f,.13f);
            }
        }

        private void DrawWeaponWheel()
        {
            if (Event.current.type != EventType.Repaint) return;
            float r = Radius;
            var dark = new Color(.035f,.05f,.07f,.86f);
            var muted = new Color(.76f,.81f,.86f);
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.016f,.03f,.52f));
            var label = new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,
                fontStyle=FontStyle.Bold,wordWrap=true,fontSize=Mathf.Max(12,Mathf.RoundToInt(r*.064f))};
            for(int i=0;i<2;i++)
            {
                bool active = (i==0)==(category==Category.Weapon);
                var tab = TabRect(i);
                Fill(tab,active ? Color.white : dark,4);
                label.normal.textColor = active ? Color.black : muted;
                GUI.Label(tab,i==0?"ARMAS":"ITENS",label);
            }
            for(int i=0;i<Slots;i++)
            {
                var item = SlotItem(i);
                var pos = SlotCenter(i);
                bool empty = i!=0 && !item;
                var box = Centered(pos,r*.50f,r*.335f);
                if (hovered==i) Fill(Centered(pos,box.width+6,box.height+6),Color.white,9);
                Fill(box,empty ? new Color(.08f,.1f,.13f,.45f) : dark,7);
                if (empty) Fill(Centered(pos,r*.07f,2),new Color(1,1,1,.28f));
                else
                {
                    DrawIcon(item,pos,r*.31f);
                    if (item==equipment.Equipped) Fill(Centered(pos+Vector2.up*r*.145f,r*.18f,3),new Color(.34f,.94f,.78f));
                }
            }
            var current = SlotItem(hovered);
            string title = hovered<0 ? "Selecionar" : hovered==0 ? "Desarmado" : current ? current.DisplayName : "Vazio";
            string group = hovered==0 ? "MÃOS LIVRES" : category==Category.Weapon ? "ARMAS" : "ITENS";
            label.normal.textColor=Color.white;
            label.fontSize=Mathf.RoundToInt(r*.096f);
            GUI.Label(Centered(WheelCenter-Vector2.up*r*.06f,r*1.2f,r*.32f),title,label);
            label.normal.textColor=muted;
            label.fontSize=Mathf.RoundToInt(r*.055f);
            GUI.Label(Centered(WheelCenter+Vector2.up*r*.145f,r,r*.14f),group,label);
            string hint = entries.Count>PerPage ? $"Rolagem · página {page+1}/{(entries.Count+PerPage-1)/PerPage}" : "Clique nas abas";
            GUI.Label(Centered(new Vector2(Screen.width*.5f,Screen.height*.955f),Screen.width,r*.15f),
                hint+"    ·    Solte TAB para confirmar    ·    Esc para cancelar",label);
        }

        private bool TryGetGame(out GameManager game)
        {
            game = GameManager.Instance;
            string missing = !game ? "GameManager.Instance"
                : game.Characters == null ? "GameManager.Characters"
                : game.Progression == null ? "GameManager.Progression" : null;
            if (missing == null)
            {
                reportedMissingServices = false;
                return true;
            }

            if (!reportedMissingServices)
            {
                reportedMissingServices = true;
                Debug.LogWarning($"HUD indisponível: {missing} não inicializado.", this);
            }
            return false;
        }

        private void Start()
        {
            if (!TryGetGame(out var game)) return;
            if (game.Characters.Selected == null) SceneLoader.Open(SceneLoader.Selection);
            else _ = Notice.Run(Refresh, Expired);
        }

        private async Task Refresh()
        {
            if (!TryGetGame(out var game) || game.Characters.Selected == null) return;
            await game.Characters.Reload();
            if (!this || !isActiveAndEnabled || !game || game != GameManager.Instance) return;
            var character = game.Characters.Selected;
            if (character == null) return;
            var progressTask = game.Progression.Load(character.id);
            var walletTask = game.Progression.LoadWallet(character.id);
            await Task.WhenAll(progressTask, walletTask);
            if (!this || !isActiveAndEnabled || !game || game != GameManager.Instance) return;
            if (!player)
            {
                var state = await OnlineLoadout.Join(game.Api,character.id);
                if (!this || !isActiveAndEnabled || player || !game || game.Characters.Selected?.id!=character.id) return;
                SpawnLocalPlayer(game.Api, character.id);
                if (inventory && equipment)
                    player.AddComponent<OnlineLoadout>().Bind(game.Api,character.id,state);
                player.AddComponent<VehicleDriver>().Bind(cameraController,character.id);
            }
            else if (inventory && inventory.Online) await inventory.Online.Change("sync",null);
            progression = await progressTask;
            wallet = await walletTask;
        }

        internal async Task RefreshWalletAfterTrade(string characterId)
        {
            if (!TryGetGame(out var game) || game.Characters.Selected?.id != characterId) return;
            var updated = await game.Progression.LoadWallet(characterId);
            if (this && isActiveAndEnabled && game == GameManager.Instance &&
                game.Characters.Selected?.id == characterId)
                wallet = updated;
        }

        private void SpawnLocalPlayer(ApiClient api, string characterId)
        {
            // The scene owns one inactive prefab instance until the local player is ready.
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            var visual = System.Array.Find(roots, root => root.name == "LocalPlayerVisual");
            if (!visual)
                throw new System.InvalidOperationException("LocalPlayerVisual ausente na WorldScene.");

            player = new GameObject("Personagem");
            player.transform.position = new Vector3(0, 1, 0);
            var movement = player.AddComponent<PlayerController>();
            var motor = player.GetComponent<CharacterController>();
            motor.height = CharacterScaleProfile.AdultHeightMeters;
            motor.radius = CharacterScaleProfile.CapsuleRadiusMeters;
            motor.center = Vector3.up * (CharacterScaleProfile.AdultHeightMeters * 0.5f);
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = motor.center - Vector3.up * (motor.height * 0.5f);
            // Undo the presentation turn baked into the selection prefab.
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // Keep a clean visual before local phone, weapon and IK components are attached.
            var template = Instantiate(visual, player.transform, false);
            template.transform.SetParent(null, false);
            template.SetActive(false);
            visual.SetActive(true);
            var camera = Camera.main;
            if (!camera)
            {
                var cameraObject = new GameObject("Câmera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            cameraController = camera.GetComponent<PlayerCameraController>();
            if (!cameraController) cameraController = camera.gameObject.AddComponent<PlayerCameraController>();
            BindLocalCamera(movement);
            pistol = player.AddComponent<LocalPistol>();
            pistol.BindLocal(camera);
            pistol.MenuOpen = menuOpen;
            player.AddComponent<ShoulderPose>().Bind(visual.GetComponentInChildren<Animator>(), camera, pistol);
            player.AddComponent<BankApiClient>().Bind(api, characterId);
            SetupPhoneInventory(visual, movement, camera);
            var presence = player.AddComponent<WorldPresence>();
            presence.Bind(api, characterId, template, cameraController);
            dropInteraction = player.AddComponent<WorldDropInteraction>();
            dropInteraction.Bind(presence, movement, cameraController, pistol, phoneInventory);
            storeInteraction = player.AddComponent<StoreInteraction>();
            storeInteraction.Bind(api, characterId, presence, movement, cameraController, pistol, phoneInventory, null);
            storageInteraction = player.AddComponent<PersonalStorageInteraction>();
            storageInteraction.Bind(api, characterId, movement, cameraController, pistol, phoneInventory);
            playerTradeInteraction = player.AddComponent<PlayerTradeInteraction>();
            playerTradeInteraction.Bind(api, characterId, movement, cameraController, pistol, phoneInventory, storeInteraction, dropInteraction, this);
            systemMenu = GetComponent<WorldSystemMenu>();
            if (!systemMenu) systemMenu = gameObject.AddComponent<WorldSystemMenu>();
            systemMenu.Bind(movement, cameraController, phoneInventory, pistol, presence);
            if (camera.TryGetComponent<WorldMinimap>(out var map))
                map.Bind(this, presence, characterId);
        }

        private void SetupPhoneInventory(GameObject visual, PlayerController movement, Camera camera)
        {
            unarmed = Resources.Load<ItemDefinition>("InventoryEquipment/Unarmed");
            var item = Resources.Load<ItemDefinition>("InventoryEquipment/PistolCompactEast");
            var phone = Resources.Load<GameObject>("InventoryEquipment/phone1k");
            var screen = Resources.Load<Material>("InventoryEquipment/Screen1k");
            if (!item || !phone || !screen)
            {
                Debug.LogWarning("Phone inventory resources are missing. Run the ARTIGO33 phone inventory asset setup.", this);
                return;
            }

            inventory = player.AddComponent<InventoryController>();
            equipment = player.AddComponent<EquipmentController>();
            phoneInventory = player.AddComponent<PhoneInventoryTest>();
            phoneInventory.Configure(visual.GetComponentInChildren<Animator>(true), camera, inventory,
                equipment, item, phone, screen);
            phoneInventory.BindGameplay(cameraController, movement);
        }

        private void BindLocalCamera(PlayerController movement)
        {
            movement.BindLocalCamera(cameraController.transform);
            cameraController.BindLocalPlayer(player.transform, isLocalPlayer: true);
            if (menuOpen || waitForAimRelease) cameraController.SetMenuOpen(true);
        }

        protected override void OnDestroy()
        {
            if (systemMenu) systemMenu.Close();
            if (cameraController && player) cameraController.UnbindLocalPlayer(player.transform);
            base.OnDestroy();
        }

        private void OnGUI()
        {
            if (systemMenu && systemMenu.IsOpen)
            {
                systemMenu.Draw();
                return;
            }
            if (phoneInventory && phoneInventory.OwnsInput) return;
            if (menuOpen && equipment) DrawWeaponWheel();
            if (pistol && !menuOpen) pistol.DrawImpact();
            using (new GUILayout.AreaScope(new Rect(12, 12, 280, 210)))
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                if (!TryGetGame(out var game))
                {
                    GUILayout.Label("HUD indisponível. Aguardando serviços do jogo.");
                    return;
                }
                GUILayout.Label(game.Characters.Selected?.name ?? "Mundo");
                if (pistol && pistol.Equipped)
                {
                    var ammo = pistol.Ammo;
                    string hint = ammo.Reloading ? "Recarregando..." :
                        ammo.Loaded == 0 && ammo.Reserve == 0 ? "Sem munição" : "R recarregar";
                    GUILayout.Label($"Pistola   {ammo.Loaded} / {ammo.Reserve}   ·   {hint}");
                }
                Notice.Draw();
                DrawWorldControls();
            }
        }

        private void DrawWorldControls()
        {
            if (progression != null && wallet != null)
            {
                GUILayout.Label($"Nível {progression.level} · Saldo {wallet.money:N0}");
                XPBarController.Draw(progression);
                GUILayout.Label("WASD mover · Segure TAB · I celular");
                if (!menuOpen) return;
            }
            bool enabledBefore = GUI.enabled;
            try
            {
                GUI.enabled = enabledBefore && !Notice.Busy;
                if (GUILayout.Button("Atualizar dados")) _ = Notice.Run(Refresh, Expired);
                if (GUILayout.Button("Voltar aos personagens")) SceneLoader.Open(SceneLoader.Selection);
            }
            finally { GUI.enabled = enabledBefore; }
        }
    }
}
