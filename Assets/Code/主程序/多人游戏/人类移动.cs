using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 本地玩家每帧生成的一条移动指令。服务器只接受这条指令里的输入，
/// 位置始终由服务器用同一套模拟函数计算。
/// </summary>
[Serializable]
public struct 人类移动输入
{
    public uint 序号;
    public Vector2 移动;
    public float 偏航角;
    public float 俯仰角;
    public bool 跳跃;
}

/// <summary>服务器权威状态；也包含最近一次处理的输入序号，用于客户端和解。</summary>
[Serializable]
public struct 人类移动状态
{
    public uint 确认序号;
    public Vector3 位置;
    public float 偏航角;
    public float 俯仰角;
    public float 垂直速度;
    public bool 着地;
}

/// <summary>
/// 基础人类移动：
/// 1. 只有本地拥有者读取键鼠，并立刻用 CharacterController 预测移动。
/// 2. 输入发给服务器，由服务器权威模拟后再广播状态。
/// 3. 拥有者用服务器确认序号找回预测历史：误差小不处理，误差大则回到权威状态并重放未确认输入。
/// 4. 其他客户端平滑跟随权威位置、角色偏航和相机俯仰。
///
/// 预制体要求：根节点有 CharacterController + NetworkIdentity，并有一个只负责俯仰的相机挂载子节点。
/// 实际的显示相机由场景 Main Camera 上的「多人游戏_主相机同步」每帧对齐到该节点。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController), typeof(NetworkIdentity))]
public class 人类移动 : NetworkBehaviour
{
    [Header("引用")]
    [Tooltip("只负责上下俯仰的节点，通常是角色下面的「相机挂载」。留空会自动查找，不会直接旋转根节点。")]
    [SerializeField] private Transform 视角节点;

    [Header("归属")]
    [Tooltip("仅服务端生成角色时写入。实际本机控制权以「多人游戏_角色_当前对局_列表.获取角色ID」为准。")]
    public uint 可控玩家ID;

    [Header("移动")]
    [Min(0.1f)]
    [SerializeField] private float 移动速度 = 5f;
    [SerializeField] private float 跳跃速度 = 5.5f;
    [SerializeField] private float 重力 = -25f;
    [SerializeField] private float 最大下落速度 = -50f;
    [Tooltip("贴地时持续给一个很小的向下速度，让 CharacterController 保持 isGrounded。")]
    [SerializeField] private float 贴地速度 = -2f;

    [Header("视角")]
    [Tooltip("鼠标每移动 1 像素旋转的角度（度）。")]
    [SerializeField] private float 鼠标灵敏度 = 0.12f;
    [SerializeField] private float 俯仰下限 = -85f;
    [SerializeField] private float 俯仰上限 = 85f;
    [Tooltip("本地玩家开始时锁定并隐藏鼠标；断开或失去控制权时恢复。")]
    [SerializeField] private bool 锁定鼠标 = true;
    [Tooltip("第一人称下隐藏本机角色模型，避免摄像机卡在头发/脸部里面。其他玩家仍然能看到你的角色。")]
    [SerializeField] private bool 隐藏本机角色模型 = true;

    [Header("网络与预测")]
    [Tooltip("客户端每秒发送多少次移动输入；服务器也按这个固定步长模拟。")]
    [Range(10, 120)]
    [SerializeField] private int 每秒输入次数 = 60;
    [Tooltip("预测位置和服务器位置的误差不超过此值时不纠正。")]
    [SerializeField] private float 位置容差 = 0.05f;
    [Tooltip("预测偏航/俯仰和服务器状态的误差不超过此值时不纠正。")]
    [SerializeField] private float 角度容差 = 1.5f;
    [Tooltip("误差超过此距离时视为瞬移，直接同步且不再重放。")]
    [SerializeField] private float 瞬移距离 = 3f;
    [Tooltip("其他玩家追随最新快照的指数平滑速度，越大越紧。")]
    [SerializeField] private float 远端插值速度 = 18f;

