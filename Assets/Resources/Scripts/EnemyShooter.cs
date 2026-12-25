using UnityEngine;

// Đòn bắn đạn (Enemy_Attack_3): Player ở trong tầm bắn, trước hay sau lưng đều tính, thì behavior tree cho enemy đứng im và diễn đòn.
// Shoot được gọi từ Animation Event ở frame nhả đạn: quay mặt về phía Player rồi bắn cầu vồng vào vị trí Player đúng lúc đó (đạn không đuổi theo).
// Đường bay bị đất/tường chắn thì không ra đòn.
public class EnemyShooter : MonoBehaviour
{
    [SerializeField] private EnemyProjectile projectilePrefab;
    [Tooltip("Điểm đạn bay ra (miệng), tọa độ local của enemy (x dương = phía trước mặt). Tự lật khi enemy quay mặt.")]
    [SerializeField] private Vector2 muzzleOffset = new Vector2(1f, 0.1f);
    [Tooltip("Tầm bắn (đơn vị world): hộp có tâm ở enemy, phủ đều hai phía trái và phải.")]
    [SerializeField] private Vector2 range = new Vector2(16f, 8f);

    // Thời điểm được bắn tiếp theo; ShootAttack2D đặt khi bắn xong.
    public float NextShootTime { get; set; }
    public bool Ready => Time.time >= NextShootTime;

    // target nằm trong tầm bắn và đường đạn tới đó không bị chắn.
    public bool CanShoot(GameObject target)
    {
        if (projectilePrefab == null)
            return false;
        foreach (var col in Physics2D.OverlapBoxAll(transform.position, range, 0f))
        {
            if (col.transform.IsChildOf(target.transform))
            {
                Vector2 aim = col.bounds.center;
                Vector2 muzzle = Muzzle(aim);
                // Đứng sát tường thì miệng có thể lọt vào trong tường: kiểm tra cả đoạn từ thân tới miệng.
                return Physics2D.Linecast(transform.position, muzzle, EnemyProjectile.GroundMask).collider == null
                       && projectilePrefab.IsPathClear(muzzle, aim);
            }
        }
        return false;
    }

    // Vị trí miệng khi enemy đã quay mặt về phía aim.
    private Vector2 Muzzle(Vector2 aim)
    {
        Vector2 offset = (Vector2)transform.TransformPoint(muzzleOffset) - (Vector2)transform.position;
        offset.x = Mathf.Abs(offset.x) * Mathf.Sign(aim.x - transform.position.x);
        return (Vector2)transform.position + offset;
    }

    public void Shoot()
    {
        var player = FindAnyObjectByType<Player>();
        if (player == null || projectilePrefab == null)
            return;
        // Ngắm vào giữa thân; tâm object của Player nằm ở dưới chân.
        Vector2 aim = player.GetComponent<Collider2D>().bounds.center;
        Facing2D.Set(transform, aim.x - transform.position.x);
        Instantiate(projectilePrefab, Muzzle(aim), Quaternion.identity).Launch(aim);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, range);
        Gizmos.DrawWireSphere(transform.TransformPoint(muzzleOffset), 0.15f);
    }
}
