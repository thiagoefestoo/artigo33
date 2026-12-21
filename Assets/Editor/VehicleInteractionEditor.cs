using Artigo33;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(VehicleInteraction))]
public sealed class VehicleInteractionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var bank = (VehicleInteraction)target;
        EditorGUILayout.LabelField(bank.Label, EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            SelectPoint("Entrada", bank.entry);
            SelectPoint("Banco", bank.seat);
            SelectPoint("Saída", bank.exit);
        }
        DrawDefaultInspector();
        var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(bank.gameObject);
        if (string.IsNullOrEmpty(path) || !bank.entry || !bank.seat || !bank.exit) return;
        if (!GUILayout.Button("Salvar pontos deste banco no prefab")) return;

        using var scope = new PrefabUtility.EditPrefabContentsScope(path);
        foreach (var destination in scope.prefabContentsRoot.GetComponents<VehicleInteraction>())
        {
            if (destination.seatId != bank.seatId) continue;
            Copy(bank.entry, destination.entry);
            Copy(bank.seat, destination.seat);
            Copy(bank.exit, destination.exit);
            return;
        }
        Debug.LogWarning("Banco ausente no prefab de origem.", bank);
    }

    static void Copy(Transform point, Transform destination) =>
        destination.SetLocalPositionAndRotation(point.localPosition, point.localRotation);

    static void SelectPoint(string label, Transform point)
    {
        if (!GUILayout.Button(label) || !point) return;
        Selection.activeTransform = point;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    void OnSceneGUI()
    {
        var bank = (VehicleInteraction)target;
        Draw(bank.entry, "Entrada", Color.green);
        Draw(bank.seat, bank.Label, Color.cyan);
        Draw(bank.exit, "Saída", Color.yellow);
    }

    static void Draw(Transform point, string label, Color color)
    {
        if (!point) return;
        using var scope = new Handles.DrawingScope(color);
        float size = HandleUtility.GetHandleSize(point.position) * .06f;
        Handles.Label(point.position + Vector3.up * size, label);
        Handles.DrawLine(point.position, point.position + point.forward * size * 3);
        if (Handles.Button(point.position, point.rotation, size, size, Handles.SphereHandleCap))
            Selection.activeTransform = point;
    }
}