    public bool 正在本地预测 => _本地控制;
    public Vector3 服务器位置 => _服务器状态.位置;
    public float 服务器偏航角 => _服务器状态.偏航角;
    public float 服务器俯仰角 => _服务器状态.俯仰角;
    public int 和解次数 => _和解次数;
    public Transform 相机节点 => 视角节点;

    private CharacterController _控制器;

    private InputSystem_Actions _输入;
    private bool _输入已启用;
    private bool _本地控制;
    private bool _运行远端插值;
    private GameObject _本机角色模型;
    private 多人游戏_角色_当前对局_列表 _角色列表;
    private 多人游戏_玩家列表 _玩家列表;
    private Animator _动画器;
    private bool _动画状态已设置;
    private bool _上次移动动画状态;

    // 本地拥有者：视角和预测。
    private float _本地偏航角;
    private float _本地俯仰角;
    private float _输入累计时间;
    private uint _本地输入序号;
    private bool _跳跃缓存;
    private 人类移动状态 _预测状态;
    private readonly List<预测项> _历史 = new List<预测项>(96);

    // 服务器和本地拥有者保存的权威状态。
    private 人类移动状态 _服务器状态;
    private bool _有服务器状态;
    private uint _已处理确认序号;

    // 纯远端客户端：平滑目标。
    private 人类移动状态 _远端目标;
    private bool _有远端目标;
    private uint _远端最后确认序号;

    private int _和解次数;
    private float _最近位置误差;
    private float _最近角度误差;

    private const int 历史容量 = 256;
    private const int 单帧最大补算次数 = 12;
    private const float 动画位移阈值平方 = 0.00000001f;
    private static readonly int 移动动画参数 = Animator.StringToHash("IsMoving");

    private struct 预测项
    {
        public 人类移动输入 输入;
        public 人类移动状态 状态;
    }

    private float 固定步长 => 1f / Mathf.Max(1, 每秒输入次数);

    private void Awake()
    {
        _控制器 = GetComponent<CharacterController>();
        _动画器 = GetComponentInChildren<Animator>(true);
        if (_动画器 != null)
        {
            // 位移只由 CharacterController / 服务器模拟决定，动画不能再用根运动推角色。
            _动画器.applyRootMotion = false;
        }

        if (视角节点 == null)
            视角节点 = transform.Find("相机挂载");

        // 没有单独俯仰节点时创建一个，绝不能把俯仰直接写到根节点上，否则会覆盖偏航。
        if (视角节点 == null || 视角节点 == transform)
        {
            Transform 已存在 = transform.Find("视角节点");
            if (已存在 == null)
            {
                GameObject 新节点 = new GameObject("视角节点");
                已存在 = 新节点.transform;
                已存在.SetParent(transform, false);
                已存在.localPosition = new Vector3(0f, 0.615f, 0f);
            }

            视角节点 = 已存在;
        }

        关闭玩家间碰撞();
    }

    protected override void OnValidate()
    {
        base.OnValidate();

        每秒输入次数 = Mathf.Clamp(每秒输入次数, 10, 120);
        移动速度 = Mathf.Max(0.1f, 移动速度);
        位置容差 = Mathf.Max(0f, 位置容差);
        角度容差 = Mathf.Max(0f, 角度容差);
        瞬移距离 = Mathf.Max(0.1f, 瞬移距离);
        远端插值速度 = Mathf.Max(0.1f, 远端插值速度);
        if (俯仰上限 <= 俯仰下限)
            俯仰上限 = 俯仰下限 + 1f;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        // 服务器拥有权威 CharacterController；即使其他组件曾把它关掉也必须恢复。
        _控制器.enabled = true;

        float 初始俯仰 = 规范化俯仰角(视角节点.localEulerAngles.x);
        _服务器状态 = new 人类移动状态
        {
            确认序号 = 0,
            位置 = transform.position,
            偏航角 = transform.eulerAngles.y,
            俯仰角 = Mathf.Clamp(初始俯仰, 俯仰下限, 俯仰上限),
            垂直速度 = 0f,
            着地 = _控制器.isGrounded
        };
        _有服务器状态 = true;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        // 角色会先由服务端生成，再按玩家分配控制权，所以不在 OnStartClient 里直接启用本机控制。
        // 本地控制由 Update 的 刷新本机控制() 根据当前对局角色列表决定。
        // 只有纯客户端上的其他玩家角色才关闭 CharacterController 并做插值。
        // Host 模式下的远端角色仍是服务器上的权威对象，不能关闭控制器或移动 transform。
        if (isClientOnly && !isOwned)
        {
            _控制器.enabled = false;
            _运行远端插值 = true;
        }
    }

