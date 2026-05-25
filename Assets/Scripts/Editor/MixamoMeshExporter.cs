using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class MixamoMeshExporter
{
    const string StudentGlbPath = "Assets/Characters/Student/studentpr.glb";
    const string ExportFolder = "Assets/Animations/Mixamo/Upload";
    const string ExportFileName = "student_mesh_for_mixamo.obj";

    [MenuItem("Tools/School Explorer/Export Student Mesh For Mixamo")]
    public static void ExportFromMenu()
    {
        if (TryExport(out var path, out var message))
        {
            EditorUtility.DisplayDialog(
                "Mixamo Export Ready",
                message + "\n\nUpload this file to mixamo.com:\n" + path,
                "OK");
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            EditorUtility.DisplayDialog("Mixamo Export Failed", message, "OK");
        }
    }

    public static void ExportBatch()
    {
        TryExport(out _, out _);
        EditorApplication.Exit(0);
    }

    public static bool TryExport(out string exportPath, out string message)
    {
        exportPath = Path.Combine(ExportFolder, ExportFileName).Replace('\\', '/');
        Directory.CreateDirectory(ExportFolder);

        var source = AssetDatabase.LoadAssetAtPath<GameObject>(StudentGlbPath);
        if (source == null)
        {
            message = "Could not find " + StudentGlbPath;
            return false;
        }

        var instance = Object.Instantiate(source);
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        try
        {
            var skinnedRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinnedRenderers.Length == 0)
            {
                message = "No SkinnedMeshRenderer found on student model.";
                return false;
            }

            var combines = new CombineInstance[skinnedRenderers.Length];
            for (var i = 0; i < skinnedRenderers.Length; i++)
            {
                var renderer = skinnedRenderers[i];
                var bakedMesh = new Mesh();
                renderer.BakeMesh(bakedMesh, true);

                combines[i] = new CombineInstance
                {
                    mesh = bakedMesh,
                    transform = renderer.localToWorldMatrix
                };
            }

            var combinedMesh = new Mesh { name = "StudentMixamoExport" };
            combinedMesh.CombineMeshes(combines, true, true);
            combinedMesh.RecalculateNormals();
            combinedMesh.RecalculateBounds();

            var fullPath = Path.GetFullPath(exportPath);
            WriteObj(fullPath, combinedMesh);

            AssetDatabase.Refresh();
            message =
                "Exported mesh-only OBJ (no skeleton).\n" +
                "Mixamo Auto-Rigger requires a file WITHOUT bones.\n" +
                "student.fbx failed because it already has a Blender skeleton.";
            return true;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    static void WriteObj(string path, Mesh mesh)
    {
        var vertices = mesh.vertices;
        var uvs = mesh.uv;
        var triangles = mesh.triangles;
        var sb = new StringBuilder();
        sb.AppendLine("# Student mesh for Mixamo Auto-Rigger");
        sb.AppendLine("# Exported from Hackelite-example — no skeleton");

        for (var i = 0; i < vertices.Length; i++)
        {
            var v = vertices[i];
            sb.AppendLine($"v {v.x:F6} {v.y:F6} {v.z:F6}");
        }

        if (uvs != null && uvs.Length == vertices.Length)
        {
            for (var i = 0; i < uvs.Length; i++)
            {
                sb.AppendLine($"vt {uvs[i].x:F6} {uvs[i].y:F6}");
            }
        }

        for (var i = 0; i < triangles.Length; i += 3)
        {
            var a = triangles[i] + 1;
            var b = triangles[i + 1] + 1;
            var c = triangles[i + 2] + 1;
            if (uvs != null && uvs.Length == vertices.Length)
            {
                sb.AppendLine($"f {a}/{a} {b}/{b} {c}/{c}");
            }
            else
            {
                sb.AppendLine($"f {a} {b} {c}");
            }
        }

        File.WriteAllText(path, sb.ToString());
    }
}
