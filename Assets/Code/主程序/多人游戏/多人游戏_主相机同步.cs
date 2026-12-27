using Mirror;
using UnityEngine;

/// <summary>
/// 场景 Main Camera 的同步组件：每帧把相机对齐到本机玩家在当前对局中的角色。
/// 角色归属不依赖 Mirror 的 isOwned，而是调用
/// 多人游戏_角色_当前对局_列表.获取角色ID(角色) 得到所属玩家 ID，再和本机玩家 ID 比较。
/// 挂在 Main Camera 上；角色预制体不再需要自带的 Camera 和 AudioListener。
/// </summary>
[DisallowMultipleComponent]
public class 多人游戏_主相机同步 : MonoBehaviour
{
    [Tooltip("当前对局角色列表。留空时自动在场景中查找。")]
    [SerializeField] private 多人游戏_角色_当前对局_列表 角色列表;

    [Header("平滑")]
    [Tooltip("是否对本机角色的相机做额外平滑。关闭后每帧硬对齐，画面跟随最直接。")]
    [SerializeField] private bool 启用平滑 = true;
    [Tooltip("位置平滑速度，越大越紧，越小越柔。")]
    [Min(0f)] [SerializeField] private float 位置平滑速度 = 40f;
    [Tooltip("朝向平滑速度，越大越紧，越小越柔。")]
    [Min(0f)] [SerializeField] private float 旋转平滑速度 = 55f;
    [Tooltip("相机离目标超过这个距离（传送、切角色）时直接对齐，不再平滑。")]
    [Min(0f)] [SerializeField] private float 瞬移距离 = 3f;

    public GameObject 当前角色 { get; private set; }
    public uint 当前玩家ID { get; private set; }

    private 多人游戏_玩家列表 _玩家列表;
    private GameObject _上次角色;
    private Vector3 _平滑位置;
    private Quaternion _平滑旋转 = Quaternion.identity;

    private void Awake()
    {
        if (角色列表 == null)
            角色列表 = FindAnyObjectByType<多人游戏_角色_当前对局_列表>();
    }

    // 等所有角色的本地移动/远端插值在 Update 里算完，再把主相机对齐到角色这一帧的最终视角。
    private void LateUpdate()
    {
        if (角色列表 == null)
        {
            角色列表 = FindAnyObjectByType<多人游戏_角色_当前对局_列表>();
            if (角色列表 == null)
            {
                当前角色 = null;
                当前玩家ID = 0;
                return;
            }
        }

        NetworkIdentity 本机玩家对象 = NetworkClient.localPlayer;
        当前玩家ID = 获取本机玩家ID(本机玩家对象);
        当前角色 = 查找本机角色();

        if (当前角色 == null)
        {
            _上次角色 = null;
            return;
        }

        人类移动 人类 = 当前角色.GetComponent<人类移动>();
        Transform 相机挂载 = 人类 != null ? 人类.相机节点 : 当前角色.transform.Find("相机挂载");
        if (相机挂载 == null)
        {
            _上次角色 = null;
            return;
        }

        Vector3 目标位置 = 相机挂载.position;
        Quaternion 目标旋转 = 相机挂载.rotation;

        // 关闭平滑、换了角色、或离目标很远（传送/出生）时直接对齐，避免相机从旧位置滑过去。
        bool 直接对齐 = !启用平滑
            || _上次角色 != 当前角色
            || Vector3.Distance(transform.position, 目标位置) > 瞬移距离
            || Quaternion.Angle(transform.rotation, 目标旋转) > 90f;
        _上次角色 = 当前角色;

        if (直接对齐 || 位置平滑速度 <= 0f && 旋转平滑速度 <= 0f)
        {
            _平滑位置 = 目标位置;
            _平滑旋转 = 目标旋转;
            transform.SetPositionAndRotation(_平滑位置, _平滑旋转);
            return;
        }

        // 用固定步长指数平滑：帧率或帧时间波动时，画面也不会忽快忽慢。
        if (位置平滑速度 > 0f)
            _平滑位置 = Vector3.Lerp(_平滑位置, 目标位置, 1f - Mathf.Exp(-位置平滑速度 * Time.fixedDeltaTime));
        else
            _平滑位置 = 目标位置;

        if (旋转平滑速度 > 0f)
            _平滑旋转 = Quaternion.Slerp(_平滑旋转, 目标旋转, 1f - Mathf.Exp(-旋转平滑速度 * Time.fixedDeltaTime));
        else
            _平滑旋转 = 目标旋转;

        transform.SetPositionAndRotation(_平滑位置, _平滑旋转);
    }

    private uint 获取本机玩家ID(NetworkIdentity 本机玩家对象)
    {
        if (本机玩家对象 == null)
            return 0;

        // 玩家列表里保存了业务玩家ID和玩家对象网络ID；先用网络ID找到本机玩家的业务ID。
        if (_玩家列表 == null)
            _玩家列表 = FindAnyObjectByType<多人游戏_玩家列表>();

        if (_玩家列表 != null)
        {
            var 玩家列表 = _玩家列表.玩家列表;
            for (int i = 0; i < 玩家列表.Count; i++)
            {
                if (玩家列表[i].玩家对象网络ID == 本机玩家对象.netId)
                    return 玩家列表[i].玩家ID;
            }
        }

        return 本机玩家对象.netId;
    }

    private GameObject 查找本机角色()
    {
        if (角色列表 == null || 当前玩家ID == 0)
            return null;

        var 列表 = 角色列表.角色列表;
        for (int i = 0; i < 列表.Count; i++)
        {
            var 项 = 列表[i];
            if (项.角色 == null)
                continue;

            // 通过角色列表提供的接口反查所属玩家 ID，再与本机玩家 ID 比较。
            if (角色列表.获取角色ID(项.角色) == 当前玩家ID)
                return 项.角色;
        }

        return null;
    }
}