    public override void OnStopAuthority()
    {
        base.OnStopAuthority();
        停止本地控制();
    }

    public override void OnStopClient()
    {
        base.OnStopClient();
        停止本地控制();
    }

    private void OnDestroy()
    {
        停止本地控制();

        if (_输入 != null)
        {
            _输入.Dispose();
            _输入 = null;
        }
    }

    private void Update()
    {
        刷新本机控制();

        if (_本地控制)
        {
            更新本地玩家();
            return;
        }

        if (_运行远端插值)
            更新远端玩家();
    }

    // ---------------------------------------------------------------------
    // 本地拥有者：输入、预测、发送
    // ---------------------------------------------------------------------

    private void 启用本地控制()
    {
        if (_本地控制)
            return;

        _本地控制 = true;
        _运行远端插值 = false;
        _控制器.enabled = true;

        设置本机角色模型可见(false);

        _本地偏航角 = transform.eulerAngles.y;
        _本地俯仰角 = Mathf.Clamp(规范化俯仰角(视角节点.localEulerAngles.x), 俯仰下限, 俯仰上限);
        应用本地视角();

        _预测状态 = new 人类移动状态
        {
            确认序号 = _有服务器状态 ? _服务器状态.确认序号 : 0,
            位置 = transform.position,
            偏航角 = _本地偏航角,
            俯仰角 = _本地俯仰角,
            垂直速度 = 0f,
            着地 = _控制器.isGrounded
        };

        _历史.Clear();
        _输入累计时间 = 0f;
        _跳跃缓存 = false;
        _已处理确认序号 = _有服务器状态 ? _服务器状态.确认序号 : 0;
        _远端目标 = default;
        _有远端目标 = false;

        确保输入();

        if (锁定鼠标 && !Application.isBatchMode)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void 停止本地控制()
    {
        if (!_本地控制)
            return;

        _本地控制 = false;
        _历史.Clear();
        _跳跃缓存 = false;
        _输入累计时间 = 0f;

        if (_输入 != null && _输入已启用)
        {
            _输入.Player.Disable();
            _输入已启用 = false;
        }

        设置移动动画(false);
        设置本机角色模型可见(true);

        if (锁定鼠标 && !Application.isBatchMode)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    /// <summary>
    /// 每帧按「当前对局角色列表」刷新本机控制权：
    /// 用列表的 获取角色ID(本角色) 得到所属玩家 ID，再和本机玩家 ID 比较。
    /// </summary>
    private void 刷新本机控制()
    {
        if (!isClient)
            return;

        bool 应由本机控制 = 当前角色归属本机();
        if (应由本机控制 == _本地控制)
            return;

        if (应由本机控制)
            启用本地控制();
        else
            停止本地控制();
    }

    private bool 当前角色归属本机()
    {
        uint 本机玩家ID = 获取本机玩家ID();
        if (本机玩家ID == 0)
            return false;

        多人游戏_角色_当前对局_列表 角色列表 = 获取当前对局角色列表();
        return 角色列表 != null && 角色列表.获取角色ID(gameObject) == 本机玩家ID;
    }

    private uint 获取本机玩家ID()
    {
        NetworkIdentity 本机玩家 = NetworkClient.localPlayer;
        if (本机玩家 == null)
            return 0;

        // 玩家ID 和玩家对象网络ID 可能不是同一个值；优先通过玩家列表按网络ID反查业务玩家ID。
        if (_玩家列表 == null)
            _玩家列表 = FindAnyObjectByType<多人游戏_玩家列表>();

        if (_玩家列表 != null)
        {
            var 玩家列表 = _玩家列表.玩家列表;
            for (int i = 0; i < 玩家列表.Count; i++)
            {
                if (玩家列表[i].玩家对象网络ID == 本机玩家.netId)
                    return 玩家列表[i].玩家ID;
            }
        }

        return 本机玩家.netId;
    }

    private 多人游戏_角色_当前对局_列表 获取当前对局角色列表()
    {
        if (_角色列表 == null)
            _角色列表 = FindAnyObjectByType<多人游戏_角色_当前对局_列表>();
        return _角色列表;
    }

    private void 确保输入()
    {
        if (_输入 == null)
            _输入 = new InputSystem_Actions();

        if (!_输入已启用)
        {
            _输入.Player.Enable();
            _输入已启用 = true;
        }
    }

    private void 更新本地玩家()
    {
        if (_输入 == null)
            return;

        // 视角每帧立即生效，不受 60Hz 移动模拟步长影响，所以鼠标转动是顺滑的。
        Vector2 视角输入 = _输入.Player.Look.ReadValue<Vector2>();
        if (视角输入.sqrMagnitude > 0f)
        {
            _本地偏航角 = Mathf.Repeat(_本地偏航角 + 视角输入.x * 鼠标灵敏度, 360f);
            _本地俯仰角 = Mathf.Clamp(_本地俯仰角 - 视角输入.y * 鼠标灵敏度, 俯仰下限, 俯仰上限);
            应用本地视角();
        }

        // 跳跃是边沿输入：先缓存，等到下一个固定步再消费，避免高帧率时漏掉。
        if (_输入.Player.Jump.WasPressedThisFrame())
            _跳跃缓存 = true;

        float 步长 = 固定步长;
        _输入累计时间 += Mathf.Min(Time.deltaTime, 0.25f);

        int 本次步数 = 0;
        while (_输入累计时间 >= 步长 && 本次步数 < 单帧最大补算次数)
        {
            _输入累计时间 -= 步长;
            本次步数++;
            本地预测一步(步长);
        }

        // 卡顿过久时不无限追帧，直接丢掉积压。
        if (本次步数 >= 单帧最大补算次数)
            _输入累计时间 = 0f;
    }

    private void 本地预测一步(float 步长)
    {
        Vector2 移动输入 = Vector2.ClampMagnitude(_输入.Player.Move.ReadValue<Vector2>(), 1f);

        _本地输入序号++;
        人类移动输入 输入 = new 人类移动输入
        {
            序号 = _本地输入序号,
            移动 = 移动输入,
            偏航角 = _本地偏航角,
            俯仰角 = _本地俯仰角,
            跳跃 = _跳跃缓存
        };
        _跳跃缓存 = false;

        // Host 模式（本地房间）下，本机角色和服务器权威对象是同一个物体。
        // 不能再先预测、再等 Command 在同一个物体上模拟一次，否则每个输入会 Move 两次（速度叠加）。
        // 这里直接走服务器处理函数：同样只按服务器规则模拟一次，只是省掉本机回环的网络延迟。
        if (isServer)
        {
            服务器处理输入(输入);
            return;
        }

        // 纯客户端先本地模拟并写入历史，再发命令等待服务器确认。
        Vector3 移动前位置 = transform.position;
        模拟一步(ref _预测状态, in 输入, 步长);
        _预测状态.确认序号 = 输入.序号;
        设置移动动画(有水平位移(移动前位置, transform.position));

        _历史.Add(new 预测项 { 输入 = 输入, 状态 = _预测状态 });
        if (_历史.Count > 历史容量)
            _历史.RemoveAt(0);

        Cmd发送输入(输入);
    }

    private void 应用本地视角()
    {
        transform.rotation = Quaternion.Euler(0f, _本地偏航角, 0f);
        if (视角节点 != null)
            视角节点.localRotation = Quaternion.Euler(_本地俯仰角, 0f, 0f);
    }

    // ---------------------------------------------------------------------
    // 服务器：唯一权威模拟入口
    // ---------------------------------------------------------------------

    [Command(channel = Channels.Reliable)]
    private void Cmd发送输入(人类移动输入 输入)
    {
        服务器处理输入(输入);
    }

    private void 服务器处理输入(人类移动输入 输入)
    {
        if (!isServer)
            return;

        if (!_有服务器状态)
            return;

        // 重复、过期序号直接丢弃。
        if (输入.序号 == 0 || 输入.序号 <= _服务器状态.确认序号)
            return;

        if (!输入有效(输入))
            return;

        // 服务器不信任客户端提交的移动方向和视角，先按规则钳制。
        人类移动输入 已校验 = 输入;
        已校验.移动 = Vector2.ClampMagnitude(输入.移动, 1f);
        已校验.偏航角 = Mathf.Repeat(输入.偏航角, 360f);
        已校验.俯仰角 = Mathf.Clamp(规范化俯仰角(输入.俯仰角), 俯仰下限, 俯仰上限);
        已校验.跳跃 = 输入.跳跃;

        Vector3 移动前位置 = transform.position;
        模拟一步(ref _服务器状态, in 已校验, 固定步长);
        _服务器状态.确认序号 = 已校验.序号;
        设置移动动画(有水平位移(移动前位置, transform.position));

        // Host 的本机角色：服务器模拟会按输入写根节点朝向，
        // 这里立即恢复当前最新视角，避免刚转过的鼠标被旧输入角度短暂拉回去。
        if (_本地控制)
            应用本地视角();

        Rpc同步状态(_服务器状态);
    }

    private void 模拟一步(ref 人类移动状态 状态, in 人类移动输入 输入, float 步长)
    {
        float 偏航角 = Mathf.Repeat(输入.偏航角, 360f);
        float 俯仰角 = Mathf.Clamp(规范化俯仰角(输入.俯仰角), 俯仰下限, 俯仰上限);

        状态.偏航角 = 偏航角;
        状态.俯仰角 = 俯仰角;
        transform.rotation = Quaternion.Euler(0f, 偏航角, 0f);

        // 使用状态里的着地标志，而不是每步直接读 cc.isGrounded。
        // 这样和解重放时第一帧也能按服务器确认的着地状态继续，结果与服务器一致。
        if (状态.着地)
        {
            if (状态.垂直速度 < 0f)
                状态.垂直速度 = 贴地速度;

            if (输入.跳跃)
                状态.垂直速度 = 跳跃速度;
        }
        else
        {
            状态.垂直速度 = Mathf.Max(状态.垂直速度 + 重力 * 步长, 最大下落速度);
        }

        Vector3 方向 = Quaternion.Euler(0f, 偏航角, 0f) * new Vector3(输入.移动.x, 0f, 输入.移动.y);
        if (方向.sqrMagnitude > 1f)
            方向.Normalize();

        _控制器.Move((方向 * 移动速度 + Vector3.up * 状态.垂直速度) * 步长);

        状态.位置 = transform.position;
        状态.着地 = _控制器.isGrounded;
    }

    private static bool 输入有效(in 人类移动输入 输入)
    {
        return 有限(输入.移动.x) && 有限(输入.移动.y) &&
               有限(输入.偏航角) && 有限(输入.俯仰角);
    }

    private static bool 有限(float 值)
    {
        return !float.IsNaN(值) && !float.IsInfinity(值);
    }

    // ---------------------------------------------------------------------
    // 服务器广播 -> 拥有者和解 / 其他客户端插值
    // ---------------------------------------------------------------------

    [ClientRpc(channel = Channels.Unreliable, includeOwner = true)]
    private void Rpc同步状态(人类移动状态 状态)
    {
        if (!_运行远端插值)
        {
            // 只有本地拥有者需要和解；Host 上的远端角色由服务器直接模拟，忽略即可。
            if (_本地控制)
                接收权威状态(状态);
            return;
        }

        接收远端状态(状态);
    }

    private void 接收权威状态(in 人类移动状态 权威状态)
    {
        // 不可靠通道不保证顺序：迟到的旧快照不能覆盖已经处理过的新状态。
        if (权威状态.确认序号 < _已处理确认序号)
            return;

        _已处理确认序号 = 权威状态.确认序号;
        _服务器状态 = 权威状态;
        _有服务器状态 = true;

        // Host 的本机角色：位移已经由服务器在同一个物体上模拟过一次，
        // 直接采用权威状态即可，不能再走“按历史把未确认输入重放一遍”，否则速度会叠加。
        if (isServer)
        {
            _预测状态 = 权威状态;
            _历史.Clear();
            return;
        }

        和解(权威状态);
    }

    private void 和解(in 人类移动状态 权威状态)
    {
        int 历史索引 = -1;
        for (int i = 0; i < _历史.Count; i++)
        {
            if (_历史[i].输入.序号 == 权威状态.确认序号)
            {
                历史索引 = i;
                break;
            }
        }

        if (历史索引 < 0)
        {
            // 比最早历史还旧的回包是迟到快照，不能用来覆盖更新的预测。
            if (_历史.Count > 0 && 权威状态.确认序号 < _历史[0].输入.序号)
                return;

            // 历史已被淘汰（或序号跳变）：只能硬同步，没有可重放的输入。
            _历史.Clear();
            硬校正(权威状态);
            应用本地视角();
            _和解次数++;
            return;
        }

        人类移动状态 预测时状态 = _历史[历史索引].状态;

        // 序号 <= 确认序号的输入服务器都已处理，不再重放。
        _历史.RemoveRange(0, 历史索引 + 1);

        float 位置误差 = Vector3.Distance(预测时状态.位置, 权威状态.位置);
        float 角度误差 = Mathf.Max(
            Mathf.Abs(Mathf.DeltaAngle(预测时状态.偏航角, 权威状态.偏航角)),
            Mathf.Abs(预测时状态.俯仰角 - 权威状态.俯仰角));
        _最近位置误差 = 位置误差;
        _最近角度误差 = 角度误差;

        // 小误差不纠正，避免每个快照都把玩家往回拽造成抖动。
        if (位置误差 <= 位置容差 && 角度误差 <= 角度容差)
            return;

        _和解次数++;
        bool 瞬移 = 位置误差 > 瞬移距离;

        // 从服务器确认的状态开始，重新跑一遍尚未确认的本地输入。
        // 偏航/俯仰是本地视角输入，按“当前最新视角”保留，不拿旧快照去覆盖鼠标转动。
        硬校正(权威状态);

        if (!瞬移)
        {
            for (int i = 0; i < _历史.Count; i++)
            {
                预测项 项 = _历史[i];
                人类移动状态 新状态 = _预测状态;
                模拟一步(ref 新状态, in 项.输入, 固定步长);
                新状态.确认序号 = 项.输入.序号;
                项.状态 = 新状态;
                _历史[i] = 项;
                _预测状态 = 新状态;
            }
        }
        else
        {
            _历史.Clear();
        }

        应用本地视角();
    }

    private void 硬校正(in 人类移动状态 状态)
    {
        bool 原本启用 = _控制器.enabled;
        if (原本启用)
            _控制器.enabled = false;

        transform.position = 状态.位置;
        transform.rotation = Quaternion.Euler(0f, 状态.偏航角, 0f);

        if (原本启用)
            _控制器.enabled = true;

        Physics.SyncTransforms();
        _预测状态 = 状态;
    }

    // ---------------------------------------------------------------------
    // 纯客户端的其他玩家：只跟随服务器快照
    // ---------------------------------------------------------------------

    private void 接收远端状态(in 人类移动状态 状态)
    {
        if (状态.确认序号 < _远端最后确认序号)
            return;

        _远端最后确认序号 = 状态.确认序号;
        设置移动动画(有水平位移(_有远端目标 ? _远端目标.位置 : transform.position, 状态.位置));

        // 出生后的第一帧或超远距离（传送）直接对齐，之后平滑追随。
        if (!_有远端目标 || Vector3.Distance(transform.position, 状态.位置) > 瞬移距离)
        {
            transform.position = 状态.位置;
            transform.rotation = Quaternion.Euler(0f, 状态.偏航角, 0f);
            if (视角节点 != null)
                视角节点.localRotation = Quaternion.Euler(状态.俯仰角, 0f, 0f);
        }

        _远端目标 = 状态;
        _有远端目标 = true;
    }

    private void 更新远端玩家()
    {
        if (!_有远端目标)
            return;

        // 指数平滑：帧率无关，不需要额外的快照缓冲。
        float 系数 = 1f - Mathf.Exp(-Mathf.Max(0.1f, 远端插值速度) * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, _远端目标.位置, 系数);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.Euler(0f, _远端目标.偏航角, 0f),
            系数);

        if (视角节点 != null)
        {
            视角节点.localRotation = Quaternion.Slerp(
                视角节点.localRotation,
                Quaternion.Euler(_远端目标.俯仰角, 0f, 0f),
                系数);
        }
    }

    /// <summary>
    /// 所有玩家根节点统一放到 Player 层，并关闭 Player ↔ Player 的物理碰撞。
    /// 只影响玩家之间：Player 对 Default 等场景层的碰撞保持不变，仍会被地面和墙阻挡。
    /// </summary>
    private void 关闭玩家间碰撞()
    {
        int 玩家层 = LayerMask.NameToLayer("Player");
        if (玩家层 < 0)
            玩家层 = 7;

        gameObject.layer = 玩家层;
        Physics.IgnoreLayerCollision(玩家层, 玩家层, true);
        _控制器.excludeLayers = _控制器.excludeLayers.value | (1 << 玩家层);
    }

    private static bool 有水平位移(Vector3 前, Vector3 后)
    {
        float 横移 = 后.x - 前.x;
        float 纵移 = 后.z - 前.z;
        return 横移 * 横移 + 纵移 * 纵移 > 动画位移阈值平方;
    }

    private void 设置移动动画(bool 是否移动)
    {
        if (_动画器 == null)
            return;

        if (_动画状态已设置 && _上次移动动画状态 == 是否移动)
            return;

        _动画状态已设置 = true;
        _上次移动动画状态 = 是否移动;
        _动画器.SetBool(移动动画参数, 是否移动);
    }

    private void 设置本机角色模型可见(bool 可见)
    {
        if (!隐藏本机角色模型)
            return;

        if (_本机角色模型 == null)
        {
            Transform 模型节点 = transform.Find("角色模型挂载");
            if (模型节点 != null)
                _本机角色模型 = 模型节点.gameObject;
        }

        if (_本机角色模型 != null && _本机角色模型.activeSelf != 可见)
            _本机角色模型.SetActive(可见);
    }

    private static float 规范化俯仰角(float 角度)
    {
        // localEulerAngles 在 0~360 之间；把 270 这类角度还原成 -90。
        float 结果 = 角度 % 360f;
        if (结果 > 180f)
            结果 -= 360f;
        return 结果;
    }
}
