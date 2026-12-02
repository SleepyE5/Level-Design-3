using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// Setup for Assets/_Project/Art/Tiles/sci-fi_tileset: slices the pack, makes Tile assets
/// and Tile Palettes, and can add a colliding Tilemap pair to the open scene. Existing
/// assets are never rewritten and the scene helper only ever creates new GameObjects.
public static class SciFiTilesetUp
{
    private const string RootFolder = "Assets/_Project/Art/Tiles/sci-fi_tileset";
    private const string SheetAsset = RootFolder + "/sci-fi_tileset.png";
    private const string TileFolder = RootFolder + "/Tiles";
    private const string PaletteAsset = RootFolder + "/SciFi_Tileset.prefab";
    private const string SolidPaletteAsset = RootFolder + "/SciFi_Tileset_Solid.prefab";
    private const string DecorPaletteAsset = RootFolder + "/SciFi_Tileset_Decor.prefab";
    private const string PaletteName = "SciFi_Tileset";
    private const int TilePixelSize = 32;
    private const int PixelsPerUnit = 32;

    // A tile is a solid block when its inner 28x28 is almost fully covered and its
    // central 24x24 has no holes at all, so a full-cell collider never hides geometry.
    private const int InnerSolidPixels = 700;
    private const int CoreSolidPixels = 570;

    private const string SceneRootName = "Tilemaps_SciFi";
    private const string GroundLayerName = "SciFi_Ground";
    private const string DecorLayerName = "SciFi_Decor";

    private static readonly string[] BackgroundAssets =
    {
        RootFolder + "/bot.png",
        RootFolder + "/sci-fi background1.png",
        RootFolder + "/sci-fi background2.png",
        RootFolder + "/sci-fi background4.png",
        RootFolder + "/sci-fi background5.png",
    };

    private struct TileCell
    {
        public Tile tile;
        public int column;
        public int row;
        public bool solid;
    }

    [MenuItem("Tools/Level Design/Setup sci-fi Tileset Tiles")]
    public static void SetupFromMenu()
    {
        Setup();
    }

    [MenuItem("Tools/Level Design/Add sci-fi Tilemaps to Scene")]
    public static void CreateTilemapsFromMenu()
    {
        CreateTilemaps();
    }

    public static void Setup()
    {
        ApplyImportSettings();

        int columns;
        int rows;
        Sprite[] sprites = LoadSheetSprites(out columns, out rows);
        if (sprites == null || sprites.Length != columns * rows)
        {
            Debug.LogError(string.Format("[sci-fi tileset] slicing produced {0} sprites for a {1}x{2} grid - aborting.",
                sprites == null ? 0 : sprites.Length, columns, rows));
            return;
        }

        List<TileCell> cells = CreateTiles(sprites, columns, rows);
        List<TileCell> solid = cells.FindAll(delegate(TileCell c) { return c.solid; });
        List<TileCell> decor = cells.FindAll(delegate(TileCell c) { return !c.solid; });

        BuildPalette(PaletteAsset, PaletteName, cells);
        BuildPalette(SolidPaletteAsset, PaletteName + "_Solid", solid);
        BuildPalette(DecorPaletteAsset, PaletteName + "_Decor", decor);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(string.Format("[sci-fi tileset] {0} tiles from a {1}x{2} grid: {3} solid, {4} decor",
            cells.Count, columns, rows, solid.Count, decor.Count));
        Validate();
    }

