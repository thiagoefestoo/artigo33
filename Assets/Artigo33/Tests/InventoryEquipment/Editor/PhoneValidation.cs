using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
using System.Collections;
using Artigo33.Tests.InventoryEquipment;
using Artigo33.Tests.InventoryEquipment.Editor;

[InitializeOnLoad]
public static class PhoneValidation
{
    const string Key = "Artigo33.PhoneValidation";
    static IEnumerator run;
    static int frame;
    static MediaEncoder video;
    static int videoFrame;
    static void StartVideo()
    {
        if(!System.Environment.GetCommandLineArgs().Contains("-phoneVideo")) return;
        videoFrame=0;
        var track=new VideoTrackAttributes
        {
            width=1280, height=720, frameRate=new MediaRational(30), includeAlpha=false
        };
        video=new MediaEncoder("Logs/Phone-touch.mp4",track);
    }

    static void RecordFrame()
    {
        if(video==null) return;
        if((videoFrame++ % 2)!=0) return;
        var camera=Camera.main;
        var oldTarget=camera.targetTexture;
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var image=new Texture2D(1280,720,TextureFormat.RGBA32,false);
        try
        {
            camera.targetTexture=rt;
            camera.Render();
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            if(!video.AddFrame(image)) throw new System.Exception("Video frame rejected");
        }
        finally
        {
            Object.Destroy(image);
            camera.targetTexture=oldTarget;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    static void StopVideo()
    {
        video?.Dispose();
        video=null;
    }
    static PhoneValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Key,false) || state != PlayModeStateChange.EnteredPlayMode) return;
            SessionState.SetBool(Key,false);
            run = Check();
            EditorApplication.update += Tick;
        };
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OfflineWorld()
    {
        if (!SessionState.GetBool(Key + ".World",false)) return;
        SessionState.SetBool(Key + ".World",false);
        var hud = Object.FindAnyObjectByType<Artigo33.HUDController>();
        hud.enabled = false;
        hud.SendMessage("SpawnLocalPlayer");
    }

    public static void World()
    {
        SessionState.SetBool(Key + ".World",true);
        EditorSceneManager.OpenScene("Assets/Artigo33/Scenes/WorldScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    public static void Test()
    {
        EditorSceneManager.OpenScene("Assets/Artigo33/Tests/InventoryEquipment/InventoryEquipmentTest.unity");
        if (!System.IO.File.Exists("Assets/Artigo33/Tests/InventoryEquipment/PhoneInventoryTest.unity"))
            PhoneInventoryTestBuilder.Prepare();
        EditorSceneManager.OpenScene("Assets/Artigo33/Tests/InventoryEquipment/PhoneInventoryTest.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (Time.frameCount <= frame) return;
        frame = Time.frameCount;
        try
        {
            if (run.MoveNext()) { RecordFrame(); return; }
            StopVideo();
            Debug.Log("PHONE PASS");
            EditorApplication.Exit(0);
        }
        catch (System.Exception ex)
        {
            StopVideo();
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    static void Require(bool condition,string name)
    {
        if (!condition) throw new System.Exception("Failed " + name);
        Debug.Log("PHONE OK " + name);
    }

    static void Capture(string name)
    {
        var camera = Camera.main;
        const int width=1920, height=1080;
        var rt = RenderTexture.GetTemporary(width,height,24);
        var old = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(width,height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,width,height),0,0);
        System.IO.File.WriteAllBytes("Logs/Phone-"+name+".png",image.EncodeToPNG());
        Object.Destroy(image);
        camera.targetTexture = null;
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(rt);
    }

    static void CaptureGrip(Canvas canvas)
    {
        var camera = canvas.worldCamera.transform;
        var display = canvas.transform;
        var original = new Pose(camera.position, camera.rotation);
        void From(string name, Vector3 offset)
        {
            camera.position = display.position + display.rotation * offset;
            camera.LookAt(display.position - display.right * .02f, display.up);
            Capture(name);
        }
        try
        {
            Capture("front");
            From("side", new Vector3(.29f,.045f,-.065f));
            From("rear", new Vector3(.01f,.045f,.34f));
        }
        finally { camera.SetPositionAndRotation(original.position,original.rotation); }
    }

    static void CheckDisplay(Canvas canvas)
    {
        var rect = (RectTransform)canvas.transform;
        var camera = canvas.worldCamera;
        var head = rect.GetComponentInParent<Animator>().GetBoneTransform(HumanBodyBones.Head);
        Require(Vector3.Dot(-rect.forward, head.position - rect.position) > 0, "display faces head");
        var body = rect.parent;
        var mesh = body.GetComponent<MeshFilter>().sharedMesh;
        var vertices = mesh.vertices;
        var indices = mesh.GetTriangles(1); // Screen1k on phone1k
        var surface = indices.Select(i => rect.InverseTransformPoint(body.TransformPoint(vertices[i]))).ToArray();
        var plane = surface.Where(v => Mathf.Abs(v.z * rect.localScale.z - .0007f) < .0001f).ToArray();
        Require(plane.Length > surface.Length / 2 && plane.Min(v => v.x) < rect.rect.xMin &&
            plane.Max(v => v.x) > rect.rect.xMax && plane.Min(v => v.y) < rect.rect.yMin &&
            plane.Max(v => v.y) > rect.rect.yMax, "canvas fits front glass");
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Require(corners.Select(camera.WorldToViewportPoint).All(v => v.z > camera.nearClipPlane &&
            v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1), "full menu visible");
        var rig = rect.GetComponentInParent<Animator>();
        for (int i = 0; i < 15; ++i)
        {
            var joint = rig.GetBoneTransform((HumanBodyBones)((int)HumanBodyBones.LeftThumbProximal + i));
            if (!joint || joint.childCount == 0) continue;
            for (int step = 0; step <= 8; ++step)
            {
                var sample = Vector3.Lerp(joint.position, joint.GetChild(0).position, step / 8f);
                var point = Quaternion.Inverse(rect.rotation) * (sample - rect.position);
                if (Mathf.Abs(point.x) < .036f && Mathf.Abs(point.y) < .073f && point.z < .012f)
                    throw new System.Exception("Finger inside case or over display: " + joint.name);
            }
        }
        Debug.Log("PHONE OK left finger clearance");
    }

    static IEnumerator Check()
    {
        Time.captureFramerate = 60;
        bool world = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "WorldScene";
        // Remote phone visuals have no private inventory or equipment controller.
        var phone = Object.FindObjectsByType<PhoneInventoryTest>()
            .FirstOrDefault(p => p.GetComponent<InventoryController>() && p.GetComponent<EquipmentController>());
        var inventory = phone.GetComponent<InventoryController>();
        var gear = phone.GetComponent<EquipmentController>();
        var item = world ? Resources.Load<ItemDefinition>("InventoryEquipment/PistolCompactEast") : AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Artigo33/Tests/InventoryEquipment/PistolCompactEast.asset");
        for(int i=0;i<35;i++) yield return null;
        Require(phone.Ready,"ready");
        Capture("closed");
        var keys = new[]{"count","equipped","count.stored"}.Select(k=>"A33.Inventory."+item.Id+"."+k).ToArray();
        var saved = keys.Select(k=>PlayerPrefs.GetInt(k,-1)).ToArray();
        try
        {
            gear.Unequip();
            inventory.SetStored(item,false);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            void Tap(UnityEngine.InputSystem.Key key)
            {
                void Send()
                {
                    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                    keyboard.MakeCurrent();
                    InputState.Change(keyboard, new KeyboardState(key));
                    InputSystem.onAfterUpdate -= Send;
                }
                InputSystem.onAfterUpdate += Send;
            }
            Tap(UnityEngine.InputSystem.Key.I);
            for(int i=0;i<12;i++) yield return null;
            Require(phone.State == PhoneInventoryTest.PhonePhase.Opening && phone.OwnsInput,"opening");
            Tap(UnityEngine.InputSystem.Key.I);
            for(int i=0;i<5;i++) yield return null;
            Tap(UnityEngine.InputSystem.Key.Escape);
            for(int i=0;i<125;i++) yield return null;
            Require(phone.IsOpen,"I opens once");
            Tap(UnityEngine.InputSystem.Key.I);
            var animator = phone.GetComponentInChildren<Animator>();
            int layer = animator.GetLayerIndex("Smartphone_TransformMask_Test");
            bool wrapped = false;
            float previous = 0;
            var canvas = phone.GetComponentInChildren<Canvas>();
            var display = canvas.transform;
            var wrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var mount = wrist.InverseTransformPoint(display.position);
            var mountRotation = Quaternion.Inverse(wrist.rotation)*display.rotation;
            for (int i=0; i<1500; ++i)
            {
                yield return null;
                float time = animator.GetCurrentAnimatorStateInfo(layer).normalizedTime;
                if (!phone.IsOpen || time < .08f || time >= .84f)
                    throw new System.Exception("Unexpected exit from texting section at " + time);
                var viewport = canvas.worldCamera.WorldToViewportPoint(display.position);
                if (Mathf.Abs(viewport.x-.5f)>.002f || Mathf.Abs(viewport.y-.5f)>.002f ||
                    Mathf.Abs(viewport.z-.26f)>.001f || Vector3.Distance(wrist.TransformPoint(mount),display.position)>.001f ||
                    Quaternion.Angle(wrist.rotation*mountRotation,display.rotation)>.5f)
                    throw new System.Exception("Phone moved relative to camera or wrist: "+viewport);
                wrapped |= time < previous;
                previous = time;
            }
            Require(wrapped,"hold survives full clip and repeated I");
            Debug.Log("PHONE OK stable wrist mount and camera distance for 1500 frames");
            Require(phone.CurrentPage=="Home","opens on Home");
            Capture("home");
            Require(canvas && canvas.renderMode == RenderMode.WorldSpace,"world canvas");
            CaptureGrip(canvas);
            CheckDisplay(canvas);
            void Press(string label) => canvas.GetComponentsInChildren<PhoneAction>().Single(a=>a.name==label).Activate();
            Vector3 Click(string label,float x=0,float y=0)
            {
                var button = canvas.GetComponentsInChildren<PhoneAction>().Single(a=>a.name==label);
                var worldPoint = button.transform.TransformPoint(new Vector3(x,y,0));
                var point = Camera.main.WorldToScreenPoint(worldPoint);
                var mouse = InputSystem.AddDevice<Mouse>();
                void SendClick()
                {
                    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                    mouse.MakeCurrent();
                    InputState.Change(mouse,new MouseState { position = point, buttons = 1 });
                    InputSystem.onAfterUpdate -= SendClick;
                    InputSystem.onAfterUpdate += Release;
                }
                void Release()
                {
                    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                    InputSystem.onAfterUpdate -= Release;
                    InputSystem.RemoveDevice(mouse);
                }
                InputSystem.onAfterUpdate += SendClick;
                return Quaternion.Inverse(display.rotation)*(worldPoint-display.position);
            }
            bool originalTouch = phone.TouchEnabled;
            phone.TouchEnabled = true;
            var settings=new SerializedObject(phone);
            var sound=settings.FindProperty("pose.sound");
            bool originalSound=sound.boolValue;
            sound.boolValue=false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            StartVideo();
            for(int i=0;i<24;i++) yield return null;
            var tip=animator.GetBoneTransform(HumanBodyBones.RightIndexDistal).GetChild(0);
            Vector3 TipPosition()
            {
                var sample = Quaternion.Inverse(display.rotation)*(tip.position-display.position);
                if(Mathf.Abs(sample.x)<.04f && Mathf.Abs(sample.y)<.077f && sample.z>-.005f)
                    throw new System.Exception("Touch crossed glass: "+sample.ToString("F4"));
                return sample;
            }
            foreach(string title in new[]{"Mapa","Contatos","BB","Mensagens","Veículos","Missões",
                "Configurações","Câmera","Loja","Perfil","Notícias","Dock Mensagens","Dock Mapa","Dock Contatos","Dock Câmera"})
            {
                var local = Click(title,title is "BB" or "Notícias" ? 29 : -26,23);
                for(int i=0;i<32;i++)
                {
                    yield return null;
                    var hit=TipPosition();
                    if(i!=11) continue;
                    if(title=="Mapa" || title=="BB" || title=="Câmera" || title=="Notícias")
                        Capture("tap-"+title);
                    Debug.Log($"PHONE CONTACT {hit.ToString("F4")} target {local.ToString("F4")}");
                    Require(hit.z<0 && hit.z>-.015f && Vector2.Distance(hit,local)<.0015f,"off-center contact "+title);
                }
                Require(phone.IsOpen && phone.CurrentPage==title.Replace("Dock ","") &&
                    canvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t=>t.text==(title=="BB"?"Bostil Bank":"Em desenvolvimento")),title);
                if(title=="Mapa")
                {
                    Capture("map");
                    Require(!canvas.GetComponent<AudioSource>(),"sound disabled");
                    sound.boolValue=true;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                var nav=Click(title=="Mapa"?"Voltar":"Home",8,4);
                for(int i=0;i<32;i++)
                {
                    yield return null;
                    var hit=TipPosition();
                    if(i==13 && (title=="Mapa" || title=="BB"))
                        Require(Vector2.Distance(hit,nav)<.0015f && hit.z<0 && hit.z>-.015f,"navigation contact "+title);
                }
                if(title=="Mapa")
                {
                    Require(TipPosition().magnitude>.15f,"free hand returned during navigation");
                    var audio=canvas.GetComponent<AudioSource>();
                    Require(audio && audio.clip && audio.clip.length<.1f && audio.volume>0,"tap audio enabled");
                    var signal = new float[audio.clip.samples];
                    Require(audio.clip.GetData(signal,0) && signal.Any(x=>Mathf.Abs(x)>.05f),"non-silent tap clip");
                    sound.boolValue=originalSound;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                Require(phone.IsOpen && phone.CurrentPage=="Home","return Home");
            }
            var topLeft=Click("Inventário",-25,22);
            for(int i=0;i<32;i++)
            {
                yield return null;
                if(i==3 || i==6) Click("BB");
                if(i!=11) continue;
                Capture("tap-inventory");
                var hit=TipPosition();
                Require(Vector2.Distance(hit,topLeft)<.0015f && hit.z<0 && hit.z>-.015f,"top left and rapid clicks");
            }
            Require(TipPosition().magnitude>.15f,"rapid clicks leave no queued gesture");
            Require(phone.IsOpen && phone.CurrentPage=="Inventário","inventory opens");
            Capture("available");
            Click("Equip.");
            for(int i=0;i<18;i++) yield return null;
            Require(canvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t=>t.text.Contains("MÃO DIREITA")) &&
                canvas.GetComponentsInChildren<PhoneAction>().Any(a=>a.name=="Equipar"),"equipment section and slot");
            Click("Equipar");
            for(int i=0;i<18;i++) yield return null;
            Require(gear.Equipped==item,"equip from smartphone equipment section");
            Click("Desequipar");
            for(int i=0;i<18;i++) yield return null;
            Require(!gear.Equipped,"unequip from smartphone equipment section");
            Click("Dispon\u00edveis");
            for(int i=0;i<18;i++) yield return null;
            Tap(UnityEngine.InputSystem.Key.I);
            for(int i=0;i<4;i++) yield return null;
            Require(phone.IsOpen && phone.CurrentPage=="Inventário","I leaves active app unchanged");
            Click("Guardados");
            for(int i=0;i<17;i++) yield return null;
            Require(canvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t=>t.text=="Nenhum item"),"stored tab");
            Click("Voltar");
            for(int i=0;i<17;i++) yield return null;
            Require(phone.IsOpen && canvas.GetComponentsInChildren<PhoneAction>().Any(a=>a.name=="Equipar"),"back to available");
            Click("Equipar");
            for(int i=0;i<32;i++) yield return null;
            Capture("equipped");
            if (world) Require(gear.Equipped == item && !phone.GetComponent<Artigo33.Combat.LocalPistol>().Equipped,
                "equipped weapon hidden during phone use");
            Require(gear.Equipped && inventory.Owned(item)==1 && !inventory.Add(item),"equip and limit");
            Require(phone.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand).Find("WeaponSocket_RightHand").childCount==1,"single weapon");
            gear.enabled = false;
            Require(inventory.WasEquipped(item),"remember equipped");
            gear.enabled = true;
            Require(gear.Equipped == item,"restore equipped");
            Press("Desequipar");
            if (world) Require(!phone.GetComponent<Artigo33.Combat.LocalPistol>().Equipped,"combat released");
            Press("Guardar");
            yield return null;
            Capture("stored");
            var copy = new GameObject("Reload").AddComponent<InventoryController>();
            Require(copy.Owned(item)==1 && copy.Available(item)==0 && !copy.WasEquipped(item),"stored reload");
            Press("Retirar");
            Press("Equipados");
            Press("Guardados");
            Press("Disponíveis");
            Require(phone.IsOpen && canvas.isActiveAndEnabled, "inventory actions keep phone open");
            var start = phone.transform.position;
            keyboard.MakeCurrent();
            void Walk()
            {
                if (InputState.currentUpdateType == InputUpdateType.Dynamic)
                    InputState.Change(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift));
            }
            InputSystem.onAfterUpdate += Walk;
            for(int i=0;i<30;i++) yield return null;
            Capture("walking");
            Debug.Log($"PHONE WALK {start} {phone.transform.position}");
            bool walked = (phone.transform.position-start).sqrMagnitude>.001f && phone.IsOpen;
            var view = Camera.main.transform;
            var original = view.rotation;
            var center = phone.GetComponent<CharacterController>().bounds.center;
            view.SetPositionAndRotation(center+new Vector3(-1.6f,.45f,3.6f),Quaternion.identity);
            view.LookAt(center);
            Capture("character");
            view.rotation = original;
            InputSystem.onAfterUpdate -= Walk;
            Click("Home");
            for(int i=0;i<7;i++) yield return null;
            Require(phone.CurrentPage=="Inventário","action waits for physical contact");
            Tap(UnityEngine.InputSystem.Key.Escape);
            yield return null;
            yield return null;
            Require(phone.State == PhoneInventoryTest.PhonePhase.Closing && phone.OwnsInput &&
                canvas.transform.parent.gameObject.activeSelf,"ESC starts closing");
            Require(phone.CurrentPage=="Inventário","Esc cancels pending tap");
            phone.TouchEnabled = originalTouch;
            Tap(UnityEngine.InputSystem.Key.I);
            for(int i=0;i<10;i++) yield return null;
            Tap(UnityEngine.InputSystem.Key.Escape);
            for(int i=0;i<135;i++) yield return null;
            Require(phone.State == PhoneInventoryTest.PhonePhase.Closed && !phone.OwnsInput &&
                !canvas.transform.parent.gameObject.activeSelf,"closed once and hidden");
            InputSystem.onAfterUpdate += Walk;
            start = phone.transform.position;
            for(int i=0;i<45;i++) yield return null;
            Capture("restored");
            Debug.Log($"PHONE CLOSE {phone.transform.position} {Camera.main.fieldOfView} dt={Time.deltaTime}");
            Require(!canvas.isActiveAndEnabled && Camera.main.fieldOfView>40 && (phone.transform.position-start).sqrMagnitude>.001f,"close and walk");
            Require(walked,"walk open");
            InputSystem.onAfterUpdate -= Walk;
            Tap(UnityEngine.InputSystem.Key.I);
            yield return null;
            yield return null;
            for(int i=0;i<135;i++) yield return null;
            InputSystem.RemoveDevice(keyboard);
            Require(phone.CurrentPage=="Home" && canvas.isActiveAndEnabled && inventory.Available(item)==1,"reopen on Home");
            for(int i=0;i<24;i++) yield return null;
            StopVideo();
        }
        finally
        {
            for(int i=0;i<keys.Length;i++)
                if(saved[i]<0) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetInt(keys[i],saved[i]);
            PlayerPrefs.Save();
        }
    }

    public static void Build()
    {
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            "Builds/PhoneValidation/Artigo33.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("PHONE BUILD " + report.summary.result);
        if(report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
