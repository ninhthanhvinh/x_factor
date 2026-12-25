using UnityEngine;

// Vùng đánh của enemy. AttackHit được gọi từ Animation Event ở frame chém của Enemy_Attack / Enemy_Attack_2
// (EnemyAnimatorBuilder gắn sẵn event). Player trong vùng đánh bị trúng 1 lần mỗi event.
// Behavior tree dùng IsInReach (cùng vùng đánh) để quyết định khi nào ra đòn.
public class EnemyAttack : MonoBehaviour
{
    // Vệt chém ở các frame 0_6..0_10 vươn ra khoảng 2 đơn vị phía trước tâm enemy (sprite ~1380 px, 512 PPU, scale 1.5).
    // Vùng đánh phủ từ ~0.3 tới ~2.1 đơn vị phía trước, cao ±1.1 quanh tâm.
    public static readonly Vector2 DefaultOffset = new Vector2(0.8f, 0f);
    public static readonly Vector2 DefaultSize = new Vector2(1.8f, 2.2f);

    [Tooltip("Tâm vùng đánh, tọa độ local của enemy (x dương = phía trước mặt). Tự lật khi enemy quay mặt.")]
    [SerializeField] private Vector2 hitboxOffset = DefaultOffset;
    [Tooltip("Kích thước vùng đánh (đơn vị world).")]
    [SerializeField] private Vector2 hitboxSize = DefaultSize;

    // Thời điểm được ra đòn tiếp theo; PlayAttack2D đặt khi đánh xong (thời gian nghỉ giữa các đòn).
    public float NextAttackTime { get; set; }
    public bool Ready => Time.time >= NextAttackTime;

    public void AttackHit()
    {
        foreach (var col in Physics2D.OverlapBoxAll(transform.TransformPoint(hitboxOffset), hitboxSize, 0f))
        {
            var player = col.GetComponentInParent<Player>();
            if (player != null)
            {
                player.TakeHit();
                return;
            }
        }
    }

    // target có collider nào nằm trong vùng đánh không.
    public bool IsInReach(GameObject target)
    {
        foreach (var col in Physics2D.OverlapBoxAll(transform.TransformPoint(hitboxOffset), hitboxSize, 0f))
        {
            if (col.transform.IsChildOf(target.transform))
                return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.TransformPoint(hitboxOffset), hitboxSize);
    }
}
