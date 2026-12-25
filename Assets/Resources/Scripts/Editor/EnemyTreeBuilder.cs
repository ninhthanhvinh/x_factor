#if GRAPH_DESIGNER
using System;
using System.Collections.Generic;
using System.Reflection;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions.Time;
using Opsive.BehaviorDesigner.Runtime.Tasks.Composites;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.BehaviorDesigner.Runtime.Tasks.Decorators;
using Opsive.BehaviorDesigner.Runtime.Tasks.Events;
using Opsive.GraphDesigner.Runtime;
using Opsive.GraphDesigner.Runtime.Variables;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using BTree = Opsive.BehaviorDesigner.Runtime.BehaviorTree;
using Scope = Opsive.GraphDesigner.Runtime.Variables.SharedVariable.SharingScope;

// Tools > Enemy AI > Build Behavior Tree: dựng cây hành vi enemy (take damage / attack / chase / idle / patrol) trên các GameObject đang chọn
// và bật component BehaviorTree. Ghi đè cây cũ trên object đó (có hỏi trước). Khoảng cách chỉnh trong tab Variables của Behavior Designer:
// SightRange, HearRange, LoseRange, StopDistance, PatrolDistance, AttackAnimation, Attack2Animation, HurtAnimation, AttackCooldown.
// Tầm đánh = vùng đánh của EnemyAttack (chỉnh hitbox trong Inspector, chọn enemy để thấy khung đỏ), dùng chung cho Attack và Attack 2.
// Enemy lớn có thêm đòn bắn (Attack 3, biến Attack3Animation, Attack3Cooldown), tầm bắn chỉnh ở EnemyShooter (khung xanh).
// Anim Idle / Move do EnemyAnimation chọn theo vận tốc; cây chạy anim đánh (PlayAttack2D, chọn ngẫu nhiên Attack / Attack 2)
// và anim trúng đòn (TakeDamage2D, cắt ngang mọi nhánh khác).
public static class EnemyTreeBuilder
{
    // Vùng đánh của SmallEnemy (offset local, size world): ở scale 3 phủ từ ~0.3 tới ~1.8 đơn vị trước mặt (mõm ở frame cắn vươn tới ~1.4).
    private static readonly Vector2 SmallHitboxOffset = new Vector2(0.35f, 0f);
    private static readonly Vector2 SmallHitboxSize = new Vector2(1.5f, 1.4f);

    private class N
    {
        public ITreeLogicNode Node;
        public string Name;
        public N[] Kids;
        public ushort Index, Parent = ushort.MaxValue, Sibling = ushort.MaxValue;
        public Vector2 Pos;
    }

    [MenuItem("Tools/Enemy AI/Build Behavior Tree")]
    private static void Build()
    {
        if (Selection.gameObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("Enemy AI", "Chọn GameObject enemy trong Hierarchy trước.", "OK");
            return;
        }
        foreach (var go in Selection.gameObjects)
            BuildFor(go);
    }

