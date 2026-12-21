using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class PoloRuntimeColliderAudit
{
    const string Root = "Backups/Etapa79A-Fase3";
    const string Request = Root + "/RUN-AUDIT.txt";
    const string Armed = Root + "/ARMED.txt";
    static readonly List<string> Lines = new();
    static PoloRuntimeColliderAudit()
    {
        SceneView.duringSceneGui += Draw;
        EditorApplication.update += RunRequested;
    }
    [MenuItem("ARTIGO33/Diagnóstico Runtime/Armar captura do personagem")]
    static void ArmCapture()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Armed, DateTime.UtcNow.ToString("O"));
        Debug.Log("Captura runtime armada. Entre no mundo e, após o jogador local ser instanciado, use Capturar estado atual.");
    }
    [MenuItem("ARTIGO33/Diagnóstico Runtime/Capturar estado atual")]
    static void CaptureCurrent()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Request, DateTime.UtcNow.ToString("O"));
        EditorApplication.update += RunRequested;
    }
    [MenuItem("ARTIGO33/Diagnóstico Runtime/Inspecionar Polo na WorldScene")]
    static void RequestRun()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Request, DateTime.UtcNow.ToString("O"));
        EditorApplication.update += RunRequested;
        SceneView.RepaintAll();
    }
    static string PathOf(Transform t)
    {
        var names = new Stack<string>();
        while (t) { names.Push(t.name); t = t.parent; }
        return string.Join("/", names);
    }
    static string Classify(Collider c, Transform car)
    {
        if (c is WheelCollider) return "Roda/física de roda";
        if (c.transform == car || c.transform.IsChildOf(car))
        {
            var local = car.InverseTransformPoint(c.bounds.center);
            if (Mathf.Abs(local.x) > .52f && local.y > .25f && Mathf.Abs(local.z) < 1.55f) return "Porta/lateral externa";
            if (local.y < .62f && Mathf.Abs(local.x) < .62f) return "Interior/assoalho";
            if (local.y > .55f && Mathf.Abs(local.x) > .48f) return "Carroceria externa";
            return "Componente auxiliar do veículo";
        }
        return "Ambiente externo";
    }
    static string ColliderRecord(Collider c, Transform car)
    {
        var b = c.bounds;
        string shape = c switch
        {
            BoxCollider x => $"Box center={x.center} size={x.size}",
            MeshCollider x => $"Mesh mesh={(x.sharedMesh ? x.sharedMesh.name : "null")} convex={x.convex}",
            CapsuleCollider x => $"Capsule center={x.center} radius={x.radius} height={x.height} direction={x.direction}",
            SphereCollider x => $"Sphere center={x.center} radius={x.radius}",
            WheelCollider x => $"Wheel center={x.center} radius={x.radius} suspension={x.suspensionDistance}",
            _ => c.GetType().Name
        };
        return $"{c.name}|{PathOf(c.transform)}|{shape}|boundsCenter={b.center}|boundsSize={b.size}|layer={c.gameObject.layer}:{LayerMask.LayerToName(c.gameObject.layer)}|trigger={c.isTrigger}|enabled={c.enabled}|worldPos={c.transform.position}|worldRot={c.transform.rotation.eulerAngles}|class={Classify(c, car)}";
    }
    static void RunRequested()
    {
        if (!File.Exists(Request)) return;
        EditorApplication.update -= RunRequested;
        File.Delete(Request);
        try { Run(); }
        catch (Exception e) { File.WriteAllText(Root + "/Relatorio-Desembarque-Runtime.txt", "AUDIT FAILURE\n" + e); }
    }
    static void Run()
    {
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s.isLoaded).ToArray();
        var allTransforms = scenes.SelectMany(s => s.GetRootGameObjects()).SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        // Identify the local player by HUDController.player plus the expected runtime
        // components and camera binding. Type-name reflection avoids Editor/runtime asmdef coupling.
        var hudType = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
            .FirstOrDefault(t => t.FullName == "Artigo33.HUDController");
        object hud = null; GameObject player = null;
        if (hudType != null)
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (!hudType.IsInstanceOfType(mb)) continue;
                var field = hudType.GetField("player", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var candidate = field?.GetValue(mb) as GameObject;
                if (!candidate) continue;
                var components = candidate.GetComponentsInChildren<MonoBehaviour>(true).Where(x => x).Select(x => x.GetType().Name).ToHashSet();
                if (components.Contains("PlayerController") && components.Contains("LocalPistol") && components.Contains("ShoulderPose") && components.Contains("VehicleDriver")) { hud = mb; player = candidate; break; }
            }
        var cc = player ? player.GetComponent<CharacterController>() : null;
        var driver = player ? player.GetComponents<MonoBehaviour>().FirstOrDefault(x => x && x.GetType().Name == "VehicleDriver") : null;
        var carTransform = allTransforms.FirstOrDefault(x => x.name == "Polo2024");
        if (!carTransform)
            carTransform = allTransforms.FirstOrDefault(x => x.GetComponents<MonoBehaviour>().Any(m => m && m.GetType().Name == "VehicleController"));
        var car = carTransform ? carTransform.gameObject : null;
        if (!car) throw new InvalidOperationException("Instância Polo2024 não encontrada na WorldScene.");
        var ct = car.transform;
        Physics.SyncTransforms();
        Lines.Clear();
        Lines.Add("ARTIGO33 runtime collider audit"); Lines.Add("UTC=" + DateTime.UtcNow.ToString("O"));
        Lines.Add("PlayMode=" + EditorApplication.isPlaying + " Armed=" + File.Exists(Armed));
        foreach (var s in scenes) Lines.Add("LOADED_SCENE=" + s.name + "|" + s.path + "|valid=" + s.IsValid());
        Lines.Add("Vehicle=" + PathOf(ct) + " pos=" + ct.position + " rot=" + ct.rotation.eulerAngles + " scale=" + ct.lossyScale);
        Lines.Add("VehicleComponents=" + string.Join(",", car.GetComponents<MonoBehaviour>().Where(m => m).Select(m => m.GetType().Name)));
        var colliders = car.GetComponentsInChildren<Collider>(true);
        Lines.Add("ColliderCount=" + colliders.Length);
        foreach (var c in colliders) Lines.Add("COLLIDER|" + ColliderRecord(c, ct));
        Lines.Add("LOCAL_PLAYER=" + (player ? PathOf(player.transform) : "NOT_IDENTIFIED") + "|HUD=" + (hud != null) + "|VehicleDriver=" + (driver != null));
        if (player) Lines.Add("PLAYER_COMPONENTS=" + string.Join(",", player.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m).Select(m => PathOf(m.transform) + ":" + m.GetType().Name + ":enabled=" + m.enabled)));
        if (cc)
        {
            Vector3 worldCenter = cc.transform.TransformPoint(cc.center);
            float scale = Mathf.Max(cc.transform.lossyScale.x, cc.transform.lossyScale.z);
            float radius = cc.radius * scale;
            float height = Mathf.Max(cc.height * cc.transform.lossyScale.y, radius * 2);
            float half = height * .5f - radius;
            Vector3 bottom = worldCenter + Vector3.down * half;
            Vector3 top = worldCenter + Vector3.up * half;
            Lines.Add($"CHARACTER|{PathOf(cc.transform)}|height={cc.height}|radius={cc.radius}|center={cc.center}|skin={cc.skinWidth}|slope={cc.slopeLimit}|step={cc.stepOffset}|enabled={cc.enabled}|pos={cc.transform.position}|scale={cc.transform.lossyScale}|capsuleWorldBottom={bottom}|capsuleWorldTop={top}|worldRadius={radius}");
            var exit = ct.Find("DriverExitPoint");
            if (!exit) throw new InvalidOperationException("DriverExitPoint não encontrado na hierarquia do Polo.");
            var points = new List<(string,Vector3)> { ("DriverExitPoint", exit.position), ("doorPrimary", ct.TransformPoint(-1.55f,0,-.35f)), ("doorRear",ct.TransformPoint(-1.72f,0,-.62f)), ("doorMid",ct.TransformPoint(-1.82f,0,-.12f)), ("doorFront",ct.TransformPoint(-1.72f,0,.42f)) };
            foreach (var (name, point) in points)
            {
                Vector3 p = point;
                var hits = Physics.RaycastAll(point + Vector3.up*.65f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
                var ground = hits.FirstOrDefault(h => !h.transform.IsChildOf(cc.transform));
                if (ground.collider) p.y = ground.point.y;
                Vector3 center = p + Vector3.up*(height*.5f+.03f);
                Vector3 a=center+Vector3.down*(height*.5f-radius), b=center+Vector3.up*(height*.5f-radius);
                var overlaps=Physics.OverlapCapsule(a,b,Mathf.Max(.01f,radius-.025f),~0,QueryTriggerInteraction.Ignore);
                Lines.Add($"POINT|{name}|position={point}|ground={ground.collider?.name}|groundPath={(ground.collider?PathOf(ground.transform):"none")}|normal={(ground.collider?ground.normal:Vector3.zero)}|checkCapsule={Physics.CheckCapsule(a,b,radius-.025f,~0,QueryTriggerInteraction.Ignore)}|overlapCount={overlaps.Length}");
                foreach(var hit in hits) Lines.Add("GROUNDHIT|"+name+"|"+(hit.collider?ColliderRecord(hit.collider,ct):"null"));
                foreach(var c in overlaps) Lines.Add("OVERLAP|"+name+"|"+ColliderRecord(c,ct));
                var panel = Physics.OverlapBox(ct.TransformPoint(-1.33f,.82f,.15f),new Vector3(.57f,.68f,.85f),ct.rotation,~0,QueryTriggerInteraction.Ignore);
                Lines.Add("DOOR_SWEEP|"+name+"|"+string.Join(";",panel.Select(c=>PathOf(c.transform)+" ["+c.GetType().Name+"]")));
            }
            var json = new { scene=car.scene.path, vehicle=PathOf(ct), colliderCount=colliders.Length,
                colliders=colliders.Select(c=>new {name=c.name,path=PathOf(c.transform),type=c.GetType().Name,boundsCenter=c.bounds.center.ToString("F4"),boundsSize=c.bounds.size.ToString("F4"),layer=c.gameObject.layer,layerName=LayerMask.LayerToName(c.gameObject.layer),isTrigger=c.isTrigger,enabled=c.enabled,classification=Classify(c,ct)}).ToArray(),
                character=new {path=PathOf(cc.transform),height=cc.height,radius=cc.radius,center=cc.center.ToString("F4"),skinWidth=cc.skinWidth,slopeLimit=cc.slopeLimit,stepOffset=cc.stepOffset,enabled=cc.enabled,position=cc.transform.position.ToString("F4"),scale=cc.transform.lossyScale.ToString("F4"),capsuleBottom=bottom.ToString("F4"),capsuleTop=top.ToString("F4"),worldRadius=radius},
                points=points.Select(x=>new {name=x.Item1,position=x.Item2.ToString("F4"),overlaps=Physics.OverlapCapsule(x.Item2+Vector3.up*.03f,x.Item2+Vector3.up*(height-radius),radius-.025f,~0,QueryTriggerInteraction.Ignore).Select(c=>new {path=PathOf(c.transform),type=c.GetType().Name,classification=Classify(c,ct)}).ToArray()}).ToArray()};
            File.WriteAllText(Root+"/Inventario-Colliders-Polo.json",JsonUtility.ToJson(new Wrapper(json),true));
        }
        else Lines.Add("CHARACTER|CharacterController ativo não encontrado.");
        Directory.CreateDirectory(Root);
        File.WriteAllLines(Root+"/Relatorio-Desembarque-Runtime.txt",Lines);
        File.WriteAllLines(Root+"/Relatorio-Personagem-Runtime.txt",Lines.Where(x=>x.StartsWith("ARTIGO33")||x.StartsWith("UTC")||x.StartsWith("PlayMode")||x.StartsWith("LOADED_SCENE")||x.StartsWith("LOCAL_PLAYER")||x.StartsWith("PLAYER_COMPONENTS")||x.StartsWith("CHARACTER")||x.StartsWith("Vehicle=")||x.StartsWith("VehicleComponents")));
        File.WriteAllLines(Root+"/Inventario-Colliders-Runtime.json", Lines.Where(x=>x.StartsWith("COLLIDER|")||x.StartsWith("OVERLAP|")||x.StartsWith("GROUNDHIT|")||x.StartsWith("POINT|")||x.StartsWith("DOOR_SWEEP|")).Select(x=>"{ \"record\": \""+x.Replace("\\","\\\\").Replace("\"","\\\"")+"\" },"));
        SceneView.RepaintAll();
        Debug.Log($"Polo runtime audit complete. colliders={colliders.Length}; report={Root}/Relatorio-Colliders-Polo.txt");
    }
    [Serializable] sealed class Wrapper { public object ignored; public Wrapper(object x) { ignored=x; } }
    static void Draw(SceneView view)
    {
        var car=GameObject.Find("Polo2024"); if(!car)return;
        Handles.zTest=UnityEngine.Rendering.CompareFunction.LessEqual;
        foreach(var c in car.GetComponentsInChildren<Collider>(true))
        {
            var b=c.bounds; Handles.color=new Color(1,.5f,0,.12f); Handles.DrawWireCube(b.center,b.size);
        }
        var exit=car.transform.Find("DriverExitPoint");if(!exit)return;
        foreach(var (p,color) in new[]{(exit.position,Color.green),(car.transform.TransformPoint(-1.72f,0,-.62f),Color.yellow),(car.transform.TransformPoint(-1.82f,0,-.12f),Color.cyan),(car.transform.TransformPoint(-1.72f,0,.42f),Color.magenta)})
        {Handles.color=color;Handles.SphereHandleCap(0,p,Quaternion.identity,.18f,EventType.Repaint);}
    }
}
