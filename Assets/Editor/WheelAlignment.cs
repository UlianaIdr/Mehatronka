using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;

internal static class WheelAlignment
{
    const string Path = "Assets/Prefabs/SteeringWheelAligned.asset";
    [MenuItem("Tools/Mehatronka/Align steering wheel")]
    static void Align()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var car = Object.FindObjectsByType<CarInteriorAnimation>(FindObjectsSortMode.None)
            .Single(c => c.gameObject.scene.path == "Assets/Scenes/RaceScene.unity");
        var so = new SerializedObject(car);
        var wheel = (Transform)so.FindProperty("steeringWheel").objectReferenceValue;
        var source = PrefabUtility.GetCorrespondingObjectFromSource(wheel);
        var filter = wheel.GetComponent<MeshFilter>();
        var original = source.GetComponent<MeshFilter>().sharedMesh;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
        if (filter.sharedMesh != original && filter.sharedMesh != mesh) return;

        // Apex_LHD_v4: shaft normal in the original mesh coordinate system.
        var axis = new Vector3(0, .84235672f, .53892036f).normalized;
        var basis = Quaternion.FromToRotation(Vector3.forward, axis);
        var inv = Quaternion.Inverse(basis);
        var rest = source.localRotation * basis;
        var vertices = original.vertices;
        var aligned = vertices.Select(v => inv * v).ToArray();
        float maxError = 0;
        for (int i=0; i<vertices.Length; i++)
            maxError = Mathf.Max(maxError, Vector3.Distance(rest * aligned[i], source.localRotation * vertices[i]));
        var rim = aligned.Where(v => v.magnitude > .13f).ToArray();
        float depth = rim.Max(v=>v.z)-rim.Min(v=>v.z);
        Debug.Log($"WHEELTEST depth={depth:F6} error={maxError:F8} rest={rest.eulerAngles} source={original.name}");
        if (depth > .06f || maxError > .00001f) return;
        if (!mesh)
        {
            mesh = Object.Instantiate(original);
            mesh.name = "SteeringWheelAligned";
            mesh.vertices = aligned;
            mesh.normals = original.normals.Select(n => inv * n).ToArray();
            mesh.tangents = original.tangents.Select(t => {
                Vector3 v = inv * new Vector3(t.x,t.y,t.z);
                return new Vector4(v.x,v.y,v.z,t.w);
            }).ToArray();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Path);
        }

        Undo.RecordObjects(new Object[]{filter,wheel,car}, "Align steering wheel");
        filter.sharedMesh = mesh;
        wheel.localRotation = rest;
        so.FindProperty("steeringAxis").vector3Value = Vector3.forward;
        so.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        PrefabUtility.RecordPrefabInstancePropertyModifications(wheel);
        EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
        var center = wheel.position;
        var shaft = wheel.forward;
        float drift = 0;
        foreach(float angle in new float[]{-450,-180,-90,0,90,180,450})
        {
            var matrix = wheel.parent.localToWorldMatrix * Matrix4x4.TRS(wheel.localPosition,
                rest * Quaternion.AngleAxis(angle,Vector3.forward),wheel.localScale);
            foreach(var v in mesh.vertices)
                drift = Mathf.Max(drift,Mathf.Abs(Vector3.Dot(shaft,matrix.MultiplyPoint3x4(v)-wheel.TransformPoint(v))));
        }
        Debug.Log($"WHEELRESULT drift={drift:F8} center={center} shaft={car.transform.InverseTransformDirection(shaft)}");
    }

}