    // SmallEnemy (nhận theo controller) dùng cùng cây, tầm đánh ngắn theo cỡ thân. overwrite: ghi đè cây cũ mà không hỏi.
    internal static void BuildFor(GameObject go, bool overwrite = false)
    {
        bool small = SmallEnemyBuilder.IsSmall(go);
        // Enemy luôn có Rigidbody2D. Thiếu nó thì có thể đang chọn nhầm object (vd. Scene01):
        // Patrol2D/Chase2D sẽ dời thẳng transform, kéo theo mọi object con.
        if (go.GetComponent<Rigidbody2D>() == null
            && !EditorUtility.DisplayDialog("Enemy AI",
                $"'{go.name}' không có Rigidbody2D, có thể không phải enemy. Cây hành vi sẽ di chuyển cả object này và mọi object con. Vẫn gắn?",
                "Vẫn gắn", "Bỏ qua"))
            return;

        var tree = go.GetComponent<BTree>();
        if (tree == null)
            tree = Undo.AddComponent<Opsive.BehaviorDesigner.Runtime.Wrappers.BehaviorTree>(go);
        else if (!overwrite && tree.LogicNodes != null && tree.LogicNodes.Length > 0
                 && !EditorUtility.DisplayDialog("Enemy AI", $"'{go.name}' đã có cây hành vi. Ghi đè?", "Ghi đè", "Hủy"))
            return;
        Undo.RecordObject(tree, "Build Enemy Behavior Tree");

        // Tầm đánh lấy từ vùng đánh của EnemyAttack: đặt lại về giá trị khớp với vệt chém của Enemy_Attack.
        var attack = go.GetComponent<EnemyAttack>();
        if (attack == null)
            attack = Undo.AddComponent<EnemyAttack>(go);
        var so = new SerializedObject(attack);
        so.FindProperty("hitboxOffset").vector2Value = small ? SmallHitboxOffset : EnemyAttack.DefaultOffset;
        so.FindProperty("hitboxSize").vector2Value = small ? SmallHitboxSize : EnemyAttack.DefaultSize;
        so.ApplyModifiedProperties();

        var player = UnityEngine.Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        var variables = new List<SharedVariable>
        {
            Var("Player", player != null ? player.gameObject : null),
            // Phát hiện Player: nhìn thấy phía trước trong SightRange, nghe thấy mọi phía trong HearRange,
            // hoặc vừa bị đánh. Đã phát hiện thì bám theo tới khi Player xa hơn LoseRange.
            Var("SightRange", 6f),
            Var("HearRange", 3.5f),
            Var("LoseRange", 9f),
            // Chase dừng khi khoảng cách ngang nhỏ hơn giá trị này: Player đã nằm trong vùng đánh (tới ~2.4)
            // và chưa đụng collider enemy (~1.9). Tầm đánh lấy từ vùng đánh của EnemyAttack, không có biến riêng.
            Var("StopDistance", small ? 1.5f : 2.1f),
            Var("PatrolDistance", 4f),
            Var("AttackAnimation", small ? "SmallEnemy_Attack" : "Enemy_Attack"),
            Var("Attack2Animation", small ? "SmallEnemy_Attack_2" : "Enemy_Attack_2"),
            Var("HurtAnimation", small ? "SmallEnemy_Hurt" : "Enemy_Hurt"),
            // Nghỉ giữa các đòn (giây); trong lúc nghỉ enemy đứng chờ, quay mặt và đuổi theo Player.
            Var("AttackCooldown", 0.8f),
        };
        if (!small)
        {
            variables.Add(Var("Attack3Animation", "Enemy_Attack_3"));
            // Nghỉ giữa hai lần bắn (giây); trong lúc nghỉ enemy đuổi theo và đánh gần như thường.
            variables.Add(Var("Attack3Cooldown", 3f));
        }
        tree.SharedVariables = variables.ToArray();

        var branches = new List<N>
        {
            // Trúng đòn: cắt ngang đánh / đuổi / tuần tra, đứng yên tới khi hết Hurt.
            Node(new Sequence { AbortType = ConditionalAbortType.LowerPriority }, "Take Damage",
                Stack(Task(new IsHurt2D()), "Is Hurt"),
                Stack(Task(new TakeDamage2D(), ("m_StateName", Ref<string>("HurtAnimation"))), "Play Take Damage")),
            Node(new Sequence { AbortType = ConditionalAbortType.LowerPriority }, "Attack",
                Stack(Task(new TargetInReach2D(), ("m_Target", Ref<GameObject>("Player"))), "Player In Reach"),
                // Xáo thứ tự 2 đòn mỗi lần ra đòn; PlayAttack2D luôn Success nên mỗi lần chỉ chạy 1 đòn (50/50).
                Node(new RandomSelector(), "Random Attack",
                    PlayAttack("AttackAnimation", "Play Attack"),
                    PlayAttack("Attack2Animation", "Play Attack 2"))),
            Node(new Sequence { AbortType = ConditionalAbortType.Both }, "Chase",
                Stack(Task(new TargetDetected2D(),
                    ("m_Target", Ref<GameObject>("Player")),
                    ("m_SightRange", Ref<float>("SightRange")),
                    ("m_HearRange", Ref<float>("HearRange")),
                    ("m_LoseRange", Ref<float>("LoseRange"))), "Player Detected"),
                Stack(Task(new Chase2D(),
                    ("m_Target", Ref<GameObject>("Player")),
                    ("m_StopDistance", Ref<float>("StopDistance"))), "Chase")),
            Node(new Sequence(), "Idle / Patrol",
                Node(Task(new Wait(), ("m_Duration", Lit(1.5f))), "Idle"),
                Stack(Task(new Patrol2D(), ("m_Distance", Ref<float>("PatrolDistance"))), "Patrol")),
        };
        // Bắn đạn: dưới đánh gần, trên đuổi theo. Player trong tầm bắn (cả sau lưng) và đường đạn không bị chắn thì quay mặt lại, đứng im và bắn.
        if (!small)
            branches.Insert(2, Node(new Sequence { AbortType = ConditionalAbortType.LowerPriority }, "Attack 3",
                Stack(Task(new TargetInShootRange2D(), ("m_Target", Ref<GameObject>("Player"))), "Player In Shoot Range"),
                Stack(Task(new ShootAttack2D(),
                    ("m_StateName", Ref<string>("Attack3Animation")),
                    ("m_Cooldown", Ref<float>("AttackCooldown")),
                    ("m_Target", Ref<GameObject>("Player")),
                    ("m_ShootCooldown", Ref<float>("Attack3Cooldown"))), "Play Attack 3")));

        var root = Node(new Repeater(), "Repeat Forever", Node(new Selector(), "Selector", branches.ToArray()));

        // Đánh số theo thứ tự duyệt trước (cha trước con, trái sang phải) và xếp vị trí cho editor.
        var order = new List<N>();
        float leafX = 0f;
        Layout(root, 0, order, ref leafX);

        var nodes = new ITreeLogicNode[order.Count];
        var props = new LogicNodeProperties[order.Count];
        for (int i = 0; i < order.Count; i++)
        {
            var n = order[i];
            n.Node.GetType().GetProperty("Index").SetValue(n.Node, n.Index);
            n.Node.ParentIndex = n.Parent;
            n.Node.SiblingIndex = n.Sibling;
            nodes[i] = n.Node;

            var stacked = n.Node as StackedTask;
            props[i] = new LogicNodeProperties(Guid.NewGuid(), n.Pos, 0f, new LogicNodeProperties.NodeData
            {
                ParentIndex = n.Parent,
                SiblingIndex = n.Sibling,
                IsParent = n.Kids.Length > 0,
                ContainedNodeTypes = stacked == null ? null : Array.ConvertAll(stacked.Tasks, t => t.GetType().FullName),
                ContainedNodeNames = stacked == null ? null : new[] { n.Name },
            }, n.Name, null);
        }

        tree.LogicNodes = nodes;
        tree.LogicNodeProperties = props;
        tree.EventNodes = new IEventNode[] { new Start { ConnectedIndex = 0 } };
        tree.EventNodeProperties = new[] { new NodeProperties(Guid.NewGuid(), new Vector2(root.Pos.x, -150f)) };
        tree.Serialize();
        tree.enabled = true;

        EditorUtility.SetDirty(tree);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log($"Đã dựng cây hành vi enemy trên '{go.name}' ({order.Count} node)."
                  + (player == null ? " Không tìm thấy Player trong scene: gán biến Player bằng tay." : ""), go);
    }

