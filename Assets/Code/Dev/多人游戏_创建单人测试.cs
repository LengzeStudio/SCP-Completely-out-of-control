using UnityEngine;

public class 多人游戏_创建单人测试 : MonoBehaviour
{
    public void 创建单人测试()
    {
        var _多人游戏_网络管理器 = FindAnyObjectByType<多人游戏_网络管理器>();
        _多人游戏_网络管理器.开启本地房间();
    }
    public void 连接本地房间()
    {
        var _多人游戏_网络管理器 = FindAnyObjectByType<多人游戏_网络管理器>();
        _多人游戏_网络管理器.连接本地服务器();
    }
}
