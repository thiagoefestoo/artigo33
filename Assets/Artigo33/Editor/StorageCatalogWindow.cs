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
    public sealed class StorageCatalogWindow : EditorWindow
    {
        const string Folder="Assets/Artigo33/Resources/Economy/Storages";
        StorageDefinition selected;
        string search="",newCode="qa.personal.deposit",status="Configuração local QA; nenhuma credencial é armazenada nos assets.";
        Vector2 scroll;
        [MenuItem("ARTIGO33/Economia/Catálogo de Armazenamentos")]
        static void Open(){var window=GetWindow<StorageCatalogWindow>("Armazenamentos ARTIGO33");window.minSize=new Vector2(720,450);window.Show();}

        void OnGUI()
        {
            EditorGUILayout.LabelField("Catálogo central de armazenamentos",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Somente códigos qa.* são exportados. Sincronizar usa Backend/.env.qa e valida o endpoint QA fixo; não há ação de produção.",MessageType.Info);
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
                if(GUILayout.Button("Validar",EditorStyles.toolbarButton,GUILayout.Width(65))) ValidateAll();
                if(GUILayout.Button("Exportar",EditorStyles.toolbarButton,GUILayout.Width(70))) Export();
                if(GUILayout.Button("Sincronizar QA…",EditorStyles.toolbarButton,GUILayout.Width(105))) SyncQa();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Max(220,position.width*.32f))))
                {
                    newCode=EditorGUILayout.TextField("Novo código QA",newCode);
                    if(GUILayout.Button("Criar ponto")) Create();
                    scroll=EditorGUILayout.BeginScrollView(scroll);
                    foreach(var asset in Assets().Where(a=>string.IsNullOrWhiteSpace(search)||a.code.Contains(search,StringComparison.OrdinalIgnoreCase)||a.displayName.Contains(search,StringComparison.OrdinalIgnoreCase)))
                        if(GUILayout.Toggle(selected==asset,$"{asset.code} · {asset.displayName}","Button")) selected=asset;
                    EditorGUILayout.EndScrollView();
                }
                if(selected)
                {
                    var editor=Editor.CreateEditor(selected);editor.OnInspectorGUI();DestroyImmediate(editor);
                    EditorGUILayout.HelpBox(ValidateOne(selected),MessageType.None);
                }
                else EditorGUILayout.HelpBox("Selecione ou crie um ponto de armazenamento.",MessageType.None);
            }
            if(!string.IsNullOrWhiteSpace(status)) EditorGUILayout.HelpBox(status,MessageType.None);
        }

        static StorageDefinition[] Assets()=>AssetDatabase.FindAssets("t:StorageDefinition",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<StorageDefinition>).Where(x=>x).ToArray();
        void Create()
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(newCode??"","^qa\\.[a-z0-9._-]{2,60}$")||Assets().Any(a=>a.code==newCode)){status="Use um código qa.* único.";return;}
            if(!AssetDatabase.IsValidFolder("Assets/Artigo33/Resources/Economy"))AssetDatabase.CreateFolder("Assets/Artigo33/Resources","Economy");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Artigo33/Resources/Economy","Storages");
            selected=CreateInstance<StorageDefinition>();selected.code=newCode;selected.displayName="Novo depósito QA";
            AssetDatabase.CreateAsset(selected,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+newCode.Replace('.','_')+".asset"));
            AssetDatabase.SaveAssets();status="Ponto criado localmente; nenhum banco foi alterado.";
        }
        string ValidateOne(StorageDefinition value)
        {
            if(!value||!System.Text.RegularExpressions.Regex.IsMatch(value.code??"","^qa\\.[a-z0-9._-]{2,60}$"))return "Código inválido: use qa.*.";
            if(string.IsNullOrWhiteSpace(value.displayName)||value.displayName.Length>96)return "Nome obrigatório (até 96 caracteres).";
            if(value.type!="PERSONAL"||value.interactionRadius<1||value.interactionRadius>12||value.capacitySlots<1||value.capacitySlots>500||value.capacityWeightGrams<0||Mathf.Abs(value.interactionPoint.x)>60||Mathf.Abs(value.interactionPoint.z)>60)return "Tipo, localização, alcance ou capacidade inválidos.";
            return value.qaOnly?"Definição válida e exclusiva de QA.":"Bloqueado: marque como QA-only.";
        }
        void ValidateAll(){var all=Assets();var errors=all.Select(ValidateOne).Where(e=>e!="Definição válida e exclusiva de QA.").ToArray();status=errors.Length==0?$"Validação concluída: {all.Length} ponto(s).":string.Join("\n",errors);}
        void Export()
        {
            var all=Assets();ValidateAll();if(all.Any(a=>!a.qaOnly||ValidateOne(a)!="Definição válida e exclusiva de QA."))return;
            string root=Directory.GetParent(Application.dataPath).FullName,path=Path.Combine(root,"Backend/storage-catalog-qa/catalog.json");
            File.WriteAllText(path,JsonUtility.ToJson(new Catalog{schemaVersion=1,environment="qa-urban-profile",storages=all.Where(a=>a.active).Select(a=>new Entry{code=a.code,name=a.displayName,type=a.type,position=new Position{x=a.interactionPoint.x,y=a.interactionPoint.y,z=a.interactionPoint.z},interactionRadius=a.interactionRadius,capacitySlots=a.capacitySlots,capacityWeightGrams=a.capacityWeightGrams,active=a.active,metadata=new Metadata{qaOnly=true}}).ToArray()},true),new UTF8Encoding(false));
            status=$"Exportados {all.Length} ponto(s) para o catálogo QA local.";
        }
        void SyncQa()
        {
            if(!EditorUtility.DisplayDialog("Sincronizar QA","O script valida Backend/.env.qa e aceita somente o endpoint QA fixo. Continuar?","Sincronizar","Cancelar"))return;
            Export();if(!status.StartsWith("Exportados"))return;
            string root=Directory.GetParent(Application.dataPath).FullName;
            try{using var process=new Process();process.StartInfo=new ProcessStartInfo("npm.cmd","--prefix Backend run storage:sync:qa"){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};process.Start();string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();status=process.ExitCode==0?output.Trim():"Sincronização QA falhou ("+process.ExitCode+"). "+error.Trim();}
            catch(Exception ex){status="Falha ao iniciar sincronização QA: "+ex.GetType().Name;}
        }
        [Serializable]sealed class Catalog{public int schemaVersion;public string environment;public Entry[] storages;}
        [Serializable]sealed class Entry{public string code,name,type;public Position position;public float interactionRadius;public int capacitySlots,capacityWeightGrams;public bool active;public Metadata metadata;}
        [Serializable]sealed class Position{public float x,y,z;}
        [Serializable]sealed class Metadata{public bool qaOnly=true;}
    }
}
#endif
