using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Tools > Animation > Build Player Death: tạo Player_Death (không lặp, 24 fps) từ mọi slice của 4 sheet
// Sprites/Player/Death/DEATH - 001..004 (sheet 001 → 004, trong mỗi sheet xếp trái → phải theo vị trí slice, không theo tên)
// và thêm state Player_Death vào Player.controller. Giữ nguyên pivot đã chỉnh trong Sprite Editor.
// Nhịp theo note của tab "8 anim" (Google Sheet): mỗi khung giữ 2 nhịp, riêng khung 2 giữ 3 nhịp, đứng ở khung cuối.
public static class PlayerDeathAnimBuilder
{
    const string SheetFormat = "Assets/Resources/Sprites/Player/Death/DEATH - 00{0}.png";
    const int SheetCount = 4;
    const string ClipPath = "Assets/Resources/Animation/Player/Player_Death.anim";
    const string ControllerPath = "Assets/Resources/Animation/Player/Player.controller";
    const float FrameRate = 24f;
    // Sheet Death là bản thu nhỏ của khung gốc (canvas cao 749 px thay vì 2000 px như các anim khác, PPU 512).
    const float PixelsPerUnit = 512f * 749f / 2000f;

    [MenuItem("Tools/Animation/Build Player Death")]
    public static void Build()
    {
        var sheets = Enumerable.Range(1, SheetCount).Select(i => string.Format(SheetFormat, i)).ToArray();
        foreach (var sheet in sheets)
        {
            var importer = AssetImporter.GetAtPath(sheet) as TextureImporter;
            if (importer == null || Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
                continue;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.SaveAndReimport();
        }
        var sprites = sheets.SelectMany(sheet => AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>()
                .OrderBy(s => s.rect.x))
            .ToArray();
        if (sprites.Length == 0)
        {
            EditorUtility.DisplayDialog("Animation", "Không tìm thấy sprite trong Sprites/Player/Death.", "OK");
            return;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ClipPath);
        }

        // Thêm 1 key lặp lại frame cuối để frame cuối cũng được hiện đủ một frame.
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        int tick = 0;
        for (int i = 0; i < sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = tick / FrameRate, value = sprites[i] };
            tick += i == 1 ? 3 : 2;
        }
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = tick / FrameRate, value = sprites[sprites.Length - 1] };

        Undo.RecordObject(clip, "Build Player Death");
        clip.frameRate = FrameRate;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null)
        {
            var machine = controller.layers[0].stateMachine;
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Player_Death");
            if (state == null)
            {
                Undo.RecordObject(machine, "Add Player Death State");
                state = machine.AddState("Player_Death");
            }
            state.motion = clip;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(controller);
        }
        else
            Debug.LogWarning($"[PlayerDeathAnimBuilder] Không tìm thấy {ControllerPath}, chưa thêm state.");

        AssetDatabase.SaveAssets();
        Debug.Log($"[PlayerDeathAnimBuilder] Đã tạo Player_Death ({sprites.Length} frame, {tick / FrameRate:0.##}s).");
    }
}
