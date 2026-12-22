using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// 연결 타일(이음매 마감) 다시 깔기. 메뉴 Dokdo > 연결 타일 다시 깔기
// Tools/Seams/연결타일_배치.json 과 Assets/Art/Terrain/Seams/연결타일_마감.png 를 읽어
// 타일을 잘라 만들고 Grid/연결_마감 타일맵에 깝니다. (만드는 방법: Tools/Seams/README.md)
public static class SeamTilesPlacer
{
    const string AtlasPath = "Assets/Art/Terrain/Seams/연결타일_마감.png";
    const string TileDir = "Assets/Art/Terrain/Seams/Tiles";

    [MenuItem("Dokdo/연결 타일 다시 깔기")]
    public static void Place()
    {
        var root = System.IO.Path.GetDirectoryName(Application.dataPath);
        var json = System.IO.File.ReadAllText(root + "/Tools/Seams/연결타일_배치.json");
        int cols = int.Parse(Regex.Match(json, "\"cols\": (\\d+)").Groups[1].Value);
        int rows = int.Parse(Regex.Match(json, "\"rows\": (\\d+)").Groups[1].Value);
        var cm = Regex.Match(json, "\"cell\": (\\d+)");
        int stride = cm.Success ? int.Parse(cm.Groups[1].Value) : 32;
        int pad = (stride - 32) / 2;
        var cells = new List<int[]>(); int maxIdx = 0;
        foreach (Match m in Regex.Matches(json, "\\[(-?\\d+), (-?\\d+), (\\d+)\\]"))
        {
            var a = new[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value) };
            cells.Add(a); maxIdx = Mathf.Max(maxIdx, a[2]);
        }
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 32; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = 8192; ti.npotScale = TextureImporterNPOTScale.None;
        var ps = ti.GetDefaultPlatformTextureSettings(); ps.maxTextureSize = 8192; ps.format = TextureImporterFormat.RGBA32; ti.SetPlatformTextureSettings(ps);
        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories(); factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(ti); dp.InitSpriteEditorDataProvider();
        var byName = new Dictionary<string, SpriteRect>();
        foreach (var s in dp.GetSpriteRects()) byName[s.name] = s;
        var list = new List<SpriteRect>();
        for (int i = 0; i <= maxIdx; i++)
        {
            int r = i / cols, c = i % cols; string nm = "연결_" + i;
            SpriteRect sr;
            if (!byName.TryGetValue(nm, out sr)) { sr = new SpriteRect { name = nm, spriteID = GUID.Generate() }; }
            sr.rect = new Rect(c * stride + pad, (rows - 1 - r) * stride + pad, 32, 32);
            sr.alignment = SpriteAlignment.Center; sr.pivot = new Vector2(0.5f, 0.5f);
            list.Add(sr);
        }
        dp.SetSpriteRects(list.ToArray()); dp.Apply(); ti.SaveAndReimport();
        var sprites = new Dictionary<string, Sprite>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AtlasPath)) { var s = o as Sprite; if (s != null) sprites[s.name] = s; }
        if (!AssetDatabase.IsValidFolder(TileDir)) AssetDatabase.CreateFolder("Assets/Art/Terrain/Seams", "Tiles");
        var tiles = new Tile[maxIdx + 1];
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i <= maxIdx; i++)
            {
                string tp = TileDir + "/연결_" + i + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<Tile>(tp);
                if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, tp); }
                t.sprite = sprites["연결_" + i]; t.colliderType = Tile.ColliderType.None; EditorUtility.SetDirty(t);
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        for (int i = 0; i <= maxIdx; i++) tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(TileDir + "/연결_" + i + ".asset");
        var go = GameObject.Find("Grid/연결_마감");
        if (go == null) { Debug.LogError("[연결 타일] Grid/연결_마감 타일맵이 없어요."); return; }
        var tm = go.GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(tm, "연결 타일 다시 깔기");
        tm.ClearAllTiles();
        foreach (var a in cells) tm.SetTile(new Vector3Int(a[0], a[1], 0), tiles[a[2]]);
        tm.RefreshAllTiles();
        go.GetComponent<TilemapRenderer>().enabled = true;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[연결 타일] " + cells.Count + "칸에 타일 " + (maxIdx + 1) + "개를 깔았어요.");
    }
}
