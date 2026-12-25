using System.Collections.Generic;
using UnityEngine;

// Chọn anim Idle / Move theo vận tốc ngang (Chase2D, Patrol2D đặt vận tốc qua Rigidbody2D).
// Không chen vào khi Attack (do behavior tree chạy) hoặc Hurt (do EnemyHealth chạy) chưa diễn xong.
// Cũng phát âm thanh theo state đang chạy (đi, đánh); tiếng trúng đòn do EnemyHealth phát.
[RequireComponent(typeof(Animator))]
public class EnemyAnimation : MonoBehaviour
{
    [SerializeField] private string idleState = "Enemy_Idle";
    [SerializeField] private string moveState = "Enemy_Move";
    [SerializeField] private string[] oneShotStates = { "Enemy_Attack", "Enemy_Attack_2", "Enemy_Attack_3", "Enemy_Hurt" };
    [Tooltip("Vận tốc ngang tối thiểu để tính là đang đi.")]
    [SerializeField] private float moveThreshold = 0.05f;

    [Tooltip("Âm lượng tiếng đi (lặp liên tục nên để nhỏ hơn tiếng đánh).")]
    [Range(0f, 1f)]
    [SerializeField] private float moveVolume = 0.4f;

    private Animator animator;
    private Rigidbody2D rb;
    private EnemyHealth health;
    private AudioSource audioSource;
    private readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
    private int soundState;
    private float soundTime;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();

        // Nhỏ dần theo khoảng cách. Camera (AudioListener) ở z = -20 nên tính cả 20 đơn vị đó:
        // giữa màn hình nghe rõ nhất, mép màn hình khoảng 70%, xa hơn ~22 đơn vị thì im.
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 20f;
        audioSource.maxDistance = 30f;

        clips[Animator.StringToHash(moveState)] = GameAudio.Load(moveState);
        foreach (var state in oneShotStates)
            clips[Animator.StringToHash(state)] = GameAudio.Load(state);
    }

    // Đổi state (hoặc state đánh chạy lại từ đầu) thì dừng tiếng cũ, phát tiếng của state mới.
    private void UpdateSound(AnimatorStateInfo info)
    {
        audioSource.mute = !GameSettings.Sfx || Time.timeScale == 0f;

        bool changed = info.shortNameHash != soundState || info.normalizedTime < soundTime;
        soundState = info.shortNameHash;
        soundTime = info.normalizedTime;
        if (!changed)
            return;

        bool moving = info.IsName(moveState);
        clips.TryGetValue(soundState, out AudioClip clip);
        audioSource.Stop();
        audioSource.clip = health != null && health.IsHurt ? null : clip;
        audioSource.loop = moving;
        if (audioSource.clip != null)
        {
            audioSource.volume = moving ? moveVolume : GameAudio.Volume(clip.name);
            audioSource.Play();
        }
    }

    private void LateUpdate()
    {
        var info = animator.GetCurrentAnimatorStateInfo(0);
        UpdateSound(info);
        foreach (var state in oneShotStates)
        {
            if (info.IsName(state) && info.normalizedTime < 1f)
                return;
        }

        bool moving = rb != null && Mathf.Abs(rb.linearVelocityX) > moveThreshold;
        string target = moving ? moveState : idleState;
        if (!info.IsName(target))
            animator.Play(target, 0, 0f);
    }
}
