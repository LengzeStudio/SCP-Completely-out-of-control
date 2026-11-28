using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class 多人游戏_玩家列表 : NetworkBehaviour
{
    [System.Serializable]
    public class 玩家List
    {
        public uint PlayerId;
        public GameObject PlayerGameObject;
    }
    public SyncList<玩家List> PlayerList;
    public static 多人游戏_玩家列表 singleton;
    void Awake()
    {
        singleton = this;
    }
}
