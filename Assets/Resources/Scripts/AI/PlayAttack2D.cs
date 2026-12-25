#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Chạy lại state đánh từ đầu và chờ diễn xong rồi trả về Success. Bị state khác (vd. Hurt) cắt ngang cũng trả về Success, để cây không bị kẹt.")]
public class PlayAttack2D : Action
{
    [Tooltip("Tên state đánh trong Animator.")]
    [SerializeField] protected SharedVariable<string> m_StateName = "Enemy_Attack";
    [Tooltip("Thời gian nghỉ sau mỗi đòn trước khi được đánh tiếp (giây). Trong lúc nghỉ enemy vẫn quay mặt, đuổi theo.")]
    [SerializeField] protected SharedVariable<float> m_Cooldown = 0.8f;

    private Animator m_Animator;
    protected Rigidbody2D m_Rigidbody;
    protected EnemyAttack m_Attack;
    private bool m_Entered;
    private float m_StartTime;

    public override void OnAwake()
    {
        m_Animator = gameObject.GetComponent<Animator>();
        m_Rigidbody = gameObject.GetComponent<Rigidbody2D>();
        m_Attack = gameObject.GetComponent<EnemyAttack>();
    }

    // Đòn xong (hoặc bị cắt ngang) thì bắt đầu đếm thời gian nghỉ.
    public override void OnEnd()
    {
        if (m_Attack != null)
            m_Attack.NextAttackTime = Time.time + m_Cooldown.Value;
    }

    public override void OnStart()
    {
        Facing2D.MoveX(transform, m_Rigidbody, 0f, 0f);
        m_Animator.Play(m_StateName.Value, 0, 0f);
        m_Entered = false;
        m_StartTime = Time.time;
    }

    public override TaskStatus OnUpdate()
    {
        var info = m_Animator.GetCurrentAnimatorStateInfo(0);
        if (info.IsName(m_StateName.Value))
        {
            m_Entered = true;
            return info.normalizedTime < 1f ? TaskStatus.Running : TaskStatus.Success;
        }
        // Đã vào state rồi mà giờ là state khác: bị cắt ngang. Chưa từng vào sau 0.2s: bị chặn ngay từ đầu.
        if (m_Entered || Time.time - m_StartTime > 0.2f)
            return TaskStatus.Success;
        return TaskStatus.Running;
    }
}
#endif
