using FunkyCode;
using FunkyCode.LightingSettings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Map > Build Scene02 Lighting: đặt đèn Smart Lighting 2D (FunkyCode) cho Scene02 theo các nguồn sáng vẽ trong art.
// - Lớp tối (Darkness Color) lấy từ profile riêng của Scene02, lớp ánh sáng phủ lên (Multiply) với sorting order 20,
//   trên mọi sprite của màn (tran 10, player 4). UI là Screen Space Overlay nên không bị ảnh hưởng.
// - Vị trí đèn đo trên ảnh mẫu "0.khu tang ham.png" (px, gốc trên trái), đổi sang toạ độ Scene02 giống Scene02Builder.
// - Buffer mỗi đèn để 256 px cho nhẹ.
// - Vật đổ bóng (Lighting/Bong): khối collider tắt (enabled = false, không va chạm) + LightCollider2D cho bệ treo và cột.
// Chạy lại sẽ xóa Scene02/Lighting cũ và dựng lại.
public static class Scene02LightingBuilder
{
    const string ProfilePath = "Assets/Resources/Máp/2. Khu tầng hầm/Scene02 Lighting Profile.asset";
    const float PPU = 100f, MockW = 6897f, MockH = 2315f;
    const int OverlayOrder = 20;

    // Màu tối nền của tầng hầm: hơi lạnh, đủ sáng để art không bị đen hẳn.
    static readonly Color Darkness = new Color(0.30f, 0.34f, 0.42f, 1f);

    static readonly Color Ceiling = new Color(0.80f, 0.92f, 1f, 0.7f);
    static readonly Color Tube = new Color(0.85f, 0.95f, 1f, 0.6f);
    static readonly Color Cyan = new Color(0.30f, 0.90f, 1f, 0.45f);
    static readonly Color Acid = new Color(0.50f, 1f, 0.25f, 0.4f);
    static readonly Color Exit = new Color(0.30f, 1f, 0.50f, 0.6f);
    static readonly Color Warm = new Color(1f, 0.82f, 0.48f, 0.8f);

    // Khối đổ bóng (px ảnh mẫu x0, y0, x1, y1). Bệ: mặt trên như collider bệ trong Scene02Builder, dày 80 px theo art.
    // Cột: đo từ alpha của "asset ground.png"; chỉ tới y 1570, ngay trên đèn tuýp (1585–1963) để đèn không nằm trong khối.
    static readonly (string name, float x0, float y0, float x1, float y1)[] Casters =
    {
        ("Be 1", 4918, 1695, 5362, 1775),
        ("Be 2", 5499, 1447, 5992, 1527),
        ("Be 3", 4155, 1350, 4541, 1430),
        ("Be 4", 5095, 1193, 5518, 1273),
        ("Cot 1", 2168, 966, 2243, 1570),
        ("Cot 2", 3031, 966, 3144, 1570),
        ("Cot 3", 3931, 966, 4006, 1570),
        ("Cot 4", 4777, 966, 4890, 1570),
    };

    // Hiệu ứng: Flicker = rung nhẹ cường độ (LightFlicker của package), Strobe = chớp tắt hẳn (LightStrobe2D).
    enum Fx { None, Flicker, Strobe }

