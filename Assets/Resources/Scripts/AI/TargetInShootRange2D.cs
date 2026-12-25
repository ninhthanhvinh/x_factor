#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Success nếu đã hết thời gian nghỉ và Target đang nằm trong tầm bắn của EnemyShooter (trước hay sau lưng đều tính) mà đường đạn không bị đất/tường chắn.")]
public class TargetInShootRange2D : Conditional
{
    [Tooltip("Đối tượng cần kiểm tra (thường là Player).")]
    [SerializeField] protected SharedVariable<GameObject> m_Target;

    private EnemyAttack m_Attack;
    private EnemyShooter m_Shooter;

    public override void OnAwake()
    {
        m_Attack = gameObject.GetComponent<EnemyAttack>();
        m_Shooter = gameObject.GetComponent<EnemyShooter>();
    }

    public override TaskStatus OnUpdate()
    {
        var target = m_Target.Value;
        if (target == null || m_Shooter == null || !target.activeInHierarchy || !m_Shooter.Ready || (m_Attack != null && !m_Attack.Ready))
            return TaskStatus.Failure;
        return m_Shooter.CanShoot(target) ? TaskStatus.Success : TaskStatus.Failure;
    }
}
#endif
