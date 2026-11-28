using System.Collections.Generic;
using UnityEngine;

public class 多人游戏_玩家列表 : MonoBehaviour
{
    [System.Serializable]
    public class 玩家List
    {
        public uint PlayerId;
        public GameObject PlayerGameObject;
    }
    public List<玩家List> PlayerList = new List<玩家List>();
    public static 多人游戏_玩家列表 singleton;
    void Awake()
    {
        singleton = this;
    }
}
