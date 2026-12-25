#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Success khi enemy đang trúng đòn (EnemyHealth.IsHurt). Đặt ở nhánh ưu tiên cao nhất với Abort Lower Priority để cắt ngang đánh, đuổi, tuần tra.")]
public class IsHurt2D : Conditional
{
    private EnemyHealth m_Health;

    public override void OnAwake()
    {
        m_Health = gameObject.GetComponent<EnemyHealth>();
    }

    public override TaskStatus OnUpdate()
    {
        return m_Health != null && m_Health.IsHurt ? TaskStatus.Success : TaskStatus.Failure;
    }
}
#endif