    // tên, x, y (px ảnh mẫu), màu, bán kính (unit), góc chiếu (360 = toả tròn; khác 360 = chiếu xuống), hiệu ứng
    static readonly (string name, float x, float y, Color color, float size, float angle, Fx fx)[] Lights =
    {
        // Đèn trần (tran.png), chiếu xuống. Đèn bị lệch ở ~3900 nhấp nháy nhẹ.
        ("Den tran 1", 2084, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran 2", 2364, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran 3", 3620, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran hong", 3900, 170, Ceiling, 6f, 110f, Fx.Flicker),
        ("Den tran 4", 4756, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran 5", 5068, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran 6", 5748, 150, Ceiling, 7f, 110f, Fx.None),
        ("Den tran 7", 6036, 150, Ceiling, 7f, 110f, Fx.None),

        // Cửa và cửa sổ phát sáng cyan ở tầng trên.
        ("Cua 801", 2312, 690, Cyan, 5f, 360f, Fx.None),
        ("Cua so 1", 3564, 600, Cyan, 4f, 360f, Fx.None),
        ("Cua so 2", 3788, 632, Cyan, 3.5f, 360f, Fx.None),
        ("Cua LAB 02", 4400, 620, Cyan, 7f, 360f, Fx.None),
        ("Cua so 3", 5220, 628, Cyan, 3.5f, 360f, Fx.None),
        ("Cua so 4", 5380, 632, Cyan, 3.5f, 360f, Fx.None),
        ("Cua 803", 6080, 690, Cyan, 5f, 360f, Fx.None),
        ("Cua so 5", 6564, 608, Cyan, 4f, 360f, Fx.None),
        ("Bien EXIT", 6656, 304, Exit, 2.5f, 360f, Fx.None),

        // Đèn huỳnh quang dọc trên các cột tầng dưới.
        ("Den cot 1", 2208, 1770, Tube, 4.5f, 360f, Fx.None),
        ("Den cot 2", 3088, 1760, Tube, 4.5f, 360f, Fx.None),
        ("Den cot 3", 3972, 1770, Tube, 4.5f, 360f, Fx.None),
        ("Den cot 4", 4836, 1770, Tube, 4.5f, 360f, Fx.None),

        // Nước thải xanh từ ống và vũng dưới sàn.
        ("Nuoc thai 1", 1984, 1900, Acid, 4f, 360f, Fx.None),
        ("Nuoc thai 2", 2650, 1900, Acid, 4f, 360f, Fx.None),
        ("Nuoc thai 3", 5044, 1900, Acid, 4f, 360f, Fx.None),
        ("Vung nuoc 1", 2700, 2015, Acid, 5f, 360f, Fx.None),
        ("Vung nuoc 2", 3400, 2015, Acid, 4f, 360f, Fx.None),
        ("Vung nuoc 3", 5080, 2015, Acid, 4f, 360f, Fx.None),

        // Đèn vàng trên cửa thang máy phòng bên trái.
        ("Den thang may", 836, 1640, Warm, 5f, 360f, Fx.Strobe), // cửa sắt B1, chớp tắt
    };

    [MenuItem("Tools/Map/Build Scene02 Lighting")]
    public static void Build()
    {
        var scene02 = GameObject.Find("Scene02");
        if (!scene02)
        {
            Debug.LogError("Chưa có Scene02: chạy Tools > Map > Build Scene02 trước.");
            return;
        }

        // Profile riêng cho Scene02 (không sửa Default Profile của package).
        var profile = AssetDatabase.LoadAssetAtPath<Profile>(ProfilePath);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<Profile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
        }
        profile.DarknessColor = Darkness;
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);

        // Lighting Manager 2D phải nằm ở gốc hierarchy.
        var manager = LightingManager2D.Get();
        Undo.RecordObject(manager, "Build Scene02 Lighting");
        manager.setProfile = profile;
        manager.cameras.Get(0).Lightmaps[0].sortingLayer.Order = OverlayOrder;
        manager.UpdateProfile();
        EditorUtility.SetDirty(manager);

        var old = scene02.transform.Find("Lighting");
        if (old) Undo.DestroyObjectImmediate(old.gameObject);

        var root = new GameObject("Lighting");
        Undo.RegisterCreatedObjectUndo(root, "Build Scene02 Lighting");
        root.transform.SetParent(scene02.transform, false);

