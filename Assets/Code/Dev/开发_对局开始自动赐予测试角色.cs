using System;
using Mirror;
using UnityEngine;

public class 开发_对局开始自动赐予测试角色 : NetworkBehaviour
{
    public GameObject 测试角色;
    private 多人游戏_角色_当前对局_列表 _当前对局角色列表;
    private 多人游戏_玩家列表 _玩家列表;
    public override void OnStartServer()
    {
        base.OnStartServer();
        if (!isServer)
            return;
        _当前对局角色列表 = FindAnyObjectByType<多人游戏_角色_当前对局_列表>();
        _玩家列表 = FindAnyObjectByType<多人游戏_玩家列表>();
        多人游戏_回合控制器.OnRoundStarted += 赋予角色;
    }

    public override void OnStopServer()
    {
        base.OnStopServer();
        if (!isServer)
            return;
        多人游戏_回合控制器.OnRoundStarted -= 赋予角色;
    }

    void 赋予角色()
    {
        Debug.Log($"[{nameof(开发_对局开始自动赐予测试角色)}] 赋予角色");
        foreach (var item in _玩家列表.玩家列表)
        {
            // 角色单独生成，不会走 NetworkManager 的出生点逻辑；
            // 复制对应玩家对象的出生位置，避免测试角色生成在地面以下。
            GameObject 玩家对象 = 多人游戏_玩家列表.查找玩家对象(item.玩家对象网络ID);
            Vector3 出生位置 = 玩家对象 != null ? 玩家对象.transform.position : Vector3.up * 1.05f;
            Quaternion 出生旋转 = 玩家对象 != null ? 玩家对象.transform.rotation : Quaternion.identity;
            var obj = Instantiate(测试角色, 出生位置, 出生旋转);
            if (obj.GetComponent<人类移动>())
            {
                obj.GetComponent<人类移动>().可控玩家ID = item.玩家ID;
            }
            else
            {
                Debug.LogError($"[{nameof(开发_对局开始自动赐予测试角色)}] 测试角色缺少人类移动组件");
            }
            _当前对局角色列表.添加角色(item.玩家ID, obj);
        }
    }
}
