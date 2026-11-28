using System;
using Mirror;
using UnityEngine;
using UnityEngine.Serialization;
using Random = System.Random;

public class 多人游戏_玩家信息 : NetworkBehaviour
{ 
    [SyncVar]
    public string playerName ;
    [SyncVar]
    public bool isOnline;
    
    // 仅服务器
    public string vToken;
    
    [Command]
    public void CmdSetName(string name)
    {
        playerName = name;
    }

    public override void OnStartServer()
    {
        // 随机数
        string random = new Random().Next(1000, 9999).ToString();
        playerName = $"测试玩家{ random }";
        vToken = random;               // 真实 token 可由外部登录逻辑赋值
        isOnline = true;
    }
}
