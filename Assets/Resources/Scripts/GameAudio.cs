using UnityEngine;

// Âm thanh hiệu ứng nằm ở Resources/Audio, tên file = tên state trong Animator (vd. Player_Dash, Enemy_Attack).
// Thêm hoặc thay âm thanh thì chỉ cần thay file cùng tên; không có file thì im lặng.
// Công tắc "Hiệu ứng âm thanh" (GameSettings.Sfx) chặn ở đây; âm lượng tổng do AudioListener.volume lo.
public static class GameAudio
{
    public static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

    // Âm lượng riêng của file ghi to hơn tiếng chém của Player, hạ về ngang nhau (đo ở đầu ra trong Play mode).
    public static float Volume(string name)
    {
        switch (name)
        {
            case "Enemy_Attack": return 0.45f;
            case "Enemy_Attack_2": return 0.42f;
            case "Enemy_Hurt":
            case "SmallEnemy_Hurt": return 0.5f;
            default: return 1f;
        }
    }

    public static void Play(AudioSource source, string name)
    {
        AudioClip clip = Load(name);
        if (GameSettings.Sfx && clip != null)
            source.PlayOneShot(clip);
    }

    // Phát tách khỏi object, để enemy bị tắt khi chết không cắt mất âm thanh.
    public static void PlayDetached(string name)
    {
        AudioClip clip = Load(name);
        if (GameSettings.Sfx && clip != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, Volume(name));
    }
}
