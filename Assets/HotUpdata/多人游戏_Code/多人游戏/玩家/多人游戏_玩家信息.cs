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
    
    private int _playerNameLength = 32;
    
    [Command]
    public void CmdSetName(string name)
    {
        if (!isServer)
        {
            return;
        }
        // 只能有 {_playerNameLength} 个字符
        if (name.Length > _playerNameLength)
        {
            name = name.Substring(0, _playerNameLength);
        }
        playerName = name;
    }
    public override void OnStartClient()
    {
        if (!isClient)
        {
            return;
        }
        CmdSetName($"玩家");
    }
}
