using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Tools > Enemy AI > Build Animator:
//  - Ghi Enemy_Attack (Sprites/Enemy/0.png, có Animation Event "AttackHit"), Enemy_Attack_2 (mob1 atk2 - 001 rồi 002,
//    có event "AttackHit") và Enemy_Move (mob1 walk - 001 rồi 002) vào Animation/Enemy, thêm state cùng tên vào Enemy.controller
//    (giữ nguyên Enemy_Idle, Enemy_Hurt đang có). Sửa trên clip có sẵn nên GUID giữ nguyên.
//  - Sheet Attack 2 (tab Big mouse, cột SPRITE) chưa được cắt thì tự cắt theo cột trong suốt (xem SliceSheet),
//    import giống 0.png. Đã cắt rồi thì giữ nguyên slice.
//  - Với mọi enemy (object có EnemyHealth, trừ SmallEnemy) trong scene đang mở: gắn controller, EnemyAttack, EnemyAnimation,
//    lật sprite (flipX) vì hình gốc quay mặt sang trái, và bỏ khóa trục X của Rigidbody2D để đi được.
//  - Trước khi tạo clip, sửa slice của 3 sheet (xem FixSheet): gộp mẩu vụn do Automatic slice vào frame gần nhất,
//    và đặt pivot cùng một độ cao trên khung ảnh để các frame không nhấp nhô.
//  - Attack 3 (bắn đạn): xem BuildAttack3, có menu riêng.
public static class EnemyAnimatorBuilder
{
    private const string Folder = "Assets/Resources/Animation/Enemy/";
    private const string ControllerPath = Folder + "Enemy.controller";
    private const string AttackSheet = "Assets/Resources/Sprites/Enemy/0.png";
    private static readonly string[] MoveSheets =
    {
        "Assets/Resources/Sprites/Enemy/mob1 walk - 001.png",
        "Assets/Resources/Sprites/Enemy/mob1 walk - 002.png",
    };
    private static readonly string[] Attack2Sheets =
    {
        "Assets/Resources/Sprites/Enemy/mob1 atk2 - 001.png",
        "Assets/Resources/Sprites/Enemy/mob1 atk2 - 002.png",
    };
    private const float FrameRate = 12f;
    // Slice 0_6 là frame đầu có vệt chém.
    private const string AttackHitSprite = "0_6";
    // Attack 2 theo sheet: 24 fps, 17 frame, mặc định on twos; frame 8, 9, 10 on ones; frame 14 on threes (đếm từ 1). Dài 32/24 s.
    private const float Attack2FrameRate = 24f;
    private static readonly int[] Attack2Ticks = { 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2, 2, 3, 2, 2, 2 };
    // Frame 13 (đếm từ 1): cú vung vòng lớn về phía trước mặt, ngay trước frame 14 được giữ on threes.
    private const int Attack2HitFrame = 12;

    // Attack 3 (bắn đạn) chưa có sprite riêng: ghép tạm frame của sheet Attack 1, 24 fps. Lấy đà ở 0_4, 0_5 rồi há miệng nhả đạn ở 0_12.
    // Có sheet thật thì thay danh sách này.
    private static readonly (string sprite, int ticks)[] Attack3Frames =
    {
        ("0_1", 2), ("0_2", 3), ("0_3", 3), ("0_4", 3), ("0_5", 5), ("0_12", 6), ("0_13", 4), ("0_1", 2),
    };
    private const string Attack3ShootSprite = "0_12";
    private const string ProjectileSprite = "Assets/Resources/Sprites/Enemy/venom_projectile.png";
    private const string ProjectilePrefab = "Assets/Resources/Prefabs/EnemyProjectile.prefab";
    private const string SplashPrefab = "Assets/Resources/Prefabs/EnemyProjectileSplash.prefab";
    private const string VenomMaterial = "Assets/Phong Design/Textures/venom.mat";
    private static readonly string[] OneShotStates = { "Enemy_Attack", "Enemy_Attack_2", "Enemy_Attack_3", "Enemy_Hurt" };

