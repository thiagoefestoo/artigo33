#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Artigo33.Economy;
using UnityEditor;
using UnityEngine;

namespace Artigo33.EditorTools
{
    public sealed class StoreCatalogWindow : EditorWindow
    {
        const string Folder="Assets/Artigo33/Resources/Economy/Stores";
        StoreDefinition selected;
        Vector2 listScroll,inspectorScroll;
        string search="",newCode="";
        string status="Definições locais. A sincronização é somente QA e protegida por destino fixo.";
        [MenuItem("ARTIGO33/Economia/Catálogo de Estabelecimentos")]
        static void Open() { var window=GetWindow<StoreCatalogWindow>("Estabelecimentos ARTIGO33"); window.minSize=new Vector2(760,480); window.Show(); }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Catálogo central de estabelecimentos",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Valores usam reais inteiros conforme Character.money/Transaction.amount. Exportar apenas prepara o JSON. Sincronizar chama o script com destino fixo QA. Nenhuma credencial fica nos assets.",MessageType.Info);
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
                if(GUILayout.Button("Validar",EditorStyles.toolbarButton,GUILayout.Width(66))) ValidateAll();
                if(GUILayout.Button("Exportar",EditorStyles.toolbarButton,GUILayout.Width(72))) Export();
                if(GUILayout.Button("Sincronizar QA…",EditorStyles.toolbarButton,GUILayout.Width(105))) SyncQa();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Max(230,position.width*.32f))))
                {
                    newCode=EditorGUILayout.TextField("Novo código",newCode);
                    if(GUILayout.Button("Criar estabelecimento")) Create();
                    listScroll=EditorGUILayout.BeginScrollView(listScroll);
                    foreach(var store in Stores().Where(s=>string.IsNullOrWhiteSpace(search)||s.code.Contains(search,StringComparison.OrdinalIgnoreCase)||s.displayName.Contains(search,StringComparison.OrdinalIgnoreCase)||s.category.Contains(search,StringComparison.OrdinalIgnoreCase)))
                        if(GUILayout.Toggle(selected==store,$"{store.code} · {store.displayName}","Button")) selected=store;
                    EditorGUILayout.EndScrollView();
                }
                inspectorScroll=EditorGUILayout.BeginScrollView(inspectorScroll);
                if(selected)
                {
                    var editor=Editor.CreateEditor(selected);
                    editor.OnInspectorGUI();
                    DestroyImmediate(editor);
                    if(GUILayout.Button("Validar estabelecimento")) ValidateOne(selected);
                }
                else EditorGUILayout.HelpBox("Selecione ou crie um estabelecimento.",MessageType.None);
                EditorGUILayout.EndScrollView();
            }
            if(!string.IsNullOrWhiteSpace(status)) EditorGUILayout.HelpBox(status,MessageType.None);
        }

        static StoreDefinition[] Stores()=>AssetDatabase.FindAssets("t:StoreDefinition",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<StoreDefinition>).Where(x=>x).ToArray();
        void Create()
        {
            if(string.IsNullOrWhiteSpace(newCode)||!System.Text.RegularExpressions.Regex.IsMatch(newCode,"^qa\\.[a-z0-9._-]{2,60}$")) { status="Use código qa.*; nenhuma definição de produção pode ser criada por esta janela."; return; }
            if(!AssetDatabase.IsValidFolder("Assets/Artigo33/Resources/Economy")) AssetDatabase.CreateFolder("Assets/Artigo33/Resources","Economy");
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Artigo33/Resources/Economy","Stores");
            var asset=CreateInstance<StoreDefinition>(); asset.code=newCode; asset.displayName="Novo estabelecimento QA"; asset.qaOnly=true;
            string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+newCode.Replace('.','_')+".asset");
            AssetDatabase.CreateAsset(asset,path); AssetDatabase.SaveAssets(); selected=asset; newCode=""; status="Criado localmente; nenhum banco foi alterado.";
        }
        void ValidateAll()
        {
            var all=Stores(); var errors=all.GroupBy(x=>x.code,StringComparer.Ordinal).Where(g=>string.IsNullOrWhiteSpace(g.Key)||g.Count()>1).Select(g=>"Código vazio/duplicado: "+g.Key).ToList();
            foreach(var store in all) errors.AddRange(ValidateOne(store,false));
            status=errors.Count==0?$"Validação concluída: {all.Length} estabelecimento(s).":string.Join("\n",errors.Take(20));
        }
        string[] ValidateOne(StoreDefinition store,bool show=true)
        {
            var errors=new System.Collections.Generic.List<string>();
            if(!System.Text.RegularExpressions.Regex.IsMatch(store.code??"","^qa\\.[a-z0-9._-]{2,60}$")) errors.Add(store.code+": código inválido ou não QA.");
            if(string.IsNullOrWhiteSpace(store.displayName)||store.displayName.Length>96) errors.Add(store.code+": nome obrigatório.");
            if(store.interactionRadius<1||store.interactionRadius>12||Mathf.Abs(store.interactionPoint.x)>60||Mathf.Abs(store.interactionPoint.z)>60) errors.Add(store.code+": ponto/alcance fora dos limites do mapa.");
            foreach(var group in store.products.GroupBy(x=>x.itemCode,StringComparer.Ordinal)) if(string.IsNullOrWhiteSpace(group.Key)||group.Count()>1) errors.Add(store.code+": item vazio/duplicado "+group.Key);
            foreach(var p in store.products)
            {
                if(!System.Text.RegularExpressions.Regex.IsMatch(p.itemCode??"","^[a-z0-9][a-z0-9._-]{0,95}$")) errors.Add(store.code+": código de item inválido.");
                if(p.item&&p.item.Code!=p.itemCode) errors.Add(store.code+": referência ItemDefinition diverge do código "+p.itemCode);
                if(p.buyPriceReais<1||p.sellPriceReais<1||p.stock<0||p.maxBuyQuantity<1||p.maxSellQuantity<1) errors.Add(store.code+": preço/estoque/limite inválido.");
                if(!p.arbitrageApproved&&p.sellPriceReais>p.buyPriceReais) errors.Add(store.code+": venda acima da compra exige arbitrageApproved explícito.");
            }
            if(show) status=errors.Count==0?"Estabelecimento válido: "+store.code:string.Join("\n",errors);
            return errors.ToArray();
        }
        void Export()
        {
            ValidateAll(); if(status.Contains("inválido")||status.Contains("duplicado")||status.Contains("diverge")) return;
            var stores=Stores().Where(x=>x.active).Select(s=>new StoreJson{code=s.code,name=s.displayName,description=s.description,category=s.category,
                position=new PositionJson{x=s.interactionPoint.x,y=s.interactionPoint.y,z=s.interactionPoint.z},interactionRadius=s.interactionRadius,active=s.active,
                metadata=new MetaJson{qaOnly=s.qaOnly},products=s.products.Select(p=>new ProductJson{itemCode=p.itemCode,buyPriceReais=p.buyPriceReais,sellPriceReais=p.sellPriceReais,stock=p.stock,maxBuyQuantity=p.maxBuyQuantity,maxSellQuantity=p.maxSellQuantity}).ToArray()}).ToArray();
            string root=Directory.GetParent(Application.dataPath).FullName,path=Path.Combine(root,"Backend/store-catalog-qa/catalog.json");
            if(stores.Any(x=>!x.metadata.qaOnly)){status="Exportação bloqueada: todos os registros precisam ser QA-only.";return;}
            File.WriteAllText(path,JsonUtility.ToJson(new FileJson{schemaVersion=1,environment="qa-urban-profile",stores=stores},true),new UTF8Encoding(false));
            status=$"Exportados {stores.Length} estabelecimento(s) no pacote QA; nenhum servidor foi alterado.";
        }
        void SyncQa()
        {
            if(!EditorUtility.DisplayDialog("Sincronizar QA","Isto sincroniza somente via script que verifica .env.qa e destino Neon QA. Continuar?","Sincronizar","Cancelar")) return;
            Export(); if(status.StartsWith("Exportação bloqueada")||status.Contains("inválido")) return;
            string root=Directory.GetParent(Application.dataPath).FullName;
            try
            {
                using var process=new Process(); process.StartInfo=new ProcessStartInfo("npm.cmd","--prefix Backend run stores:sync:qa")
                {WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                process.Start(); string stdout=process.StandardOutput.ReadToEnd(),stderr=process.StandardError.ReadToEnd(); process.WaitForExit();
                status=process.ExitCode==0?stdout.Trim():"Sincronização QA falhou (código "+process.ExitCode+"). "+stderr.Trim();
            }
            catch(Exception error){status="Não foi possível executar sincronização QA: "+error.GetType().Name;}
        }
        [Serializable] class FileJson { public int schemaVersion; public string environment; public StoreJson[] stores; }
        [Serializable] class StoreJson { public string code,name,description,category; public PositionJson position; public float interactionRadius; public bool active; public MetaJson metadata; public ProductJson[] products; }
        [Serializable] class PositionJson { public float x,y,z; }
        [Serializable] class MetaJson { public bool qaOnly=true; }
        [Serializable] class ProductJson { public string itemCode; public int buyPriceReais,sellPriceReais,stock,maxBuyQuantity,maxSellQuantity; }
    }
}
#endif
