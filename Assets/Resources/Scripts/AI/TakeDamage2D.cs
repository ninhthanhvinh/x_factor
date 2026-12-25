#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Đứng yên trong state trúng đòn tới khi EnemyHealth hết Hurt rồi trả về Success. " +
    "EnemyHealth đã chạy anim lúc trúng đòn; task chỉ chạy lại nếu Animator đang ở state khác.")]
public class TakeDamage2D : Action
{
    [Tooltip("Tên state trúng đòn trong Animator.")]
    [SerializeField] protected SharedVariable<string> m_StateName = "Enemy_Hurt";

    private Animator m_Animator;
    private Rigidbody2D m_Rigidbody;
    private EnemyHealth m_Health;

    public override void OnAwake()
    {
        m_Animator = gameObject.GetComponent<Animator>();
        m_Rigidbody = gameObject.GetComponent<Rigidbody2D>();
        m_Health = gameObject.GetComponent<EnemyHealth>();
    }

    public override void OnStart()
    {
        Facing2D.MoveX(transform, m_Rigidbody, 0f, 0f);
        // Đòn cuối: EnemyHealth đang chạy anim Death, không chạy Hurt đè lên.
        if (m_Health != null && m_Health.IsDead)
            return;
        if (!m_Animator.GetCurrentAnimatorStateInfo(0).IsName(m_StateName.Value))
            m_Animator.Play(m_StateName.Value, 0, 0f);
    }

    public override TaskStatus OnUpdate()
    {
        if (m_Health == null || !m_Health.IsHurt)
            return TaskStatus.Success;
        Facing2D.MoveX(transform, m_Rigidbody, 0f, 0f);
        return TaskStatus.Running;
    }
}
#endif
