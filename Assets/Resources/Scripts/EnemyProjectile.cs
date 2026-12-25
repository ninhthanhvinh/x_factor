using UnityEngine;

// Đạn của enemy (EnemyShooter bắn ra): bay cầu vồng (parabol) qua đúng điểm ngắm rồi rơi tiếp.
// Trúng Player thì gây 1 đòn. Trúng Player hoặc chạm đất/tường thì vỡ (hiệu ứng splashPrefab, âm thanh Resources/Audio/Enemy_Projectile_Hit).
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Tooltip("Đỉnh cầu vồng cao hơn điểm cao nhất giữa miệng enemy và điểm ngắm bao nhiêu (đơn vị).")]
    [SerializeField] private float arcHeight = 1.5f;
    [Tooltip("Gia tốc rơi của đạn (đơn vị/giây²). Càng lớn đạn bay càng nhanh, hình cầu vồng không đổi.")]
    [SerializeField] private float gravity = 25f;
    [Tooltip("Thời gian tồn tại tối đa (giây).")]
    [SerializeField] private float lifetime = 3f;

    [Tooltip("Hiệu ứng vỡ, vẽ cho đạn bay sang phải; tự lật khi đạn bay sang trái.")]
    [SerializeField] private GameObject splashPrefab;

    private const float SplashLifetime = 1f;
    private const int PathSteps = 16;

    public static int GroundMask => LayerMask.GetMask("Ground", "GroundBelow");

    private Rigidbody2D rb;
    private Vector2 velocity;
    private bool spent;

    public void Launch(Vector2 target)
    {
        rb = GetComponent<Rigidbody2D>();
        velocity = LaunchVelocity(transform.position, target, out _);
        transform.right = velocity;
        Destroy(gameObject, lifetime);
    }

    // Vận tốc ban đầu để parabol từ from đi qua to; time là lúc đạn tới to.
    private Vector2 LaunchVelocity(Vector2 from, Vector2 to, out float time)
    {
        float apex = Mathf.Max(from.y, to.y) + arcHeight;
        float up = Mathf.Sqrt(2f * gravity * (apex - from.y));
        time = up / gravity + Mathf.Sqrt(2f * (apex - to.y) / gravity);
        return new Vector2((to.x - from.x) / time, up);
    }

    // Đường bay từ from tới to có bị đất/tường chắn không (tính cả bề rộng của đạn). Gọi được trên prefab.
    public bool IsPathClear(Vector2 from, Vector2 to)
    {
        float radius = GetComponent<CircleCollider2D>().radius;
        Vector2 v = LaunchVelocity(from, to, out float time);
        Vector2 previous = from;
        for (int i = 1; i <= PathSteps; i++)
        {
            float t = time * i / PathSteps;
            Vector2 point = from + v * t + Vector2.down * (0.5f * gravity * t * t);
            Vector2 step = point - previous;
            if (Physics2D.CircleCast(previous, radius, step, step.magnitude, GroundMask).collider != null)
                return false;
            previous = point;
        }
        return true;
    }

    private void FixedUpdate()
    {
        // Lấy vận tốc giữa bước để đạn đi đúng trên parabol. Hình đạn vẽ hướng sang phải nên xoay theo hướng bay.
        Vector2 next = velocity + Vector2.down * (gravity * Time.fixedDeltaTime);
        rb.linearVelocity = (velocity + next) / 2f;
        velocity = next;
        rb.SetRotation(Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    private void Splash(Vector2 point)
    {
        GameAudio.PlayDetached("Enemy_Projectile_Hit");
        if (splashPrefab != null)
            Destroy(Instantiate(splashPrefab, point, velocity.x < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity), SplashLifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent)
            return;
        var player = other.GetComponentInParent<Player>();
        if (player == null && (GroundMask & (1 << other.gameObject.layer)) == 0)
            return;
        spent = true;
        if (player != null)
            player.TakeHit();
        Splash(other.ClosestPoint(transform.position));
        Destroy(gameObject);
    }
}
