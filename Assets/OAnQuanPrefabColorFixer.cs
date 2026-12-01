using UnityEditor;
using UnityEngine;

public class OAnQuanPrefabColorFixer : EditorWindow
{
    [MenuItem("Tools/Ô Ăn Quan/Tô Màu Chuẩn Cho Prefab")]
    public static void ApplyExactColors()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null)
        {
            EditorUtility.DisplayDialog("Thiếu chọn", "Hãy chọn OAnQuan_BoardSet trên Hierarchy trước!", "OK");
            return;
        }

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");

        Material woodMat = GetOrCreateMat("Assets/Materials/Mat_BoardWood.mat", litShader, new Color(0.28f, 0.15f, 0.07f));
        Material danFloorMat = GetOrCreateMat("Assets/Materials/Mat_DanFloor.mat", litShader, new Color(0.86f, 0.78f, 0.62f));
        Material quanFloorMat = GetOrCreateMat("Assets/Materials/Mat_QuanFloor.mat", litShader, new Color(0.82f, 0.66f, 0.45f));
        Material danBorderMat = GetOrCreateMat("Assets/Materials/Mat_DanBorder.mat", litShader, new Color(0.45f, 0.27f, 0.12f));
        Material quanBorderMat = GetOrCreateMat("Assets/Materials/Mat_QuanBorder.mat", litShader, new Color(0.75f, 0.22f, 0.14f));
        Material danStoneMat = GetOrCreateMat("Assets/Materials/Mat_DanStone.mat", litShader, new Color(0.92f, 0.90f, 0.85f));
        Material quanStoneMat = GetOrCreateMat("Assets/Materials/Mat_QuanStone.mat", litShader, new Color(0.15f, 0.65f, 0.58f));

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            string n = r.gameObject.name;
            string parentName = r.transform.parent != null ? r.transform.parent.name : "";

            if (n == "BoardBase")
                r.sharedMaterial = woodMat;
            else if (n == "Floor" && parentName.Contains("Quan"))
                r.sharedMaterial = quanFloorMat;
            else if (n == "Floor")
                r.sharedMaterial = danFloorMat;
            else if (n == "Border" && parentName.Contains("Quan"))
                r.sharedMaterial = quanBorderMat;
            else if (n == "Border")
                r.sharedMaterial = danBorderMat;
            else if (n.StartsWith("QuanStone"))
                r.sharedMaterial = quanStoneMat;
            else if (n.StartsWith("DanStone"))
                r.sharedMaterial = danStoneMat;
        }

        EditorUtility.SetDirty(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã tô màu chuẩn cho toàn bộ Prefab Ô Ăn Quan!");
    }

    static Material GetOrCreateMat(string path, Shader shader, Color color)
    {
        string folder = System.IO.Path.GetDirectoryName(path);
        if (!AssetDatabase.IsValidFolder(folder))
        {
            System.IO.Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}