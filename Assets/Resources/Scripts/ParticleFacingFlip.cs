using UnityEngine;

// Gắn trên VFX particle con của nhân vật 2D (ví dụ vfx_e_attack1/2 dưới Enemy).
// Particle Billboard không lật theo rotation Y 180 của cha, nên mỗi lần VFX được bật (clip bật GameObject)
// thì lật flip.x / flipRotation theo hướng mặt hiện tại (Facing2D), giống Player.SetFacing, rồi phát lại từ đầu.
public class ParticleFacingFlip : MonoBehaviour
{
    // Prefab VFX của Phong Design vẽ sẵn cho nhân vật quay mặt sang trái (như ảnh gốc của enemy).
    private const float AuthoredFacing = -1f;

    private ParticleSystem root;
    private ParticleSystem[] systems;
    private ParticleSystemRenderer[] renderers;
    private Vector3[] baseFlip;
    private float[] baseFlipRotation;

    private void Awake()
    {
        root = GetComponent<ParticleSystem>();
        systems = GetComponentsInChildren<ParticleSystem>(true);
        renderers = new ParticleSystemRenderer[systems.Length];
        baseFlip = new Vector3[systems.Length];
        baseFlipRotation = new float[systems.Length];
        for (int i = 0; i < systems.Length; i++)
        {
            renderers[i] = systems[i].GetComponent<ParticleSystemRenderer>();
            baseFlip[i] = renderers[i].flip;
            baseFlipRotation[i] = systems[i].main.flipRotation;
        }
    }

    private void OnEnable()
    {
        bool mirrored = Mathf.Sign(Facing2D.Get(transform)) != AuthoredFacing;
        for (int i = 0; i < systems.Length; i++)
        {
            Vector3 flip = baseFlip[i];
            if (mirrored) flip.x = 1f - flip.x;
            renderers[i].flip = flip;

            var main = systems[i].main;
            main.flipRotation = mirrored ? 1f - baseFlipRotation[i] : baseFlipRotation[i];
        }
        // flipRotation chỉ áp cho hạt phát ra sau khi đặt: xóa hạt có thể đã phát lúc bật rồi phát lại.
        if (root != null)
        {
            root.Clear(true);
            root.Play(true);
        }
    }
}
