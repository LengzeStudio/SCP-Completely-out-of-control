using UnityEngine;

/// <summary>
/// 玩家移动模拟。只在服务器执行。
/// 挂在玩家根节点上，cc 指向带 CharacterController 的角色节点。
/// 输入由 玩家网络输入 提供，位置由 玩家同步 下发。
/// </summary>
public class 玩家移动 : MonoBehaviour
{
    [SerializeField] private CharacterController cc;
    [SerializeField] private 玩家网络输入 网络输入;

    [Header("水平移动")]
    public float 速度 = 5f;

    [Header("重力")]
    public float 重力 = -25f;
    public float 最大下落速度 = -50f;
    [Tooltip("贴地时给一个向下的速度，防止角色离地。")]
    public float 贴地速度 = -2f;

    [Header("跳跃")]
    public float 跳跃速度 = 5f;

    [Header("出生")]
    [Tooltip("出生时把胶囊底部对齐到脚下地面，避免角色出生时埋进地板。")]
    public bool 出生贴地 = true;

    [Tooltip("只有离地面这么近才做贴地校正（米）；悬空出生交给重力。")]
    public float 贴地容差 = 0.5f;

    private float 垂直速度;
    private bool 已贴地;

    private void Awake()
    {
        // 脚本在根节点上，CharacterController 在子节点「测试角色」上
        if (cc == null) cc = GetComponentInChildren<CharacterController>(true);
        if (网络输入 == null) 网络输入 = GetComponentInParent<玩家网络输入>();

        if (网络输入 == null)
            Debug.LogError("[玩家移动] 找不到 玩家网络输入（应在父节点上）", this);

        清理多余碰撞();
    }

    /// <summary>
    /// CharacterController 自己就是一个胶囊碰撞体。
    /// 同一个物体上再挂一个普通 Collider（预制体里的 CapsuleCollider 就是这种），
    /// 控制器每帧都会和自己重叠，物理引擎会把角色往一侧推开，
    /// 表现就是「不按键盘也会慢慢向某个轴漂移」。
    /// 这里把多余的普通碰撞体禁用掉；触发器保留（可能用于交互区域）。
    /// </summary>
    private void 清理多余碰撞()
    {
        if (cc == null) return;

        foreach (var 碰撞体 in cc.GetComponents<Collider>())
        {
            if (碰撞体 == null) continue;
            if (碰撞体 == cc) continue;        // CharacterController 也继承自 Collider，跳过它自己
            if (碰撞体.isTrigger) continue;    // 触发器不参与角色推挤，保留
            if (!碰撞体.enabled) continue;

            Debug.LogWarning(
                $"[玩家移动] 角色节点上有多余的 {碰撞体.GetType().Name}，" +
                "会和 CharacterController 重叠导致角色自己漂移，已禁用。", this);
            碰撞体.enabled = false;
        }

        // 防御：预制体/场景里如果残留了第二个 CharacterController，
        // 两个胶囊重叠也会在出生瞬间把角色挤开。
        foreach (var 控制器 in GetComponentsInChildren<CharacterController>(true))
        {
            if (控制器 != cc) 控制器.enabled = false;
        }
    }

    private void Start()
    {
        if (网络输入 == null || !网络输入.isServer) return;
        if (出生贴地) 出生贴地校正();
    }

    /// <summary>
    /// 把胶囊底部对齐到脚下地面。
    /// 服务器出生时调用（玩家同步 会先调一次，Start 再兜底一次）；重复调用无副作用。
    /// </summary>
    public void 出生贴地校正()
    {
        if (已贴地 || cc == null) return;
        已贴地 = true;

        // 胶囊在世界空间的中心 / 底部（只考虑水平旋转，y 方向 center 不变）
        Vector3 中心 = cc.transform.position + cc.center;
        float 半高 = cc.height * 0.5f;

        // 从胶囊顶部稍内侧往下打：起点在胶囊体内，不会先打到头顶的天花板/屋顶
        float 地面Y = 找脚下地面(中心 + Vector3.up * (半高 - 0.05f), cc.height + 2f);
        if (float.IsNegativeInfinity(地面Y))
        {
            Debug.Log("[玩家移动] 出生贴地：脚下没有找到地面，交给重力", this);
            return;
        }

        float 胶囊底部Y = 中心.y - 半高;

        // 悬空出生就不管，避免把人硬拉到很远的楼下
        if (地面Y < 胶囊底部Y - 贴地容差)
        {
            Debug.Log($"[玩家移动] 出生贴地：悬空 {胶囊底部Y - 地面Y:F2}m，交给重力", this);
            return;
        }

        float 目标Y = 地面Y + 半高 - cc.center.y + 0.02f;   // 底部离地 2cm，剩下的交给重力贴地

        Vector3 目标 = cc.transform.position;
        目标.y = 目标Y;

        bool 原启用 = cc.enabled;
        cc.enabled = false;
        cc.transform.position = 目标;
        cc.enabled = 原启用;
        Physics.SyncTransforms();

        垂直速度 = 贴地速度;

        Debug.Log($"[玩家移动] 出生贴地：{cc.transform.position}（地面 {地面Y:F2}）", this);
    }