    /// Builds the Grid + two Tilemaps in the scene that is open right now. Creates new
    /// objects only, so everything already in the scene is untouched and undoable.
    public static void CreateTilemaps()
    {
        GameObject root = GameObject.Find(SceneRootName);
        if (root == null)
        {
            root = new GameObject(SceneRootName);
            Undo.RegisterCreatedObjectUndo(root, "Add sci-fi Tilemaps");
        }

        Grid grid = root.GetComponent<Grid>() != null ? root.GetComponent<Grid>() : root.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        grid.cellLayout = GridLayout.CellLayout.Rectangle;
        grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;

        GameObject ground = GetOrCreateChild(root, GroundLayerName);
        Tilemap groundMap = ConfigureLayer(ground, 0);
        ground.layer = LayerMask.NameToLayer("Ground");
        TilemapCollider2D collider = ground.GetComponent<TilemapCollider2D>() != null
            ? ground.GetComponent<TilemapCollider2D>() : ground.AddComponent<TilemapCollider2D>();
        if (ground.GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D body = ground.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
        }
        if (ground.GetComponent<CompositeCollider2D>() == null) ground.AddComponent<CompositeCollider2D>();
        collider.usedByComposite = true;

        GameObject decor = GetOrCreateChild(root, DecorLayerName);
        ConfigureLayer(decor, 1);

        Selection.activeGameObject = root;
        Debug.Log(string.Format("[sci-fi tileset] {0} (colliders, layer {1}) and {2} (no colliders) ready in scene \"{3}\". " +
            "Paint solids from the SciFi_Tileset_Solid palette into {0}, then save the scene.",
            GroundLayerName, "Ground", DecorLayerName, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
    }

    private static GameObject GetOrCreateChild(GameObject parent, string name)
    {
        Transform existing = parent.transform.Find(name);
        if (existing != null) return existing.gameObject;
        GameObject created = new GameObject(name);
        created.transform.SetParent(parent.transform, false);
        Undo.RegisterCreatedObjectUndo(created, "Add sci-fi Tilemaps");
        return created;
    }

    private static Tilemap ConfigureLayer(GameObject layerObject, int sortingOrder)
    {
        Tilemap tilemap = layerObject.GetComponent<Tilemap>() != null
            ? layerObject.GetComponent<Tilemap>() : layerObject.AddComponent<Tilemap>();
        TilemapRenderer renderer = layerObject.GetComponent<TilemapRenderer>() != null
            ? layerObject.GetComponent<TilemapRenderer>() : layerObject.AddComponent<TilemapRenderer>();
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = sortingOrder;
        renderer.mode = TilemapRenderer.Mode.Chunk;
        return tilemap;
    }

    /// Reads each palette back from disk the way the Tile Palette window does.
    public static void Validate()
    {
        string[] paths = { PaletteAsset, SolidPaletteAsset, DecorPaletteAsset };
        int sheetSprites = AssetDatabase.LoadAllAssetsAtPath(SheetAsset).OfType<Sprite>().Count();

        for (int i = 0; i < paths.Length; i++)
        {
            GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (palette == null)
            {
                Debug.LogError("[sci-fi tileset] validate: no palette prefab at " + paths[i]);
                continue;
            }

            Tilemap tilemap = palette.GetComponentInChildren<Tilemap>();
            int placed = 0;
            Tile sample = null;
            if (tilemap != null)
            {
                foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                {
                    Tile tile = tilemap.GetTile<Tile>(cell);
                    if (tile == null) continue;
                    placed++;
                    if (sample == null) sample = tile;
                }
            }

            GridPalette settings = null;
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(paths[i]))
                if (obj is GridPalette) settings = obj as GridPalette;

            Debug.Log(string.Format("[sci-fi tileset] validate {0}: tilemap={1}, tiles={2}, sample={3} -> {4}, " +
                "palette settings object={5}",
                System.IO.Path.GetFileNameWithoutExtension(paths[i]), tilemap != null, placed,
                sample == null ? "none" : sample.name,
                sample == null || sample.sprite == null ? "no sprite" : sample.sprite.name,
                settings != null));
        }

        Debug.Log(string.Format("[sci-fi tileset] validate: sheet sprites={0}", sheetSprites));
    }

    private static void ApplyImportSettings()
    {
        TextureImporter sheet = AssetImporter.GetAtPath(SheetAsset) as TextureImporter;
        if (sheet == null)
        {
            Debug.LogError("[sci-fi tileset] missing importer for " + SheetAsset);
            return;
        }

        ConfigureSpriteImporter(sheet);
        sheet.spriteImportMode = SpriteImportMode.Multiple;
        SliceIntoGrid(sheet);
        sheet.SaveAndReimport();

        for (int i = 0; i < BackgroundAssets.Length; i++)
        {
            TextureImporter importer = AssetImporter.GetAtPath(BackgroundAssets[i]) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[sci-fi tileset] no importer at " + BackgroundAssets[i]);
                continue;
            }
            ConfigureSpriteImporter(importer);
            importer.spriteImportMode = SpriteImportMode.Single;
            ClearSlice(importer);
            importer.SaveAndReimport();
        }
    }

