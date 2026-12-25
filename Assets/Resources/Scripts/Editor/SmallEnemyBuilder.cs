using System.Linq;
using FunkyCode;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Tools > Enemy AI > Build Small Enemy (sprite và nhịp frame: Google Sheet tab "Small mouse", cột SPRITE và note):
//  - Cắt các sheet trong Sprites/SmallEnemy, ghi clip Move, Attack, Attack_2 (có event "AttackHit"), Death và Idle
//    vào Animation/SmallEnemy, gắn vào SmallEnemy.controller.
//  - Chưa có hình hurt: state SmallEnemy_Hurt tạm dùng clip Idle. Có hình thì tạo clip rồi gán vào state này
//    (chạy lại builder không ghi đè motion của nó).
//  - Scene chưa có SmallEnemy thì tạo một con ở gốc hierarchy, trên mặt đất trước mặt Player.
//    Đã có thì giữ nguyên vị trí, collider, máu; chỉ đặt lại tên state, thời gian Death, vùng đánh và cây hành vi (EnemyTreeBuilder).
public static class SmallEnemyBuilder
{
    private const string ObjectName = "SmallEnemy";
    private const string SpriteFolder = "Assets/Resources/Sprites/SmallEnemy/";
    // Lấy cài đặt import (PPU, nén, cỡ tối đa) giống sheet của Enemy.
    private const string ImportTemplate = "Assets/Resources/Sprites/Enemy/0.png";
    private const string Folder = "Assets/Resources/Animation/SmallEnemy/";
    private const string ControllerPath = Folder + ObjectName + ".controller";
    private const float FrameRate = 24f;

    // Khung từng frame trên sheet (px, gốc ở đáy ảnh): xMin, yMin, rộng, cao, đo theo vùng không trong suốt; và pivot ngang
    // tính từ mép trái khung. Pivot đo bằng cách so khớp frame với video cột FINAL nên giữ đúng chuyển động của họa sĩ.
    // Riêng Attack 2: video cho chuột nhảy tới ~445 px, ở đây từ frame 11 giữ thân tại chỗ (object không tự di chuyển).
    private static (Rect rect, float pivotX) F(float x, float y, float w, float h, float pivotX) => (new Rect(x, y, w, h), pivotX);

    private static readonly (Rect rect, float pivotX)[] RunFrames =
    {
        F(36, 63, 430, 167, 127), F(500, 65, 405, 166, 127), F(954, 65, 442, 160, 122), F(1454, 72, 435, 149, 124),
        F(1940, 75, 419, 132, 129), F(2412, 74, 430, 144, 130), F(2890, 72, 450, 142, 128), F(3404, 66, 446, 144, 132),
        F(3894, 61, 450, 152, 134), F(4391, 79, 440, 144, 134),
    };
    // Frame 4 dùng khung của frame 5 (hai hình giống hệt): khung của frame 4 dính đuôi frame 3.
    private static readonly (Rect rect, float pivotX)[] AttackFrames =
    {
        F(32, 78, 430, 144, 130), F(499, 84, 443, 155, 153), F(1053, 84, 424, 155, 153), F(1958, 84, 478, 205, 220),
        F(1958, 84, 478, 205, 220), F(2477, 84, 485, 216, 227), F(2966, 84, 485, 216, 227), F(3479, 84, 479, 217, 238),
        F(4001, 84, 459, 227, 233), F(4510, 84, 397, 169, 187), F(4957, 82, 428, 153, 169),
    };
    // Frame 2 dùng khung của frame 3 (hai hình giống hệt): khung của frame 2 dính đuôi frame 1.
    private static readonly (Rect rect, float pivotX)[] Attack2Frames =
    {
        F(32, 77, 426, 145, 130), F(864, 87, 385, 154, 101), F(864, 87, 385, 154, 101), F(1272, 87, 355, 166, 65),
        F(1653, 87, 334, 184, 54), F(2040, 87, 298, 199, 34), F(2394, 87, 298, 199, 34), F(2726, 87, 285, 177, 47),
        F(3063, 87, 281, 172, 48), F(3411, 87, 318, 198, 96), F(3773, 115, 352, 238, 64), F(4174, 143, 349, 207, 60),
        F(4564, 163, 224, 244, 75), F(4889, 85, 207, 296, 70), F(5199, 85, 267, 190, 90), F(5547, 84, 350, 157, 95),
        F(5964, 87, 399, 144, 116), F(6429, 77, 431, 145, 130),
    };
    private static readonly (Rect rect, float pivotX)[] DeathFrames =
    {
        F(32, 79, 431, 145, 130), F(470, 89, 337, 161, 116), F(838, 98, 199, 195, 19), F(1074, 100, 210, 176, -2),
        F(1310, 103, 197, 171, 4), F(1543, 85, 259, 67, -20), F(1847, 82, 231, 111, -41), F(2115, 85, 249, 126, 8),
        F(2399, 82, 356, 111, 84), F(2790, 82, 356, 111, 84),
    };