        foreach (var l in Lights)
        {
            var go = new GameObject(l.name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3((l.x - MockW / 2f) / PPU, (MockH / 2f - l.y) / PPU, 0f);

            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = l.color;
            light.size = l.size * scene02.transform.lossyScale.x; // Light2D.size không theo scale của Scene02
            light.textureSize = LightingSourceTextureSize.px256;
            if (l.angle < 360f)
            {
                // Đèn chiếu xuống: xoay -90° (0° = hướng sang phải), mép ngoài mềm thêm 40°.
                light.applyRotation = Light2D.Rotation.World;
                go.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
                light.spotAngleInner = l.angle;
                light.spotAngleOuter = l.angle + 40f;
            }
            if (l.fx == Fx.Flicker) go.AddComponent<LightFlicker>();
            if (l.fx == Fx.Strobe) go.AddComponent<LightStrobe2D>();
        }

        var casters = new GameObject("Bong");
        casters.transform.SetParent(root.transform, false);
        foreach (var c in Casters)
        {
            var go = new GameObject(c.name);
            go.transform.SetParent(casters.transform, false);
            go.transform.localPosition = new Vector3(((c.x0 + c.x1) / 2f - MockW / 2f) / PPU, (MockH / 2f - (c.y0 + c.y1) / 2f) / PPU, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2((c.x1 - c.x0) / PPU, (c.y1 - c.y0) / PPU);
            box.enabled = false; // chỉ để Smart Lighting đọc hình, không va chạm
            var lc = go.AddComponent<LightCollider2D>();
            lc.shadowType = LightCollider2D.ShadowType.Collider2D;
            lc.maskType = LightCollider2D.MaskType.None;
            lc.shadowDistance = LightCollider2D.ShadowDistance.Finite;
            lc.shadowDistanceMin = 0.5f;
            lc.shadowDistanceMax = 4f;
            lc.shadowTranslucency = 0.35f;
            lc.Initialize();
        }

        EditorSceneManager.MarkSceneDirty(scene02.scene);
        Debug.Log($"Scene02 Lighting: {Lights.Length} đèn, {Casters.Length} khối đổ bóng, Darkness {Darkness}, overlay order {OverlayOrder}.");
    }

    // Tools > Map > Add Light Colliders (Player, Enemy): gắn LightCollider2D để player và enemy ngược sáng dưới đèn Smart Lighting 2D.
    // Đèn nằm phía trong (sau lưng nhân vật) hắt ra ngoài: không đổ bóng lên tường, và nhân vật chỉ nhận một phần ánh sáng.
    // Player: sửa thẳng player.prefab. Enemy: các object có EnemyHealth trong scene (hiện chỉ ở Scene01).
    [MenuItem("Tools/Map/Add Light Colliders (Player, Enemy)")]
    public static void AddCharacterLightColliders()
    {
        const string playerPrefab = "Assets/Resources/Prefabs/player.prefab";
        var root = PrefabUtility.LoadPrefabContents(playerPrefab);
        SetupCharacterCollider(root);
        PrefabUtility.SaveAsPrefabAsset(root, playerPrefab);
        PrefabUtility.UnloadPrefabContents(root);

        int enemies = 0;
        foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include))
        {
            Undo.RecordObject(e.gameObject, "Add Light Collider");
            SetupCharacterCollider(e.gameObject);
            EditorSceneManager.MarkSceneDirty(e.gameObject.scene);
            enemies++;
        }
        Debug.Log($"LightCollider2D: player.prefab + {enemies} enemy.");
    }

    // Phần ánh sáng đèn mà mặt trước nhân vật nhận được: 0 = tối hẳn (chỉ còn Darkness), 1 = sáng như tường.
    const float CharacterLit = 0.35f;

    internal static void SetupCharacterCollider(GameObject go)
    {
        var lc = go.GetComponent<LightCollider2D>();
        if (!lc) lc = Undo.AddComponent<LightCollider2D>(go);
        lc.shadowType = LightCollider2D.ShadowType.None;
        lc.maskType = LightCollider2D.MaskType.Sprite;
        lc.maskLit = FunkyCode.LightSettings.MaskLit.Custom;
        lc.maskLitCustom = CharacterLit;
        lc.Initialize();
        EditorUtility.SetDirty(lc);
    }
}