    /// <summary>在胶囊脚下找最高的地面；多打几根射线，避免网格地板缝隙漏检。</summary>
    private float 找脚下地面(Vector3 起点, float 距离)
    {
        float 地面Y = float.NegativeInfinity;

        Vector3[] 水平偏移 =
        {
            Vector3.zero,
            new Vector3(cc.radius * 0.6f, 0f, 0f),
            new Vector3(-cc.radius * 0.6f, 0f, 0f),
            new Vector3(0f, 0f, cc.radius * 0.6f),
            new Vector3(0f, 0f, -cc.radius * 0.6f),
        };

        foreach (var 偏移 in 水平偏移)
        {
            // RaycastAll 无序，取最高的地面
            foreach (var 点 in Physics.RaycastAll(起点 + 偏移, Vector3.down, 距离, ~0, QueryTriggerInteraction.Ignore))
            {
                if (点.collider.transform.IsChildOf(transform)) continue;   // 跳过自己身上的碰撞体
                if (点.collider is CharacterController) continue;            // 其他玩家的胶囊不算地面
                if (点.point.y > 地面Y) 地面Y = 点.point.y;
            }
        }

        // 兜底：角色整个人埋进地板时，从头顶上方往下做球形扫描
        if (float.IsNegativeInfinity(地面Y))
        {
            Vector3 球心 = 起点 + Vector3.up * (cc.height * 0.5f + 0.1f);
            if (Physics.SphereCast(球心, cc.radius * 0.95f, Vector3.down, out var 命中,
                    cc.height * 2f, ~0, QueryTriggerInteraction.Ignore)
                && !命中.collider.transform.IsChildOf(transform)
                && !(命中.collider is CharacterController))
            {
                地面Y = 命中.point.y;
            }
        }

        return 地面Y;
    }

    private void Update()
    {
        // 客户端不做物理：位置由 玩家同步 插值，避免两套系统同时改 transform
        if (网络输入 == null || !网络输入.isServer) return;

        // 兜底：万一 玩家同步 没有调到出生校正，这里补一次
        if (!已贴地 && 出生贴地) 出生贴地校正();

        if (cc == null || !cc.enabled) return;

        float dt = Time.deltaTime;

        // ---------- 垂直 ----------
        if (cc.isGrounded)
        {
            if (垂直速度 < 0f) 垂直速度 = 贴地速度;
        }
        else
        {
            垂直速度 = Mathf.Max(垂直速度 + 重力 * dt, 最大下落速度);
        }

        // ---------- 水平 ----------
        Vector2 输入 = 网络输入.服务器移动输入;

        // 没有输入就绝对不给水平位移：残留值 / 手柄漂移都不应该让角色自己走
        if (输入.sqrMagnitude < 0.0001f) 输入 = Vector2.zero;

        Vector3 水平方向 = Vector3.zero;
        if (输入.sqrMagnitude > 0f)
        {
            // 移动方向由「视角偏航角」决定，而不是角色当前朝向：
            // 即使模型 / 动画 / 网络回包让角色转了个角度，W 也永远朝着相机看的方向走。
            Quaternion 视角旋转 = Quaternion.Euler(0f, 网络输入.服务器偏航角, 0f);
            水平方向 = 视角旋转 * new Vector3(输入.x, 0f, 输入.y);
            水平方向.y = 0f;
            if (水平方向.sqrMagnitude > 1f) 水平方向.Normalize();
        }

        cc.Move((水平方向 * 速度 + Vector3.up * 垂直速度) * dt);

        // ---------- 跳跃 ----------
        // 落地才起跳，但请求可以提前一点点按下（跳跃缓冲）
        if (cc.isGrounded && 网络输入.取出跳跃请求())
        {
            垂直速度 = 跳跃速度;
        }
    }
}