    // Số nhịp giữ mỗi frame ở 24 fps, theo cột note.
    private static readonly int[] RunTicks = { 2, 1, 2, 1, 1, 2, 1, 1, 2, 2 };
    private static readonly int[] AttackTicks = { 2, 2, 2, 2, 2, 2, 2, 3, 2, 2, 2 };
    private static readonly int[] Attack2Ticks = { 2, 2, 2, 2, 3, 2, 2, 2, 1, 2, 2, 2, 3, 3, 3, 3, 2, 2 };
    private static readonly int[] DeathTicks = { 3, 3, 3, 3, 3, 1, 3, 1, 1, 3 };
    // Frame gây sát thương (đếm từ 0): Attack frame 8 hàm cắn sập lại; Attack 2 frame 14 lao đầu xuống chạm đất.
    private const int AttackHitFrame = 7;
    private const int Attack2HitFrame = 13;

    // Độ cao pivot trên từng sheet: các frame đứng chạm đất ở cùng độ cao với đáy collider.
    private const float RunPivotY = 133f;
    private const float AttackPivotY = 155f;
    private const float Attack2PivotY = 158f;
    private const float DeathPivotY = 153f;
    // Chưa có hình idle: Idle giữ frame 9 của run (đếm từ 1), frame có cả chân trước và chân sau chạm đất.
    private const int IdleFrame = 8;
    // Thân từ mũi tới mông, từ mặt đất (y = 61) tới lưng.
    private static readonly Vector2 BodyPixels = new Vector2(250f, 144f);
    private const float Scale = 3f;
    // Trước mặt Player, ngoài SightRange (6) để lúc vào game nó đang đứng / tuần tra.
    private const float SpawnDistance = 11f;

    public static bool IsSmall(GameObject go)
    {
        var animator = go.GetComponent<Animator>();
        return animator != null && animator.runtimeAnimatorController != null
               && animator.runtimeAnimatorController.name == ObjectName;
    }