    // VFX đòn đánh (Phong Design, PR #3). Theo video demo: VFX bùng ra trước mặt đúng frame AttackHit.
    // Mỗi enemy có một object con cho mỗi VFX (tắt sẵn); clip bật nó từ AttackHit trong một chu kỳ của prefab (0.3 s).
    private static readonly (string clip, string prefab)[] AttackVfx =
    {
        ("Enemy_Attack", "Assets/Phong Design/Prefabs/vfx_e_attack1.prefab"),
        ("Enemy_Attack_2", "Assets/Phong Design/Prefabs/vfx_e_attack2.prefab"),
    };
    // Toạ độ local của enemy (quay mặt phải khi rotation 0): trước mặt, ngang ngực.
    private static readonly Vector3 VfxOffset = new Vector3(1.5f, 0.2f, 0f);
    // Trước enemy (3) và player (4).
    private const int VfxSortingOrder = 5;

    [MenuItem("Tools/Enemy AI/Build Animator")]
    private static void Build()
    {
        FixSprites();

        var attackSprites = LoadSprites(AttackSheet);
        var moveSprites = MoveSheets.SelectMany(LoadSprites).ToArray();
        var attack2Sprites = Attack2Sheets.SelectMany(LoadSprites).ToArray();
        if (attackSprites.Length == 0 || moveSprites.Length == 0)
        {
            EditorUtility.DisplayDialog("Enemy AI", "Không tìm thấy sprite của Enemy_Attack hoặc Enemy_Move.", "OK");
            return;
        }
        if (attack2Sprites.Length != Attack2Ticks.Length)
        {
            EditorUtility.DisplayDialog("Enemy AI",
                $"Sheet Attack 2 có {attack2Sprites.Length} frame, cần {Attack2Ticks.Length}. Kiểm tra slice trong Sprite Editor.", "OK");
            return;
        }

        var attack = WriteClip("Enemy_Attack", attackSprites, false);
        int hitFrame = System.Array.FindIndex(attackSprites, s => s.name == AttackHitSprite);
        AnimationUtility.SetAnimationEvents(attack, new[]
        {
            new AnimationEvent { functionName = "AttackHit", time = Mathf.Max(hitFrame, 0) / FrameRate },
        });
        var move = WriteClip("Enemy_Move", moveSprites, true);
        var attack2 = WriteClip("Enemy_Attack_2", attack2Sprites, false, Attack2Ticks, Attack2FrameRate);
        AnimationUtility.SetAnimationEvents(attack2, new[]
        {
            new AnimationEvent { functionName = "AttackHit", time = Attack2Ticks.Take(Attack2HitFrame).Sum() / Attack2FrameRate },
        });

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        EnsureState(controller, "Enemy_Attack", attack);
        EnsureState(controller, "Enemy_Attack_2", attack2);
        EnsureState(controller, "Enemy_Move", move);
        AssetDatabase.SaveAssets();

        var enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(e => !SmallEnemyBuilder.IsSmall(e.gameObject)).ToArray();
        foreach (var enemy in enemies)
            SetupEnemy(enemy.gameObject, controller);
        AttachAttackVfx();
        BuildAttack3();

        Debug.Log($"[EnemyAnimatorBuilder] Enemy_Attack ({attackSprites.Length} frame), Enemy_Attack_2 ({attack2Sprites.Length} frame), "
                  + $"Enemy_Move ({moveSprites.Length} frame); "
                  + $"đã gắn vào {enemies.Length} enemy: {string.Join(", ", enemies.Select(e => e.name))}.");
    }

