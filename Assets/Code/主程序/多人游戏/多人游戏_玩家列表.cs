using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class 多人游戏_玩家列表 : NetworkBehaviour
{
    // 玩家列表（只由服务端修改）
    private readonly SyncList<玩家列表项> _玩家列表 = new SyncList<玩家列表项>();
    public IReadOnlyList<玩家列表项> 玩家列表 => _玩家列表;

    [System.Serializable]
    public struct 玩家列表项
    {
        public uint 玩家ID;         // 业务玩家 ID
        public uint 玩家对象网络ID; // 对应 NetworkIdentity.netId，0 表示无效
        public string 玩家名称;
    }

    /// <summary>把玩家加入列表。玩家对象必须已在服务端生成并带 NetworkIdentity。</summary>
    [Server]
    public void 添加玩家(uint 玩家ID, string 玩家名称, GameObject 玩家对象)
    {
        if (玩家对象 == null || !玩家对象.TryGetComponent(out NetworkIdentity identity) || identity.netId == 0)
        {
            Debug.LogWarning($"[{nameof(多人游戏_玩家列表)}] 玩家对象无效或尚未生成，无法加入列表：{玩家名称}");
            return;
        }

        var 新项 = new 玩家列表项
        {
            玩家ID = 玩家ID,
            玩家对象网络ID = identity.netId,
            玩家名称 = 玩家名称
        };

        for (int i = 0; i < _玩家列表.Count; i++)
        {
            if (_玩家列表[i].玩家ID == 玩家ID)
            {
                _玩家列表[i] = 新项;
                return;
            }
        }

        _玩家列表.Add(新项);
    }

    [Server]
    public void 移除玩家(uint 玩家ID)
    {
        for (int i = 0; i < _玩家列表.Count; i++)
        {
            if (_玩家列表[i].玩家ID == 玩家ID)
            {
                _玩家列表.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>按 netId 在本地查找玩家对象；对象尚未生成或对客户端不可见时返回 null。</summary>
    public static GameObject 查找玩家对象(uint 网络ID)
    {
        if (网络ID == 0) return null;

        if (NetworkClient.spawned.TryGetValue(网络ID, out NetworkIdentity identity))
            return identity.gameObject;

        if (NetworkServer.active && NetworkServer.spawned.TryGetValue(网络ID, out identity))
            return identity.gameObject;

        return null;
    }

    private int _上次玩家数量 = -1;

    private void Update()
    {
        // 主机模式下 isServer 和 isClient 同时为 true，所以这里必须判断 isServer。
        if (!isServer) return;

        // 仅在数量变化时打印，避免每帧刷日志。
        int 数量 = 玩家列表.Count;
        if (数量 == _上次玩家数量) return;

        _上次玩家数量 = 数量;
        Debug.Log($"[{nameof(多人游戏_玩家列表)}] 玩家数量：{数量}");
    }
}