    [MenuItem("Tools/Enemy AI/Build Small Enemy")]
    private static void Build()
    {
        var run = SliceSheet("run", RunFrames, RunPivotY);
        var idle = WriteClip("SmallEnemy_Idle", new[] { run[IdleFrame] }, new[] { 1 }, true);
        var move = WriteClip("SmallEnemy_Move", run, RunTicks, true);
        var attack = WriteClip("SmallEnemy_Attack", SliceSheet("atk1", AttackFrames, AttackPivotY), AttackTicks, false, AttackHitFrame);
        var attack2 = WriteClip("SmallEnemy_Attack_2", SliceSheet("atk2", Attack2Frames, Attack2PivotY), Attack2Ticks, false, Attack2HitFrame);
        var death = WriteClip("SmallEnemy_Death", SliceSheet("death", DeathFrames, DeathPivotY), DeathTicks, false);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        // State đầu tiên là state mặc định.
        EnsureState(controller, "SmallEnemy_Idle", idle);
        EnsureState(controller, "SmallEnemy_Move", move);
        EnsureState(controller, "SmallEnemy_Attack", attack);
        EnsureState(controller, "SmallEnemy_Attack_2", attack2);
        EnsureState(controller, "SmallEnemy_Death", death);
        if (controller.layers[0].stateMachine.states.All(s => s.state.name != "SmallEnemy_Hurt"))
            EnsureState(controller, "SmallEnemy_Hurt", idle);
        AssetDatabase.SaveAssets();

        var enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include)
            .Select(e => e.gameObject).Where(IsSmall).ToArray();
        if (enemies.Length == 0)
            enemies = new[] { CreateObject(controller, run[IdleFrame]) };
        foreach (var go in enemies)
            Configure(go, death.length);
        Debug.Log($"[SmallEnemyBuilder] Đã cập nhật sprite, clip và {enemies.Length} SmallEnemy trong scene.");
    }

    // Phần builder quản lý trên object: tên state, thời gian Death, vùng đánh và cây hành vi.
    private static void Configure(GameObject go, float deathLength)
    {
        var health = go.GetComponent<EnemyHealth>();
        SetStrings(health, ("idleState", "SmallEnemy_Idle"), ("hurtState", "SmallEnemy_Hurt"), ("deathState", "SmallEnemy_Death"));
        var so = new SerializedObject(health);
        so.FindProperty("deathDuration").floatValue = deathLength;
        so.ApplyModifiedProperties();

        var anim = go.GetComponent<EnemyAnimation>();
        SetStrings(anim, ("idleState", "SmallEnemy_Idle"), ("moveState", "SmallEnemy_Move"));
        so = new SerializedObject(anim);
        var oneShot = so.FindProperty("oneShotStates");
        string[] states = { "SmallEnemy_Attack", "SmallEnemy_Attack_2", "SmallEnemy_Hurt", "SmallEnemy_Death" };
        oneShot.arraySize = states.Length;
        for (int i = 0; i < states.Length; i++)
            oneShot.GetArrayElementAtIndex(i).stringValue = states[i];
        so.ApplyModifiedProperties();
#if GRAPH_DESIGNER
        EnemyTreeBuilder.BuildFor(go, true);
#endif
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    private static GameObject CreateObject(AnimatorController controller, Sprite sprite)
    {
        var go = new GameObject(ObjectName);
        Undo.RegisterCreatedObjectUndo(go, "Build Small Enemy");
        go.transform.localScale = Vector3.one * Scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = true; // hình gốc quay mặt sang trái
        sr.sortingOrder = 3;
        go.AddComponent<Animator>().runtimeAnimatorController = controller;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = BodyPixels / sprite.pixelsPerUnit * (sprite.rect.width / RunFrames[IdleFrame].rect.width);
        // Pivot nằm giữa thân. Phải đặt rõ: Unity tự lấy offset theo sprite (tính cả đuôi) nên lệch ra sau.
        box.offset = Vector2.zero;
        box.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Resources/Physics/NoFriction.physicsMaterial2D");

        go.AddComponent<EnemyHealth>();
        go.AddComponent<EnemyAttack>();
        go.AddComponent<EnemyAnimation>();

        PlaceOnGround(go.transform, box.size.y * Scale / 2f);
        Scene02LightingBuilder.SetupCharacterCollider(go);
        Selection.activeGameObject = go;
        Debug.Log($"[SmallEnemyBuilder] Đã tạo {ObjectName} tại {go.transform.position}.", go);
        return go;
    }

    private static void PlaceOnGround(Transform t, float halfHeight)
    {
        var player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null)
            return;
        Physics2D.SyncTransforms();
        Vector2 from = player.transform.position + new Vector3(SpawnDistance, 1f);
        var hit = Physics2D.Raycast(from, Vector2.down, 20f, LayerMask.GetMask("Ground", "GroundBelow"));
        t.position = hit.collider != null ? hit.point + Vector2.up * (halfHeight + 0.02f) : from;
    }

    private static void SetStrings(Component c, params (string field, string value)[] values)
    {
        var so = new SerializedObject(c);
        foreach (var (field, value) in values)
            so.FindProperty(field).stringValue = value;
        so.ApplyModifiedProperties();
    }

    // Trả về sprite theo thứ tự frame.
    private static Sprite[] SliceSheet(string sheet, (Rect rect, float pivotX)[] frames, float pivotY)
    {
        string path = SpriteFolder + sheet + ".png";
        var src = (TextureImporter)AssetImporter.GetAtPath(ImportTemplate);
        var dst = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        src.ReadTextureSettings(settings);
        dst.SetTextureSettings(settings);
        dst.maxTextureSize = src.maxTextureSize;
        dst.textureCompression = src.textureCompression;
        foreach (var platform in new[] { "Standalone", "Android", "iPhone" })
            dst.SetPlatformTextureSettings(src.GetPlatformTextureSettings(platform));
        dst.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(dst);
        provider.InitSpriteEditorDataProvider();
        // Giữ spriteID của slice đã có để clip không mất tham chiếu.
        var old = provider.GetSpriteRects();
        var rects = frames.Select((f, i) =>
        {
            string name = $"{sheet}_{i}";
            var same = old.FirstOrDefault(r => r.name == name);
            return new SpriteRect
            {
                name = name,
                rect = f.rect,
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(f.pivotX / f.rect.width, (pivotY - f.rect.y) / f.rect.height),
                spriteID = same != null ? same.spriteID : GUID.Generate(),
            };
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        dst.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return rects.Select(r => sprites[r.name]).ToArray();
    }

    // ticks: số nhịp giữ mỗi frame. hitFrame: frame (đếm từ 0) gọi AttackHit, -1 là không có.
    private static AnimationClip WriteClip(string name, Sprite[] sprites, int[] ticks, bool loop, int hitFrame = -1)
    {
        string path = Folder + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        var keys = sprites
            .Select((s, i) => new ObjectReferenceKeyframe { time = ticks.Take(i).Sum() / FrameRate, value = s }).ToList();
        // Unity giữ key cuối đúng 1 nhịp: frame cuối dài hơn thì thêm key ở nhịp chót cho clip đủ độ dài.
        if (ticks[ticks.Length - 1] > 1)
            keys.Add(new ObjectReferenceKeyframe { time = (ticks.Sum() - 1) / FrameRate, value = sprites[sprites.Length - 1] });
        clip.frameRate = FrameRate;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, hitFrame < 0
            ? new AnimationEvent[0]
            : new[] { new AnimationEvent { functionName = "AttackHit", time = ticks.Take(hitFrame).Sum() / FrameRate } });
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void EnsureState(AnimatorController controller, string name, AnimationClip clip)
    {
        var machine = controller.layers[0].stateMachine;
        var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? machine.AddState(name);
        state.motion = clip;
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(controller);
    }
}
