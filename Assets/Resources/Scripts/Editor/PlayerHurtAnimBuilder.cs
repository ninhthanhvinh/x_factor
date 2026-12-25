using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Tools > Animation > Build Player Hurt: tạo Player_Hurt (không lặp, 12 fps) từ sheet Sprites/Player/HURT- 00
// (2 slice, theo thứ tự tên, mỗi slice giữ 2 frame giống Enemy_Hurt) và thêm state Player_Hurt vào Player.controller.
// Slice đã đặt pivot giữa-đáy như sprite Idle nên chân nhân vật không nhảy khi chuyển anim.
public static class PlayerHurtAnimBuilder
{
    const string SheetPath = "Assets/Resources/Sprites/Player/HURT- 00.png";
    const string ClipPath = "Assets/Resources/Animation/Player/Player_Hurt.anim";
    const string ControllerPath = "Assets/Resources/Animation/Player/Player.controller";
    const float FrameRate = 12f;
    const int FramesPerSprite = 2;

    [MenuItem("Tools/Animation/Build Player Hurt")]
    public static void Build()
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (sprites.Length == 0)
        {
            EditorUtility.DisplayDialog("Animation", $"Không tìm thấy sprite trong {SheetPath}.", "OK");
            return;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ClipPath);
        }

        // Thêm 1 key lặp lại sprite cuối để sprite cuối cũng được giữ đủ FramesPerSprite frame.
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * FramesPerSprite / FrameRate, value = sprites[i] };
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length * FramesPerSprite / FrameRate, value = sprites[sprites.Length - 1] };

        Undo.RecordObject(clip, "Build Player Hurt");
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
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Player_Hurt");
            if (state == null)
            {
                Undo.RecordObject(machine, "Add Player Hurt State");
                state = machine.AddState("Player_Hurt");
            }
            state.motion = clip;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(controller);
        }
        else
            Debug.LogWarning($"[PlayerHurtAnimBuilder] Không tìm thấy {ControllerPath}, chưa thêm state.");

        AssetDatabase.SaveAssets();
        Debug.Log($"[PlayerHurtAnimBuilder] Đã tạo Player_Hurt ({sprites.Length} sprite, {sprites.Length * FramesPerSprite / FrameRate:0.##}s).");
    }
}
