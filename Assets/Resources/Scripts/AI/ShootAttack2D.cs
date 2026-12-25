#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Quay mặt về phía Target, đứng im diễn state bắn (đạn do Animation Event Shoot nhả ra). Có thời gian nghỉ riêng giữa hai lần bắn.")]
public class ShootAttack2D : PlayAttack2D
{
    [Tooltip("Đối tượng cần bắn (thường là Player).")]
    [SerializeField] protected SharedVariable<GameObject> m_Target;
    [Tooltip("Thời gian nghỉ giữa hai lần bắn (giây). Trong lúc nghỉ enemy vẫn đuổi theo và đánh gần.")]
    [SerializeField] protected SharedVariable<float> m_ShootCooldown = 3f;

    private EnemyShooter m_Shooter;

    public override void OnAwake()
    {
        base.OnAwake();
        m_Shooter = gameObject.GetComponent<EnemyShooter>();
    }

    public override void OnStart()
    {
        if (m_Target.Value != null)
            Facing2D.Set(transform, m_Target.Value.transform.position.x - transform.position.x);
        // Nhánh đánh gần ưu tiên cao hơn: chặn nó cắt ngang khi Player áp sát lúc đang bắn. OnEnd của lớp cha đặt lại.
        if (m_Attack != null)
            m_Attack.NextAttackTime = float.PositiveInfinity;
        base.OnStart();
    }

    // Đứng im suốt đòn, kể cả khi bị đẩy hoặc trượt ở mép tường.
    public override TaskStatus OnUpdate()
    {
        Facing2D.MoveX(transform, m_Rigidbody, 0f, 0f);
        return base.OnUpdate();
    }

    public override void OnEnd()
    {
        base.OnEnd();
        if (m_Shooter != null)
            m_Shooter.NextShootTime = Time.time + m_ShootCooldown.Value;
    }
}
#endif
