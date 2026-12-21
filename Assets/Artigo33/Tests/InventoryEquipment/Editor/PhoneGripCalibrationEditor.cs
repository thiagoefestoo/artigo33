using UnityEditor;
using UnityEngine;
using Artigo33.Tests.InventoryEquipment;

[CustomEditor(typeof(PhoneInventoryTest))]
public sealed class PhoneGripCalibrationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var phone = (PhoneInventoryTest)target;
        if (Application.isPlaying && phone.Ready && phone.IsOpen)
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "phoneGripOffset", "phoneGripEuler", "pose");
            serializedObject.ApplyModifiedProperties();
        }
        else DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Smartphone Grip Editor - V3", EditorStyles.boldLabel);
        if (!Application.isPlaying || !phone.Ready || !phone.IsOpen)
        {
            EditorGUILayout.HelpBox("Entre no jogo, abra o celular com I e selecione Personagem.", MessageType.Info);
            return;
        }
        serializedObject.Update();
        var pos = serializedObject.FindProperty("phoneGripOffset");
        var rot = serializedObject.FindProperty("phoneGripEuler");
        EditorGUILayout.HelpBox("Ajuste na aba Scene. X: lateral, Y para cima, Z positivo em direção à palma. Salve antes de sair do Play Mode.", MessageType.Info);
        pos.vector3Value = DrawAxes("Posição (metros)", pos.vector3Value, 0.15f, 0.001f);
        rot.vector3Value = DrawAxes("Rotação (graus)", rot.vector3Value, 180f, 1f);
        var pose = serializedObject.FindProperty("pose");
        void Field(string key,string label) =>
            EditorGUILayout.PropertyField(pose.FindPropertyRelative(key),new GUIContent(label));
        Field("wristTilt","Inclinação do punho (°)");
        Field("ik","Intensidade do IK");
        Field("smoothing","Suavização (s)");
        EditorGUILayout.LabelField("Curvatura dos dedos",EditorStyles.boldLabel);
        Field("thumb","Polegar");
        Field("index","Indicador");
        Field("middle","Médio");
        Field("ring","Anelar");
        Field("little","Mínimo");
        var offset = pose.FindPropertyRelative("thumbOffset");
        offset.vector3Value = DrawAxes("Posição do polegar (m)",offset.vector3Value,.018f,.001f);
        DrawThumb(0, "manualProximal", "proximalEuler");
        DrawThumb(1, "manualIntermediate", "intermediateEuler");
        DrawThumb(2, "manualThumb", "thumbLocalEuler");
        void DrawThumb(int index, string toggle, string rotation)
        {
            var thumb = phone.LeftThumbBone(index);
            if (!thumb) return;
            var manual = pose.FindPropertyRelative(toggle);
            var angles = pose.FindPropertyRelative(rotation);
            EditorGUI.BeginChangeCheck();
            var xyz = EditorGUILayout.Vector3Field(thumb.name + " · Rotação local (°)",
                manual.boolValue ? angles.vector3Value : thumb.localEulerAngles);
            if (EditorGUI.EndChangeCheck())
            {
                angles.vector3Value = xyz;
                manual.boolValue = true;
            }
            if (manual.boolValue && GUILayout.Button("Restaurar rotação automática"))
                manual.boolValue = false;
            if (GUILayout.Button("Selecionar " + thumb.name))
            {
                serializedObject.ApplyModifiedProperties();
                Selection.activeGameObject = thumb.gameObject;
                EditorGUIUtility.PingObject(thumb.gameObject);
                var scene = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
                scene.LookAt(thumb.position, scene.rotation, .07f);
                scene.Focus();
                GUIUtility.ExitGUI();
            }
        }
        Field("touch","Toque com a mão livre");
        Field("approachSpeed","Velocidade de aproximação");
        Field("holdSeconds","Duração do contato (s)");
        Field("returnSpeed","Velocidade de retorno");
        Field("clearance","Distância do vidro (m)");
        Field("touchIK","IK da mão direita");
        Field("easing","Suavização do toque");
        Field("sound","Som de toque");
        Field("volume","Volume do toque");
        EditorGUILayout.HelpBox("O toque visual usa a mão direita enquanto o equipamento está oculto.",MessageType.Info);
        serializedObject.ApplyModifiedProperties();
        if (GUILayout.Button("Salvar ajuste local"))
        {
            phone.SaveGripCalibration();
            Debug.Log("Smartphone: calibração salva neste computador.", phone);
        }
        if (GUILayout.Button("Salvar padrão do projeto (inclui builds)"))
        {
            phone.SaveProjectGrip();
            Debug.Log("Padrão salvo em Resources/InventoryEquipment/PhoneGrip.json.", phone);
        }
        if (GUILayout.Button("Restaurar padrão do projeto"))
        {
            phone.ResetGripCalibration();
            serializedObject.Update();
        }
        if (GUILayout.Button("Copiar valores para configuração definitiva"))
        {
            EditorGUIUtility.systemCopyBuffer = phone.GripJson();
        }
        Repaint();
    }

    static Vector3 DrawAxes(string title, Vector3 value, float range, float step)
    {
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        for (int i = 0; i < 3; i++)
        {
            EditorGUILayout.BeginHorizontal();
            value[i] = EditorGUILayout.Slider("XYZ"[i].ToString(), value[i], -range, range);
            if (GUILayout.Button("-", GUILayout.Width(25))) value[i] -= step;
            if (GUILayout.Button("+", GUILayout.Width(25))) value[i] += step;
            value[i] = Mathf.Clamp(value[i], -range, range);
            EditorGUILayout.EndHorizontal();
        }
        return value;
    }
}
