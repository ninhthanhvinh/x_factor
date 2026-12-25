using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Map > Build Scene02: dựng màn "2. Khu tầng hầm" từ asset trong Máp/2. Khu tầng hầm.
// - Vị trí từng lớp đo bằng cách so ảnh lớp với ảnh mẫu "0.khu tang ham.png" (6897×2315 px, PPU 100).
// - Thứ tự lớp theo "1.thu tu layer.jpg" (trên cùng = gần nhất): tran, ground 2, ground 1, asset ground,
//   khoi PARALLAX, asset ong nuoc, bg tuong PARALLAX, bg tang 2 PARALLAX (file này chưa có trong folder).
// - Collider sàn/bệ đo từ alpha của ground 1 / ground 2, layer Ground như Scene01.
// - Tắt Scene01 và chuyển Confiner của camera sang Scene02/CameraBounds.
// Chạy lại sẽ xóa Scene02 cũ và dựng lại.
public static class Scene02Builder
{
    const string Folder = "Assets/Resources/Máp/2. Khu tầng hầm/";
    const string RootName = "Scene02";
    const float PPU = 100f;
    const float MockW = 6897f, MockH = 2315f;
    // Tỉ lệ map so với player theo ảnh user gửi: player (3,26 unit) cao ~ 3,6 unit ảnh mẫu → thu map 0,9.
    const float MapScale = 0.9f;

    // file, tên object, x, y (góc trên trái trong ảnh mẫu, px), sortingOrder, parallax (âm = không parallax)
    static readonly (string file, string name, float x, float y, int order, float parallax)[] Layers =
    {
        ("bg tuong PARALLAX.png", "BG TUONG", 1226, 0,   -30, 0.1f),
        ("asset ong nuoc.png",    "ONG NUOC", 1455, 887, -20, -1f),
        ("khoi  PARALLAX.png",    "KHOI",     0,    503, -10, 0.05f), // không đo được (khói mờ), đặt sát đáy
        ("asset ground.png",      "ASSET GROUND", 0, 0,  -5,  -1f),
        ("ground 1.png",          "GROUND 1", 0,    873, 0,   -1f),
        ("ground 2.png",          "GROUND 2", 1497, 882, 1,   -1f),
        ("tran.png",              "TRAN",     1412, 0,   10,  -1f),
    };

    // Collider sàn/bệ: x0, y0, x1, y1 (px trong ảnh mẫu, gốc trên trái). oneWay: nhảy xuyên từ dưới lên được.
    static readonly (string name, float x0, float y0, float x1, float y1, bool oneWay)[] Grounds =
    {
        ("San chinh",     0,    2033, 6001, 2315, false),
        ("Tuong phai",    6001, 940,  6897, 2315, false),
        ("Go phai tren",  5677, 882,  6897, 940,  false),
        ("San tang tren", 1497, 882,  5146, 966,  false),
        ("Be 1",          4918, 1695, 5362, 1735, true),
        ("Be 2",          5499, 1447, 5992, 1487, true),
        ("Be 3",          4155, 1350, 4541, 1390, true),
        ("Be 4",          5095, 1193, 5518, 1233, true),
    };