    // Tools > Enemy AI > Attach Attack VFX: chỉ làm phần VFX (không cắt lại sheet, không ghi lại sprite của clip).
    // Chạy lại được: VFX con đã có thì chỉ đặt lại vị trí/thứ tự vẽ.
    [MenuItem("Tools/Enemy AI/Attach Attack VFX")]
    private static void AttachAttackVfx()
    {
        var enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include)
            .Where(e => !SmallEnemyBuilder.IsSmall(e.gameObject)).ToArray();
        foreach (var (clipName, prefabPath) in AttackVfx)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + clipName + ".anim");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var hit = clip != null ? AnimationUtility.GetAnimationEvents(clip).FirstOrDefault(e => e.functionName == "AttackHit") : null;
            if (prefab == null || hit == null)
            {
                Debug.LogWarning($"[EnemyAnimatorBuilder] Bỏ qua VFX của {clipName}: thiếu {prefabPath} hoặc clip/event AttackHit.");
                continue;
            }

            // Bật GameObject đúng frame AttackHit, tắt sau một chu kỳ của prefab (prefab looping, để lâu sẽ phát lại).
            float duration = prefab.GetComponent<ParticleSystem>().main.duration;
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(hit.time, 1f),
                new Keyframe(Mathf.Min(hit.time + duration, clip.length), 0f));
            for (int i = 0; i < curve.length; i++)
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            for (int i = 0; i < curve.length; i++)
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            Undo.RecordObject(clip, "Attach Attack VFX");
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(prefab.name, typeof(GameObject), "m_IsActive"), curve);
            EditorUtility.SetDirty(clip);

            foreach (var enemy in enemies)
            {
                var vfx = enemy.transform.Find(prefab.name)?.gameObject;
                if (vfx == null)
                {
                    vfx = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemy.transform);
                    Undo.RegisterCreatedObjectUndo(vfx, "Attach Attack VFX");
                }
                Undo.RecordObject(vfx.transform, "Attach Attack VFX");
                vfx.transform.localPosition = VfxOffset;
                var renderer = vfx.GetComponent<ParticleSystemRenderer>();
                Undo.RecordObject(renderer, "Attach Attack VFX");
                renderer.sortingOrder = VfxSortingOrder;
                if (vfx.GetComponent<ParticleFacingFlip>() == null)
                    Undo.AddComponent<ParticleFacingFlip>(vfx);
                Undo.RecordObject(vfx, "Attach Attack VFX");
                vfx.SetActive(false);
                EditorSceneManager.MarkSceneDirty(enemy.gameObject.scene);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[EnemyAnimatorBuilder] Đã gắn VFX đòn đánh vào {enemies.Length} enemy: {string.Join(", ", enemies.Select(e => e.name))}.");
    }

    // Tools > Enemy AI > Build Attack 3: clip Enemy_Attack_3 (event "Shoot"), state, prefab đạn, và EnemyShooter trên mọi enemy lớn trong scene.
    // Prefab đạn hoặc EnemyShooter đã có thì giữ nguyên thông số. Nhánh AI nằm trong cây: chạy thêm Build Behavior Tree.
    [MenuItem("Tools/Enemy AI/Build Attack 3")]
    private static void BuildAttack3()
    {
        var sheet = LoadSprites(AttackSheet).ToDictionary(s => s.name);
        var clip = WriteClip("Enemy_Attack_3", Attack3Frames.Select(f => sheet[f.sprite]).ToArray(), false,
            Attack3Frames.Select(f => f.ticks).ToArray(), 24f);
        AnimationUtility.SetAnimationEvents(clip, new[]
        {
            new AnimationEvent
            {
                functionName = "Shoot",
                time = Attack3Frames.TakeWhile(f => f.sprite != Attack3ShootSprite).Sum(f => f.ticks) / 24f,
            },
        });
        EnsureState(AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath), "Enemy_Attack_3", clip);
        AssetDatabase.SaveAssets();

        var projectile = LoadOrCreateProjectile();
        var enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include)
            .Where(e => !SmallEnemyBuilder.IsSmall(e.gameObject)).ToArray();
        foreach (var enemy in enemies)
        {
            var shooter = enemy.GetComponent<EnemyShooter>();
            if (shooter == null)
                shooter = Undo.AddComponent<EnemyShooter>(enemy.gameObject);
            var so = new SerializedObject(shooter);
            so.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            so.ApplyModifiedProperties();
            SetOneShotStates(enemy.GetComponent<EnemyAnimation>());
            EditorSceneManager.MarkSceneDirty(enemy.gameObject.scene);
        }
        Debug.Log($"[EnemyAnimatorBuilder] Đã gắn Attack 3 vào {enemies.Length} enemy: {string.Join(", ", enemies.Select(e => e.name))}.");
    }

    private static EnemyProjectile LoadOrCreateProjectile()
    {
        var existing = AssetDatabase.LoadAssetAtPath<EnemyProjectile>(ProjectilePrefab);
        if (existing != null)
        {
            AssignSplash(existing);
            return existing;
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(ProjectileSprite);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 200f;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        var go = new GameObject("EnemyProjectile");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectileSprite);
        // Nọc tự phát sáng nên không nhận ánh sáng của map.
        sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        sr.sortingOrder = VfxSortingOrder;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.22f;
        col.offset = new Vector2(0.25f, 0f); // đầu giọt nọc
        go.AddComponent<EnemyProjectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, ProjectilePrefab);
        Object.DestroyImmediate(go);
        AssignSplash(prefab.GetComponent<EnemyProjectile>());
        return prefab.GetComponent<EnemyProjectile>();
    }

    // Prefab đạn chưa có hiệu ứng vỡ thì gắn EnemyProjectileSplash (chưa có thì tạo).
    private static void AssignSplash(EnemyProjectile projectile)
    {
        var so = new SerializedObject(projectile);
        var field = so.FindProperty("splashPrefab");
        if (field.objectReferenceValue != null)
            return;
        var splash = AssetDatabase.LoadAssetAtPath<GameObject>(SplashPrefab);
        if (splash == null)
            splash = CreateSplash();
        field.objectReferenceValue = splash;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // Hiệu ứng vỡ: một hạt chạy flipbook venom (Phong Design, 4x3 ô) từ ô thứ 5, lúc nọc chạm đất và văng ra, tới hết.
    // Gốc prefab là điểm chạm; hạt nằm lệch để chỗ nọc văng trong ô trùng với gốc.
    private static GameObject CreateSplash()
    {
        const float width = 3.5f;
        const float cellW = 336f, cellH = 189f;
        const float duration = 0.4f;
        var splashInCell = new Vector2(248f, 152f); // px, gốc ở góc trên trái của ô

        var root = new GameObject("EnemyProjectileSplash");
        var child = new GameObject("venom");
        child.transform.SetParent(root.transform);
        child.transform.localPosition = new Vector3(cellW / 2f - splashInCell.x, splashInCell.y - cellH / 2f, 0f) * (width / cellW);

        var ps = child.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = duration;
        main.startSpeed = 0f;
        main.startSize3D = true;
        main.startSizeX = width;
        main.startSizeY = width * cellH / cellW;
        main.startSizeZ = 1f;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var shape = ps.shape;
        shape.enabled = false;
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 4;
        sheet.numTilesY = 3;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 4f / 12f, 1f, 1f));

        var renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(VenomMaterial);
        renderer.alignment = ParticleSystemRenderSpace.Local; // để xoay Y 180 thì hình lật theo
        renderer.sortingOrder = VfxSortingOrder;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, SplashPrefab);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Idle/Move không được chen vào giữa các anim một lần này (enemy có sẵn trong scene còn lưu danh sách cũ).
    private static void SetOneShotStates(EnemyAnimation enemyAnimation)
    {
        var so = new SerializedObject(enemyAnimation);
        var states = so.FindProperty("oneShotStates");
        states.arraySize = OneShotStates.Length;
        for (int i = 0; i < OneShotStates.Length; i++)
            states.GetArrayElementAtIndex(i).stringValue = OneShotStates[i];
        so.ApplyModifiedProperties();
    }

    private static void SetupEnemy(GameObject go, AnimatorController controller)
    {
        var animator = go.GetComponent<Animator>();
        Undo.RecordObject(animator, "Build Enemy Animator");
        animator.runtimeAnimatorController = controller;

        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Undo.RecordObject(sr, "Build Enemy Animator");
            sr.flipX = true;
        }

        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            Undo.RecordObject(rb, "Build Enemy Animator");
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (go.GetComponent<EnemyAttack>() == null)
            Undo.AddComponent<EnemyAttack>(go);
        var enemyAnimation = go.GetComponent<EnemyAnimation>();
        if (enemyAnimation == null)
            enemyAnimation = Undo.AddComponent<EnemyAnimation>(go);
        SetOneShotStates(enemyAnimation);

        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    // Ba sheet cao bằng nhau (1117 px) và đứng trên cùng một mặt đất trong khung ảnh, nên pivot đặt ở cùng độ cao
    // trên khung: lấy tâm của 0_0 (frame Idle đầu tiên) để Idle giữ nguyên vị trí như cũ. Pivot ngang giữ ở giữa slice.
    private static void FixSprites()
    {
        var idleRect = GetProvider(AttackSheet).GetSpriteRects().First(r => r.name == "0_0").rect;
        float pivotY = idleRect.y + idleRect.height / 2f;

        FixSheet(AttackSheet, pivotY, false);
        foreach (var sheet in MoveSheets)
            FixSheet(sheet, pivotY, true);
        foreach (var sheet in Attack2Sheets)
        {
            SliceSheet(sheet);
            MatchPixelsPerUnit(sheet);
            FixSheet(sheet, pivotY, true);
        }
    }

    // Sheet đã được Unity cắt sẵn thì SliceSheet bỏ qua bước import, sheet giữ PPU mặc định 100 (0.png là 512)
    // làm enemy to gấp ~5 lần khi đánh Attack 2: ép cùng PPU với 0.png.
    private static void MatchPixelsPerUnit(string path)
    {
        var src = (TextureImporter)AssetImporter.GetAtPath(AttackSheet);
        var dst = (TextureImporter)AssetImporter.GetAtPath(path);
        if (Mathf.Approximately(dst.spritePixelsPerUnit, src.spritePixelsPerUnit))
            return;
        dst.spritePixelsPerUnit = src.spritePixelsPerUnit;
        dst.SaveAndReimport();
    }

    // Sheet mới chưa có slice: import giống 0.png (Multiple, 512 PPU, cùng nén và cỡ tối đa), rồi cắt mỗi dải cột
    // có pixel không trong suốt thành một slice (frame trong sheet xếp ngang, cách nhau bằng cột trống).
    // Bỏ chấm vụn hẹp hơn MinFrameWidth (sheet Attack 2 có 3 chấm 4 px): gộp vào frame sẽ kéo lệch tâm slice, frame bị nhảy ngang.
    private const int MinFrameWidth = 16;
    private static void SliceSheet(string path)
    {
        if (GetProvider(path).GetSpriteRects().Length > 0)
            return;

        var src = (TextureImporter)AssetImporter.GetAtPath(AttackSheet);
        var dst = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        src.ReadTextureSettings(settings);
        dst.SetTextureSettings(settings);
        dst.maxTextureSize = src.maxTextureSize;
        dst.textureCompression = src.textureCompression;
        foreach (var platform in new[] { "Standalone", "Android", "iPhone" })
            dst.SetPlatformTextureSettings(src.GetPlatformTextureSettings(platform));
        dst.SaveAndReimport();

        // Đọc PNG gốc (texture đã import có thể bị thu nhỏ và không đọc được pixel). Hàng 0 là đáy ảnh, giống tọa độ slice.
        var tex = new Texture2D(2, 2);
        tex.LoadImage(System.IO.File.ReadAllBytes(path));
        var pixels = tex.GetPixels32();
        int w = tex.width, h = tex.height;
        Object.DestroyImmediate(tex);

        var rects = new System.Collections.Generic.List<SpriteRect>();
        string baseName = System.IO.Path.GetFileNameWithoutExtension(path).Replace(" ", "");
        int x = 0;
        while (x < w)
        {
            if (!ColumnOpaque(pixels, w, h, x)) { x++; continue; }
            int x0 = x;
            while (x < w && ColumnOpaque(pixels, w, h, x))
                x++;
            if (x - x0 < MinFrameWidth)
                continue;
            int yMin = h, yMax = -1;
            for (int y = 0; y < h; y++)
                for (int cx = x0; cx < x; cx++)
                    if (pixels[y * w + cx].a > 8) { yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y); break; }
            rects.Add(new SpriteRect
            {
                name = $"{baseName}_{rects.Count}",
                rect = new Rect(x0, yMin, x - x0, yMax - yMin + 1),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = GUID.Generate(),
            });
        }

        var provider = GetProvider(path);
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        ((AssetImporter)provider.targetObject).SaveAndReimport();
    }

    private static bool ColumnOpaque(Color32[] pixels, int w, int h, int x)
    {
        for (int y = 0; y < h; y++)
            if (pixels[y * w + x].a > 8)
                return true;
        return false;
    }

    // merge: slice nhỏ hơn 1/4 slice lớn nhất là mẩu vụn của Automatic slice, gộp vào frame gần nhất theo trục X.
    // Giữ nguyên tên slice (tên do Automatic slice đặt không theo thứ tự trái → phải; LoadSprites xếp theo vị trí).
    private static void FixSheet(string path, float pivotY, bool merge)
    {
        var provider = GetProvider(path);
        var rects = provider.GetSpriteRects();

        if (merge)
        {
            float maxArea = rects.Max(r => r.rect.width * r.rect.height);
            var frames = rects.Where(r => r.rect.width * r.rect.height >= maxArea / 4f).OrderBy(r => r.rect.x).ToArray();
            foreach (var bit in rects.Except(frames))
            {
                var nearest = frames.OrderBy(f => GapX(f.rect, bit.rect)).First();
                nearest.rect = Union(nearest.rect, bit.rect);
            }
            rects = frames;
        }

        foreach (var r in rects)
        {
            r.alignment = SpriteAlignment.Custom;
            r.pivot = new Vector2(0.5f, (pivotY - r.rect.y) / r.rect.height);
        }

        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        ((AssetImporter)provider.targetObject).SaveAndReimport();
    }

    private static ISpriteEditorDataProvider GetProvider(string path)
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(AssetImporter.GetAtPath(path));
        provider.InitSpriteEditorDataProvider();
        return provider;
    }

    // Khoảng cách ngang từ tâm mẩu vụn b tới frame a (0 nếu tâm nằm trong frame).
    private static float GapX(Rect a, Rect b)
    {
        return Mathf.Max(0f, Mathf.Max(a.xMin - b.center.x, b.center.x - a.xMax));
    }

    private static Rect Union(Rect a, Rect b)
    {
        return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    }

    private static Sprite[] LoadSprites(string path)
    {
        // Xếp theo vị trí trên sheet (trái → phải), không theo tên slice.
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => s.rect.x)
            .ToArray();
    }

    // ticks: số nhịp mỗi frame được giữ ở frameRate (on twos = 2). Bỏ trống thì mỗi frame 1 nhịp ở FrameRate.
    private static AnimationClip WriteClip(string name, Sprite[] sprites, bool loop, int[] ticks = null, float frameRate = FrameRate)
    {
        string path = Folder + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        // Thêm 1 key lặp lại frame cuối để frame cuối cũng được hiện đủ một frame.
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        int tick = 0;
        for (int i = 0; i < sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = tick / frameRate, value = sprites[i] };
            tick += ticks != null ? ticks[i] : 1;
        }
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = tick / frameRate, value = sprites[sprites.Length - 1] };

        Undo.RecordObject(clip, "Build Enemy Animator");
        clip.frameRate = frameRate;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Code gọi animator.Play(tên state) nên chỉ cần state đúng tên, không cần transition.
    private static void EnsureState(AnimatorController controller, string name, AnimationClip clip)
    {
        var machine = controller.layers[0].stateMachine;
        var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
        if (state == null)
        {
            Undo.RecordObject(machine, "Add Enemy State");
            state = machine.AddState(name);
        }
        state.motion = clip;
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(controller);
    }
}
