using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class 多人游戏_角色_当前对局_列表 : NetworkBehaviour
{
    // 角色列表（只由服务端修改）
    private readonly SyncList<角色列表项> _角色列表 = new SyncList<角色列表项>();
    public IReadOnlyList<角色列表项> 角色列表 => _角色列表;
    [Serializable]
    public struct 角色列表项
    {
        public uint ID;
        public GameObject 角色;
    }
    
    [Server]
    public void 添加角色(uint ID, GameObject 角色)
    {
        if (ID == 0 || 角色 == null)
        {
            Debug.LogError($"[{nameof(多人游戏_角色_当前对局_列表)}] 添加角色时ID或角色为空");
            return;
        }

        if (!角色.TryGetComponent(out NetworkIdentity 角色身份))
        {
            Debug.LogError($"[{nameof(多人游戏_角色_当前对局_列表)}] 角色缺少 NetworkIdentity，无法生成和同步");
            return;
        }

        // 角色是回合中额外生成的网络对象：必须生成并设置所属连接，
        // 客户端的 Command 才有权限，SyncList 里的 GameObject 引用也才能正确还原。
        if (角色身份.netId == 0)
        {
            NetworkConnectionToClient 所属连接 = 查找所属连接(ID);
            if (所属连接 == null)
            {
                Debug.LogError($"[{nameof(多人游戏_角色_当前对局_列表)}] 找不到玩家 {ID} 的连接，无法生成角色");
                Destroy(角色);
                return;
            }

            NetworkServer.Spawn(角色, 所属连接);
        }

        _角色列表.Add(new 角色列表项 { ID = ID, 角色 = 角色 });
    }

    [Server]
    private static NetworkConnectionToClient 查找所属连接(uint 玩家ID)
    {
        // 玩家列表保存了业务玩家ID和对应的玩家对象网络ID，业务ID以后变化也不会影响查找。
        多人游戏_玩家列表 玩家列表组件 = FindAnyObjectByType<多人游戏_玩家列表>();
        if (玩家列表组件 != null)
        {
            foreach (var 项 in 玩家列表组件.玩家列表)
            {
                if (项.玩家ID != 玩家ID)
                    continue;

                if (NetworkServer.spawned.TryGetValue(项.玩家对象网络ID, out NetworkIdentity 玩家身份))
                    return 玩家身份 != null ? 玩家身份.connectionToClient : null;
            }
        }

        return null;
    }
    [Server]
    public void 移除角色(uint ID)
    {
        // 移除ID对应的角色GameObject
        foreach (var item in _角色列表)
        {
            if (item.ID == ID)
            {
                Destroy(item.角色);
                _角色列表.Remove(item);
                return;
            }
        }
    }
    [Server]
    public void 替换角色(uint ID, GameObject 新角色)
    {
        移除角色(ID);
        添加角色(ID, 新角色);
    }
    
    public uint 获取角色ID(GameObject 角色)
    {
        foreach (var item in _角色列表)
        {
            if (item.角色 == 角色)
                return item.ID;
        }
        return 0;
    }
}
