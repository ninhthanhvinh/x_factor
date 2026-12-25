using System.Collections.Generic;
using UnityEngine;

// Gắn lên NPC (đặt gốc object ở chân NPC). Player đứng gần thì DialogueUI hiện dấu A trên đầu, bấm A để thoại.
public class NpcTalk : MonoBehaviour
{
    [Tooltip("Khung thoại riêng của nhân vật này, nằm trong UI/Dialogue/Panel. Chữ chạy vào TMP_Text con của khung.")]
    [SerializeField] private GameObject frame;
    [Tooltip("Các câu thoại, hiện lần lượt mỗi lần bấm A.")]
    [SerializeField, TextArea(2, 4)] private string[] lines;
    [Tooltip("Khoảng cách tối đa (ngang, dọc) tới player để nói chuyện được.")]
    [SerializeField] private Vector2 talkRange = new Vector2(1.5f, 2f);
    [Tooltip("Vị trí dấu A so với chân NPC.")]
    [SerializeField] private Vector2 promptOffset = new Vector2(0f, 3.9f);

    private static readonly List<NpcTalk> active = new List<NpcTalk>();

    public GameObject Frame => frame;
    public string[] Lines => lines;
    public Vector3 PromptPosition => transform.position + (Vector3)promptOffset;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    // NPC gần nhất đang trong tầm nói chuyện, null nếu không có.
    public static NpcTalk FindInRange(Vector2 player)
    {
        NpcTalk nearest = null;
        float best = float.MaxValue;
        foreach (var npc in active)
        {
            Vector2 d = player - (Vector2)npc.transform.position;
            if (npc.frame == null || npc.lines.Length == 0
                || Mathf.Abs(d.x) > npc.talkRange.x || Mathf.Abs(d.y) > npc.talkRange.y || d.sqrMagnitude >= best)
                continue;
            best = d.sqrMagnitude;
            nearest = npc;
        }
        return nearest;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, talkRange * 2f);
        Gizmos.DrawWireSphere(PromptPosition, 0.25f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => active.Clear();
}