    [MenuItem("Tools/Map/Build Scene02")]
    public static void Build()
    {
        var old = GameObject.Find(RootName);
        if (old) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Scene02");
        root.transform.localScale = Vector3.one * MapScale;
        var env = Child(root, "Environment");

        foreach (var l in Layers)
        {
            var go = AddSprite(env, l.name, l.file, l.x, l.y, l.order);
            if (go && l.parallax >= 0f)
            {
                var p = go.AddComponent<ParallaxBackground>();
                p.parallaxX = l.parallax;
                p.parallaxY = 0f; // giữ cửa/sàn tầng trên khớp với collider theo chiều dọc
            }
        }

        // Collider sàn/bệ.
        int groundLayer = LayerMask.NameToLayer("Ground");
        var grounds = Child(root, "Ground");
        foreach (var g in Grounds)
        {
            var go = Child(grounds, g.name);
            go.layer = groundLayer;
            var box = go.AddComponent<BoxCollider2D>();
            SetBox(go.transform, box, g.x0, g.y0, g.x1, g.y1);
            if (g.oneWay) MakeOneWay(box);
        }

        // Tường trái/phải và trần ở mép màn.
        var bounds = Child(root, "Walls");
        bounds.layer = groundLayer;
        AddBox(bounds, -40, 0, 0, MockH);
        AddBox(bounds, MockW, 0, MockW + 40, MockH);
        AddBox(bounds, 0, -40, MockW, 0);

        // Vùng camera (trigger, Ignore Raycast) như Scene01/CameraBounds.
        var cam = Child(root, "CameraBounds");
        cam.layer = LayerMask.NameToLayer("Ignore Raycast");
        var camBox = cam.AddComponent<BoxCollider2D>();
        camBox.isTrigger = true;
        SetBox(cam.transform, camBox, 0, 0, MockW, MockH);

        // Tắt Scene01, chuyển Confiner sang Scene02.
        var scene01 = GameObject.Find("Scene01");
        if (scene01)
        {
            Undo.RecordObject(scene01, "Build Scene02");
            scene01.SetActive(false);
        }
        var confiner = Object.FindAnyObjectByType<CinemachineConfiner2D>();
        if (confiner)
        {
            Undo.RecordObject(confiner, "Build Scene02");
            confiner.BoundingShape2D = camBox;
            confiner.InvalidateBoundingShapeCache();
            EditorUtility.SetDirty(confiner);
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"Scene02 đã dựng. Scene01 {(scene01 ? "đã tắt" : "không tìm thấy")}, Confiner {(confiner ? "dùng Scene02/CameraBounds" : "không tìm thấy")}.");
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static GameObject AddSprite(GameObject parent, string name, string file, float x, float y, int order)
    {
        string path = Folder + file;
        ConfigureImporter(path);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite)
        {
            Debug.LogError("Không tìm thấy sprite: " + path);
            return null;
        }
        var go = Child(parent, name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        float w = sprite.rect.width, h = sprite.rect.height;
        go.transform.localPosition = PxToWorld(x + w / 2f, y + h / 2f);
        return go;
    }

    // Cùng thiết lập import với ảnh Scene01: Sprite đơn, PPU 100, pivot giữa, không mipmap, tối đa 8192.
    static void ConfigureImporter(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!ti) return;
        bool changed = ti.textureType != TextureImporterType.Sprite
            || ti.spriteImportMode != SpriteImportMode.Single
            || !Mathf.Approximately(ti.spritePixelsPerUnit, PPU)
            || ti.mipmapEnabled || ti.maxTextureSize != 8192;
        if (!changed) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = PPU;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 8192;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }

    // Bệ một chiều: chỉ chặn từ trên xuống, đi xuyên từ dưới lên và từ hai bên.
    public static void MakeOneWay(BoxCollider2D box)
    {
        var eff = box.GetComponent<PlatformEffector2D>();
        if (!eff) eff = Undo.AddComponent<PlatformEffector2D>(box.gameObject);
        Undo.RecordObject(eff, "One-way platform");
        eff.useOneWay = true;
        eff.surfaceArc = 180f;
        Undo.RecordObject(box, "One-way platform");
        box.usedByEffector = true;
    }

    static void AddBox(GameObject go, float x0, float y0, float x1, float y1)
    {
        var box = go.AddComponent<BoxCollider2D>();
        Vector2 c = PxToWorld((x0 + x1) / 2f, (y0 + y1) / 2f);
        box.offset = c;
        box.size = new Vector2((x1 - x0) / PPU, (y1 - y0) / PPU);
    }

    static void SetBox(Transform t, BoxCollider2D box, float x0, float y0, float x1, float y1)
    {
        t.localPosition = PxToWorld((x0 + x1) / 2f, (y0 + y1) / 2f);
        box.size = new Vector2((x1 - x0) / PPU, (y1 - y0) / PPU);
    }

    // Tâm ảnh mẫu nằm ở gốc toạ độ của Scene02; y ảnh hướng xuống.
    static Vector3 PxToWorld(float px, float py) =>
        new Vector3((px - MockW / 2f) / PPU, (MockH / 2f - py) / PPU, 0f);
}