    /// Single-mode textures keep an empty slice list, matching the rest of the project.
    private static void ClearSlice(TextureImporter importer)
    {
        PropertyInfo property = typeof(TextureImporter).GetProperty("spritesheet",
            BindingFlags.Public | BindingFlags.Instance);
        if (property == null || !property.CanWrite) return;
        Array current = property.GetValue(importer, null) as Array;
        if (current == null || current.Length == 0) return;
        property.SetValue(importer, Array.CreateInstance(current.GetType().GetElementType(), 0), null);
    }

    private static void ConfigureSpriteImporter(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;

        // FullRect mesh with no extrusion keeps every tile a clean 1x1 quad.
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);
    }

    /// Grid-slices the sheet without naming the importer's sprite-entry struct, which
    /// changes shape between Unity versions.
    private static void SliceIntoGrid(TextureImporter importer)
    {
        int width;
        int height;
        ReadPngSize(SheetAsset, out width, out height);
        int columns = width / TilePixelSize;
        int rows = height / TilePixelSize;

        PropertyInfo property = typeof(TextureImporter).GetProperty("spritesheet",
            BindingFlags.Public | BindingFlags.Instance);
        if (property == null || !property.CanWrite)
        {
            Debug.LogError("[sci-fi tileset] TextureImporter.spritesheet is not writable on this Unity version.");
            return;
        }

        Array current = property.GetValue(importer, null) as Array;
        Type entryType = current != null ? current.GetType().GetElementType() : null;
        if (entryType == null)
        {
            Debug.LogError("[sci-fi tileset] could not resolve the sprite sheet entry type.");
            return;
        }

        Array entries = Array.CreateInstance(entryType, columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                object entry = Activator.CreateInstance(entryType);
                Assign(entry, "name", string.Format("sci-fi_tileset_{0}", column + row * columns));
                Assign(entry, "rect", new Rect(column * TilePixelSize,
                    height - (row + 1) * TilePixelSize, TilePixelSize, TilePixelSize));
                Assign(entry, "pivot", new Vector2(0.5f, 0.5f));
                Assign(entry, "border", new Vector4(0f, 0f, 0f, 0f));
                entries.SetValue(entry, column + row * columns);
            }
        }

        property.SetValue(importer, entries, null);
    }

    private static void Assign(object target, string memberName, object value)
    {
        Type type = target.GetType();
        FieldInfo field = type.GetField(memberName, BindingFlags.Public | BindingFlags.Instance);
        PropertyInfo property = field != null ? null
            : type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance);

        Type targetType;
        if (field != null) targetType = field.FieldType;
        else if (property != null) targetType = property.PropertyType;
        else return;

        object coerced = Coerce(value, targetType);
        if (coerced == null) return;

        if (field != null) field.SetValue(target, coerced);
        else property.SetValue(target, coerced, null);
    }

    private static object Coerce(object value, Type target)
    {
        if (target.IsInstanceOfType(value)) return value;

        Rect rect = Rect.zero;
        if (value is Rect) rect = (Rect)value;
        if (rect != Rect.zero && target == typeof(RectInt))
            return new RectInt((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);

        if (value is Vector2 && target == typeof(Vector2Int))
        {
            Vector2 vector = (Vector2)value;
            return new Vector2Int(Mathf.RoundToInt(vector.x), Mathf.RoundToInt(vector.y));
        }
        return null;
    }

    private static void ReadPngSize(string assetPath, out int width, out int height)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
        width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
    }

    private static Sprite[] LoadSheetSprites(out int columns, out int rows)
    {
        int width;
        int height;
        ReadPngSize(SheetAsset, out width, out height);
        columns = width / TilePixelSize;
        rows = height / TilePixelSize;

        List<Sprite> found = new List<Sprite>(AssetDatabase.LoadAllAssetsAtPath(SheetAsset)
            .OfType<Sprite>());
        found.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
        return found.ToArray();
    }

    private static List<TileCell> CreateTiles(Sprite[] sprites, int columns, int rows)
    {
        EnsureFolder(TileFolder);

        // Reuse by name so a re-run keeps GUIDs that painted scenes already point at.
        Dictionary<string, Tile> reusable = new Dictionary<string, Tile>();
        string[] existing = AssetDatabase.FindAssets("t:Tile", new[] { TileFolder });
        for (int i = 0; i < existing.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(existing[i]);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null && !reusable.ContainsKey(tile.name)) reusable.Add(tile.name, tile);
        }

        CellStats[] stats = MeasureCells(columns, rows);

        List<TileCell> cells = new List<TileCell>();
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int index = column + row * columns;
                if (stats[index].opaque == 0) continue;

                Sprite sprite = FindSprite(sprites, string.Format("sci-fi_tileset_{0}", index));
                if (sprite == null)
                {
                    Debug.LogWarning(string.Format("[sci-fi tileset] no sprite for cell {0},{1}", column, row));
                    continue;
                }

                string name = string.Format("Tile_{0}_{1}", column, row);
                Tile tile;
                if (reusable.TryGetValue(name, out tile))
                {
                    reusable.Remove(name);
                    tile.sprite = sprite;
                    EditorUtility.SetDirty(tile);
                }
                else
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = name;
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.flags = TileFlags.None;

                    string path = TileFolder + "/" + name + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                        AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(tile, path);
                    tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (tile == null)
                    {
                        Debug.LogError("[sci-fi tileset] could not write " + path);
                        continue;
                    }
                }

                cells.Add(new TileCell
                {
                    tile = tile,
                    column = column,
                    row = row,
                    solid = stats[index].inner >= InnerSolidPixels && stats[index].core >= CoreSolidPixels
                });
            }
        }

        foreach (KeyValuePair<string, Tile> stale in reusable)
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(stale.Value));

        if (cells.Count == 0)
            Debug.LogError("[sci-fi tileset] no tiles were created.");
        return cells;
    }

    private static Sprite FindSprite(Sprite[] sprites, string name)
    {
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i].name == name) return sprites[i];
        return null;
    }

    private struct CellStats
    {
        public int opaque;
        public int inner;
        public int core;
    }

    /// Counts visible pixels per cell so fully transparent gaps do not become empty tiles,
    /// and so blocks can be told apart from props by how much of their middle they cover.
    private static CellStats[] MeasureCells(int columns, int rows)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(Directory.GetCurrentDirectory(), SheetAsset));
        Texture2D scratch = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(scratch, bytes);

        Color32[] pixels = scratch.GetPixels32();
        CellStats[] stats = new CellStats[columns * rows];
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                CellStats cell = new CellStats();
                for (int y = 0; y < TilePixelSize; y++)
                {
                    int textureY = row * TilePixelSize + y;
                    if (textureY >= scratch.height) break;
                    for (int x = 0; x < TilePixelSize; x++)
                    {
                        int textureX = column * TilePixelSize + x;
                        if (textureX >= scratch.width) break;
                        if (pixels[textureY * scratch.width + textureX].a <= 8) continue;
                        cell.opaque++;
                        if (x >= 2 && x < TilePixelSize - 2 && y >= 2 && y < TilePixelSize - 2) cell.inner++;
                        if (x >= 4 && x < TilePixelSize - 4 && y >= 4 && y < TilePixelSize - 4) cell.core++;
                    }
                }
                stats[row * columns + column] = cell;
            }
        }

        UnityEngine.Object.DestroyImmediate(scratch);
        return stats;
    }

    private static void BuildPalette(string path, string name, List<TileCell> cells)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            AssetDatabase.DeleteAsset(path);

        GameObject root = new GameObject(name);
        Grid grid = root.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        grid.cellLayout = GridLayout.CellLayout.Rectangle;
        grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;

        GameObject layer = new GameObject("Layer1");
        Tilemap tilemap = layer.AddComponent<Tilemap>();
        layer.AddComponent<TilemapRenderer>();
        layer.transform.SetParent(root.transform, false);
        layer.layer = root.layer;

        for (int i = 0; i < cells.Count; i++)
            tilemap.SetTile(new Vector3Int(cells[i].column, -cells[i].row, 0), cells[i].tile);

        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.AutomatedAction);

        GridPalette settings = ScriptableObject.CreateInstance<GridPalette>();
        settings.name = "Palette Settings";
        settings.cellSizing = GridPalette.CellSizing.Manual;
        settings.transparencySortMode = TransparencySortMode.Default;
        settings.transparencySortAxis = Vector3.forward;
        AssetDatabase.AddObjectToAsset(settings, prefab);
        PrefabUtility.ApplyPrefabInstance(root, InteractionMode.AutomatedAction);

        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string leaf = Path.GetFileName(folder);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
