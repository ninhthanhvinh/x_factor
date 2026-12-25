#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Success nếu đã hết thời gian nghỉ giữa các đòn và Target đang nằm trong vùng đánh của EnemyAttack (cùng vùng dùng để gây sát thương).")]
public class TargetInReach2D : Conditional
{
    [Tooltip("Đối tượng cần kiểm tra (thường là Player).")]
    [SerializeField] protected SharedVariable<GameObject> m_Target;

    private EnemyAttack m_Attack;

    public override void OnAwake()
    {
        m_Attack = gameObject.GetComponent<EnemyAttack>();
    }

    public override TaskStatus OnUpdate()
    {
        var target = m_Target.Value;
        if (target == null || m_Attack == null || !target.activeInHierarchy || !m_Attack.Ready)
            return TaskStatus.Failure;
        return m_Attack.IsInReach(target) ? TaskStatus.Success : TaskStatus.Failure;
    }
}
#endif
