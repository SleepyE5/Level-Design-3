using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// Re-skins Level2_Mid with the sci-fi tileset without touching the layout: every Platform /
/// WallJumpBlock keeps its exact position, size and collider; its flat sprite is hidden and a
/// small Tilemap scaled to its exact bounds is autotiled on top. Edges are judged against all
/// blocks together, so overlapping blocks read as one mass. Also puts the pack's sky/city
/// backdrop behind the camera. Safe to re-run after editing the level: it rebuilds from scratch.
[InitializeOnLoad]
public static class SciFiLevel2Skin
{
    private const string ScenePath = "Assets/_Project/Levels/Level2_Mid/Level2_Mid.unity";
    private const string ArtFolder = "Assets/_Project/Art/Tiles/sci-fi_tileset/";
    private const string TileFolder = ArtFolder + "Tiles/";
    private const string RootName = "Tilemaps_SciFi";
    private const string BackdropName = "SciFi_Backdrop";
    private const string RunFlag = "Library/SciFiLevel2Skin.run";
    private const string PreviewFolder = "Temp/SciFiLevel2Skin/";

    private static readonly string[] SolidPrefabs =
    {
        "Assets/_Project/Prefabs/Level/Platform.prefab",
        "Assets/_Project/Prefabs/Level/WallJumpBlock.prefab",
    };

    // Sheet cells as (column, row from the top) of sci-fi_tileset.png.
    private static readonly Vector2Int[] Top = Cells(6, 4, 7, 4, 8, 4, 10, 4, 11, 4, 12, 4, 14, 4, 15, 4);
    private static readonly Vector2Int[] TopAccent = Cells(9, 4, 13, 4);
    private static readonly Vector2Int[] Bottom = Cells(4, 0, 5, 0, 6, 0, 7, 0, 10, 0, 11, 0, 12, 0, 15, 0);
    private static readonly Vector2Int[] BottomAccent = Cells(8, 0, 9, 0, 13, 0, 14, 0);
    private static readonly Vector2Int[] Left = Cells(10, 6, 0, 2);
    private static readonly Vector2Int[] Right = Cells(1, 2, 7, 6);
    private static readonly Vector2Int[] ThinMid = Cells(13, 10, 14, 10);
    private static readonly Vector2Int[] PillarMid = Cells(16, 7, 16, 8);
    private static readonly Vector2Int[] Deco = Cells(13, 6, 13, 7, 14, 7, 14, 8, 13, 8);
    private static readonly Vector2Int OuterTL = new Vector2Int(11, 5), OuterTR = new Vector2Int(15, 5);
    private static readonly Vector2Int OuterBL = new Vector2Int(11, 9), OuterBR = new Vector2Int(15, 9);
    // Inner corners are named by the diagonal that is open air.
    private static readonly Vector2Int InnerTL = new Vector2Int(10, 8), InnerTR = new Vector2Int(7, 8);
    private static readonly Vector2Int InnerBL = new Vector2Int(10, 5), InnerBR = new Vector2Int(7, 5);
    private static readonly Vector2Int ThinLeft = new Vector2Int(11, 10), ThinRight = new Vector2Int(15, 10);
    private static readonly Vector2Int ThinAccent = new Vector2Int(12, 10);
    private static readonly Vector2Int PillarTop = new Vector2Int(16, 6), PillarBottom = new Vector2Int(16, 9);
    private static readonly Vector2Int Single = new Vector2Int(16, 10);
    private static readonly Vector2Int Fill = new Vector2Int(14, 6);

    static SciFiLevel2Skin()
    {
        // One-shot hook so the skin can be applied from outside the editor UI.
        if (!File.Exists(RunFlag)) return;
        File.Delete(RunFlag);
        EditorApplication.delayCall += () =>
        {
            // Mirror this run's console output to a file so it can be reviewed outside the editor.
            Directory.CreateDirectory(PreviewFolder);
            var log = new System.Text.StringBuilder();
            Application.LogCallback sink = (msg, stack, type) => log.AppendLine(type + ": " + msg + (type == LogType.Exception ? "\n" + stack : ""));
            Application.logMessageReceived += sink;
            try { Apply(); CapturePreviews(); ReportOverlaps(); }
            catch (System.Exception e) { log.AppendLine("EXCEPTION: " + e); }
            finally
            {
                Application.logMessageReceived -= sink;
                File.WriteAllText(PreviewFolder + "report.txt", log.ToString());
            }
        };
    }