    private static N PlayAttack(string animationVariable, string name)
    {
        return Stack(Task(new PlayAttack2D(),
            ("m_StateName", Ref<string>(animationVariable)),
            ("m_Cooldown", Ref<float>("AttackCooldown"))), name);
    }

    private static void Layout(N n, int depth, List<N> order, ref float leafX)
    {
        n.Index = (ushort)order.Count;
        order.Add(n);
        for (int i = 0; i < n.Kids.Length; i++)
        {
            n.Kids[i].Parent = n.Index;
            Layout(n.Kids[i], depth + 1, order, ref leafX);
        }
        for (int i = 0; i + 1 < n.Kids.Length; i++)
            n.Kids[i].Sibling = n.Kids[i + 1].Index;

        float x = n.Kids.Length == 0 ? leafX++ : (n.Kids[0].Pos.x + n.Kids[n.Kids.Length - 1].Pos.x) / 2f / 220f;
        n.Pos = new Vector2(x * 220f, depth * 150f);
    }

    private static N Node(object node, string name, params N[] kids)
    {
        return new N { Node = (ITreeLogicNode)node, Name = name, Kids = kids };
    }

    // Task thường (Action/Conditional) phải nằm trong StackedAction/StackedConditional, giống cách Behavior Designer lưu.
    private static N Stack(Task task, string name)
    {
        StackedTask stacked = task is Conditional ? new StackedConditional() : new StackedAction();
        stacked.Tasks = new[] { task };
        return Node(stacked, name);
    }

    // Gán field (kể cả protected) theo tên; mọi field SharedVariable còn null được tạo mới để task không bị NullReference.
    private static T Task<T>(T task, params (string field, object value)[] values)
    {
        for (var t = task.GetType(); t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (typeof(SharedVariable).IsAssignableFrom(f.FieldType) && !f.FieldType.IsAbstract && f.GetValue(task) == null)
                    f.SetValue(task, Activator.CreateInstance(f.FieldType));
            }
        }
        foreach (var (field, value) in values)
            FindField(task.GetType(), field).SetValue(task, value);
        return task;
    }

    private static FieldInfo FindField(Type type, string name)
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null)
                return f;
        }
        throw new MissingFieldException(type.Name, name);
    }

    private static SharedVariable Var<T>(string name, T value)
    {
        return new SharedVariable<T> { Name = name, Scope = Scope.Graph, Value = value };
    }

    // Field của task trỏ tới biến Graph cùng tên.
    private static SharedVariable<T> Ref<T>(string name)
    {
        return new SharedVariable<T> { Name = name, Scope = Scope.Graph };
    }

    private static SharedVariable<T> Lit<T>(T value)
    {
        return new SharedVariable<T> { Value = value };
    }
}
#endif
