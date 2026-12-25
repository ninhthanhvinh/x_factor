#if GRAPH_DESIGNER
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEngine;

[Opsive.Shared.Utility.Category("2D Enemy")]
[Opsive.Shared.Utility.Description("Success khi enemy đã phát hiện Target: thấy phía trước trong Sight Range, " +
    "nghe thấy ở bất kỳ phía nào trong Hear Range, hoặc vừa bị đánh. Đã phát hiện thì bám theo tới khi Target xa hơn Lose Range.")]
public class TargetDetected2D : Conditional
{
    [Tooltip("Đối tượng cần phát hiện (thường là Player).")]
    [SerializeField] protected SharedVariable<GameObject> m_Target;
    [Tooltip("Tầm nhìn phía trước mặt.")]
    [SerializeField] protected SharedVariable<float> m_SightRange = 6f;
    [Tooltip("Tầm phát hiện ở mọi phía, kể cả sau lưng.")]
    [SerializeField] protected SharedVariable<float> m_HearRange = 3.5f;
    [Tooltip("Đã phát hiện thì chỉ bỏ cuộc khi Target xa hơn giá trị này.")]
    [SerializeField] protected SharedVariable<float> m_LoseRange = 9f;

    private EnemyHealth m_Health;
    private int m_LastHits;
    private bool m_Aggro;

    public override void OnAwake()
    {
        m_Health = gameObject.GetComponent<EnemyHealth>();
        m_LastHits = m_Health != null ? m_Health.Hits : 0;
    }

    public override TaskStatus OnUpdate()
    {
        var target = m_Target.Value;
        if (target == null || !target.activeInHierarchy)
            return TaskStatus.Failure;

        Vector2 delta = target.transform.position - transform.position;
        float dist = delta.magnitude;
        bool wasHit = m_Health != null && m_Health.Hits != m_LastHits;
        if (m_Health != null)
            m_LastHits = m_Health.Hits;

        if (m_Aggro)
            m_Aggro = dist < m_LoseRange.Value;
        else
            m_Aggro = wasHit
                      || dist < m_HearRange.Value
                      || (dist < m_SightRange.Value && delta.x * Facing2D.Get(transform) > 0f);

        return m_Aggro ? TaskStatus.Success : TaskStatus.Failure;
    }
}
#endif