    /// Camera and scene state after a run, for the report file.
    private static void ReportOverlaps()
    {
        Camera cam = Camera.main;
        Debug.Log("camera: " + (cam == null ? "none" : cam.name + " bg " + cam.backgroundColor + " flags " + cam.clearFlags
            + " backdrop " + (cam.transform.Find(BackdropName) != null)));
        Debug.Log("scene: " + EditorSceneManager.GetActiveScene().path + " dirty " + EditorSceneManager.GetActiveScene().isDirty);
    }

    [MenuItem("Tools/Level Design/Skin Level 2 with sci-fi Tiles")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[sci-fi skin] exit Play mode first.");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath);
        }

        List<Rect> blocks = CollectBlocks(scene);
        if (blocks.Count == 0)
        {
            Debug.LogError("[sci-fi skin] no Platform/WallJumpBlock instances found - nothing painted.");
            return;
        }
        int cells = Paint(blocks);
        if (cells < 0) return;
        BuildBackdrop();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(string.Format("[sci-fi skin] painted {0} blocks ({1} cells) into {2} and saved {3}.",
            blocks.Count, cells, RootName, scene.name));
    }

    /// World-space rect of every solid block. Only hides the old sprite; transforms, sizes and
    /// colliders are left exactly as they are.
    private static List<Rect> CollectBlocks(UnityEngine.SceneManagement.Scene scene)
    {
        var blocks = new List<Rect>();
        var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (SpriteRenderer sr in renderers)
        {
            GameObject go = sr.gameObject;
            if (go.scene != scene || PrefabUtility.GetNearestPrefabInstanceRoot(go) != go) continue;
            if (System.Array.IndexOf(SolidPrefabs, AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go))) < 0)
                continue;
            if (sr.transform.rotation != Quaternion.identity)
            {
                Debug.LogWarning("[sci-fi skin] skipped rotated block " + go.name, go);
                continue;
            }

            Vector3 s = sr.transform.lossyScale;
            Vector2 size = new Vector2(Mathf.Abs(sr.size.x * s.x), Mathf.Abs(sr.size.y * s.y));
            Vector2 c = sr.transform.position;
            blocks.Add(new Rect(c - size * 0.5f, size));

            if (sr.enabled)
            {
                Undo.RecordObject(sr, "Skin Level 2");
                sr.enabled = false;
            }
        }
        return blocks;
    }

    private static bool InsideAny(List<Rect> blocks, Vector2 p)
    {
        for (int i = 0; i < blocks.Count; i++)
            if (blocks[i].Contains(p)) return true;
        return false;
    }

    /// One tile grid per block, scaled so a whole number of cells covers the block exactly.
    /// Edge pieces go on a layer above the dark fill so overlapping blocks never hide an edge.
    private static int Paint(List<Rect> blocks)
    {
        GameObject root = GameObject.Find(RootName);
        if (root != null) Undo.DestroyObjectImmediate(root);
        root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Skin Level 2");

        var cache = new Dictionary<Vector2Int, TileBase>();
        int painted = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            Rect rect = blocks[i];
            int nx = Mathf.Max(1, Mathf.RoundToInt(rect.width)), ny = Mathf.Max(1, Mathf.RoundToInt(rect.height));
            Vector2 cell = new Vector2(rect.width / nx, rect.height / ny);

            GameObject block = new GameObject("Block_" + i);
            block.transform.SetParent(root.transform, false);
            block.transform.position = new Vector3(rect.xMin, rect.yMin, 0f);
            block.transform.localScale = new Vector3(cell.x, cell.y, 1f);
            block.AddComponent<Grid>();
            Tilemap fill = AddLayer(block, "Fill", -6);
            Tilemap edges = AddLayer(block, "Edges", -5);

            // Offset local coords per block so the random accents differ between blocks.
            int ox = i * 131, oy = i * 71;
            System.Func<int, int, bool> solid = (x, y) =>
            {
                int lx = x - ox, ly = y - oy;
                if (lx >= 0 && lx < nx && ly >= 0 && ly < ny) return true;
                return InsideAny(blocks, new Vector2(rect.xMin + (lx + 0.5f) * cell.x, rect.yMin + (ly + 0.5f) * cell.y));
            };

            for (int x = 0; x < nx; x++)
            {
                for (int y = 0; y < ny; y++)
                {
                    Vector2Int pick = Choose(solid, x + ox, y + oy);
                    TileBase tile;
                    if (!cache.TryGetValue(pick, out tile))
                    {
                        tile = LoadOrCreateTile(pick);
                        if (tile == null)
                        {
                            Debug.LogError(string.Format("[sci-fi skin] no sheet sprite for tile {0},{1}.", pick.x, pick.y));
                            return -1;
                        }
                        cache.Add(pick, tile);
                    }
                    bool interior = pick == Fill || System.Array.IndexOf(Deco, pick) >= 0;
                    (interior ? fill : edges).SetTile(new Vector3Int(x, y, 0), tile);
                    painted++;
                }
            }
        }
        return painted;
    }

    private static Tilemap AddLayer(GameObject parent, string name, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Tilemap map = go.AddComponent<Tilemap>();
        TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = order; // behind the player, crates and hazards that sit at 0+
        return map;
    }

    /// The setup script skipped a few cells, so make their Tile asset from the sheet sprite on demand.
    private static TileBase LoadOrCreateTile(Vector2Int cell)
    {
        string path = string.Format("{0}Tile_{1}_{2}.asset", TileFolder, cell.x, cell.y);
        TileBase existing = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (existing != null) return existing;

        string spriteName = "sci-fi_tileset_" + (cell.x + cell.y * 19); // sheet is 19 cells wide
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(ArtFolder + "sci-fi_tileset.png"))
        {
            Sprite sprite = obj as Sprite;
            if (sprite == null || sprite.name != spriteName) continue;
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }
        return null;
    }

    /// 4-neighbour autotile: open sides get the yellow-trimmed edge, enclosed cells get dark rock.
    private static Vector2Int Choose(System.Func<int, int, bool> solid, int x, int y)
    {
        bool u = solid(x, y + 1), d = solid(x, y - 1);
        bool l = solid(x - 1, y), r = solid(x + 1, y);

        if (!u && !d)
        {
            if (!l && !r) return Single;
            if (!l) return ThinLeft;
            if (!r) return ThinRight;
            return Hash(x, y, 1) % 7 == 0 ? ThinAccent : Pick(ThinMid, x, y);
        }
        if (!l && !r)
        {
            if (!u) return PillarTop;
            if (!d) return PillarBottom;
            return Pick(PillarMid, x, y);
        }
        if (!u && !l) return OuterTL;
        if (!u && !r) return OuterTR;
        if (!d && !l) return OuterBL;
        if (!d && !r) return OuterBR;
        if (!u) return Hash(x, y, 2) % 9 == 0 ? Pick(TopAccent, x, y) : Pick(Top, x, y);
        if (!d) return Hash(x, y, 2) % 9 == 0 ? Pick(BottomAccent, x, y) : Pick(Bottom, x, y);
        if (!l) return Pick(Left, x, y);
        if (!r) return Pick(Right, x, y);
        if (!solid(x - 1, y + 1)) return InnerTL;
        if (!solid(x + 1, y + 1)) return InnerTR;
        if (!solid(x - 1, y - 1)) return InnerBL;
        if (!solid(x + 1, y - 1)) return InnerBR;
        return Hash(x, y, 3) % 40 == 0 ? Pick(Deco, x, y) : Fill;
    }

    private static uint Hash(int x, int y, int salt)
    {
        return (uint)((x * 73856093) ^ (y * 19349663) ^ (salt * 83492791));
    }

    private static Vector2Int Pick(Vector2Int[] list, int x, int y)
    {
        return list[Hash(x, y, 0) % (uint)list.Length];
    }

    private static Vector2Int[] Cells(params int[] xy)
    {
        var cells = new Vector2Int[xy.Length / 2];
        for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2Int(xy[i * 2], xy[i * 2 + 1]);
        return cells;
    }

    /// Sky colour plus city and cloud strips parented to the camera so they always fill the view.
    // shortcut: no parallax, the backdrop moves 1:1 with the camera; add a parallax script if it feels flat.
    private static void BuildBackdrop()
    {
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (cam == null)
        {
            Debug.LogWarning("[sci-fi skin] no camera found - backdrop skipped.");
            return;
        }

        Undo.RecordObject(cam, "Skin Level 2");
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x72, 0x86, 0xA8, 0xFF);

        Transform old = cam.transform.Find(BackdropName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject backdrop = new GameObject(BackdropName);
        Undo.RegisterCreatedObjectUndo(backdrop, "Skin Level 2");
        backdrop.transform.SetParent(cam.transform, false);
        backdrop.transform.localPosition = new Vector3(0f, 0f, 20f);

        float view = cam.orthographic ? cam.orthographicSize : 7f;
        // "seamless" copies are each strip followed by its mirror, so the tiled repeat has no cut edge.
        // Staggered x offsets keep the layers' repeats from lining up.
        AddStrip(backdrop, "sci-fi background5 seamless.png", 0f, view * 0.45f, -40, new Color(1f, 1f, 1f, 0.9f));
        AddStrip(backdrop, "sci-fi background2 seamless.png", 3.7f, -view * 0.35f, -30, new Color(0.78f, 0.82f, 0.9f, 1f));
        AddStrip(backdrop, "sci-fi background4 seamless.png", 9.1f, -view * 0.55f, -25, new Color(1f, 1f, 1f, 0.75f));
        AddStrip(backdrop, "sci-fi background1 seamless.png", 5.3f, -view * 0.6f, -20, Color.white);
    }

    private static void AddStrip(GameObject parent, string file, float x, float y, int order, Color tint)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + file);
        if (sprite == null)
        {
            Debug.LogWarning("[sci-fi skin] missing backdrop sprite " + file);
            return;
        }
        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(file));
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = new Vector3(x, y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(80f, sprite.bounds.size.y); // wide enough for any aspect at this zoom
        sr.sortingOrder = order;
        sr.color = tint;
    }

    /// Writes a gameplay-zoom shot at the player and a whole-level overview to Temp/ for review.
    [MenuItem("Tools/Level Design/Capture Level 2 Skin Previews")]
    public static void CapturePreviews()
    {
        Directory.CreateDirectory(PreviewFolder);
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        GameObject player = GameObject.Find("Player");
        if (cam == null) return;

        Vector3 home = cam.transform.position;
        float size = cam.orthographicSize;
        Vector3[] spots = { player != null ? player.transform.position : home, new Vector3(30f, 20f, 0f),
            new Vector3(60f, 15f, 0f), new Vector3(100f, 25f, 0f), new Vector3(20f, 40f, 0f) };
        for (int i = 0; i < spots.Length; i++)
        {
            cam.transform.position = new Vector3(spots[i].x, spots[i].y, home.z);
            Render(cam, 1920, 1080, PreviewFolder + "shot" + i + ".png");
        }
        cam.transform.position = home;

        TilemapRenderer[] maps = Object.FindObjectsByType<TilemapRenderer>(FindObjectsSortMode.None);
        if (maps.Length > 0)
        {
            Bounds b = maps[0].bounds;
            foreach (TilemapRenderer m in maps) b.Encapsulate(m.bounds);
            cam.transform.position = new Vector3(b.center.x, b.center.y, home.z);
            cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.x * 9f / 16f) + 2f;
            Render(cam, 2560, 1440, PreviewFolder + "overview.png");
        }
        cam.transform.position = home;
        cam.orthographicSize = size;
        Debug.Log("[sci-fi skin] previews written to " + Path.GetFullPath(PreviewFolder));
    }

    private static void Render(Camera cam, int w, int h, string path)
    {
        var rt = new RenderTexture(w, h, 24);
        RenderTexture prevTarget = cam.targetTexture, prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }
}
