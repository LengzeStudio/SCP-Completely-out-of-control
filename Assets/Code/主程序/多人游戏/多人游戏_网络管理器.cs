using System;
using System.Collections;
using UnityEngine;
using Mirror;
using UnityEngine.SceneManagement;
using YooAsset;

public class 多人游戏_网络管理器 : NetworkManager
{
    private bool _正在加载场景;
    
    // 场景路径 SiteCN-21
    private string SiteCN_21 = "Assets/HotUpdata/多人模式/场景/SiteCN-21.unity";

    public override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 加载本地房间场景，场景加载完成后默认开启服务器。
    /// </summary>
    public void 开启本地房间()
    {
        开启本地房间(() => { 开启本地服务器(); });
    }
    
    public void 连接本地服务器()
    {
        开启本地房间(() => { 连接本地房间(); });
    }

    /// <summary>
    /// 加载本地房间场景，加载成功后触发 <paramref name="加载完成回调"/>。
    /// 未传入回调时默认开启服务器。
    /// </summary>
    public void 开启本地房间(Action 加载完成回调)
    {
        if (_正在加载场景)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 房间场景正在加载中，请勿重复调用");
            return;
        }

        StartCoroutine(加载场景(SiteCN_21, 加载完成回调));
    }
    
    
    IEnumerator 加载场景(string path, Action 加载完成回调)
    {
        var package = YooAssets.GetPackage("多人模式包");
        string location = path;
        var sceneMode = UnityEngine.SceneManagement.LoadSceneMode.Single;
        var physicsMode = LocalPhysicsMode.None;
        bool allowSceneActivation = true;
        SceneHandle handle = package.LoadSceneAsync(location, sceneMode, physicsMode, allowSceneActivation);
        _正在加载场景 = true;
        yield return handle;
        _正在加载场景 = false;

        if (handle.Status != EOperationStatus.Succeeded)
        {
            Debug.LogError($"<color=red>[多人游戏_网络管理器] 场景加载失败：{path}\n{handle.Error}</color>");
            yield break;
        }

        Debug.Log($"Scene name is {handle.SceneName}");

        // 场景已经加载并激活完毕，此时触发回调；没有回调则默认开启服务器。
        if (加载完成回调 != null)
        {
            加载完成回调.Invoke();
        }
        else
        {
            开启服务器();
        }
    }

    /// <summary>
    /// 在当前已加载完成的房间场景中开启服务器。
    /// </summary>
    private void 开启服务器()
    {
        if (NetworkServer.active)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 服务器已经开启");
            return;
        }

        StartServer();
    }
    /// <summary>
    /// 开启本地服务器
    /// </summary>
    private void 开启本地服务器()
    {
        if (NetworkServer.active)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 服务器已经开启");
            return;
        }

        StartHost();
    }
    
    private void 连接本地房间()
    {
        if (NetworkClient.isConnected)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 客户端已经连接");
            return;
        }

        StartClient();
    }

    // 玩家对象由服务端创建，所以玩家列表也必须在服务端维护。
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        base.OnServerAddPlayer(conn);

        if (conn.identity == null)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 玩家对象创建失败，未加入玩家列表");
            return;
        }

        var 玩家列表 = FindAnyObjectByType<多人游戏_玩家列表>();
        if (玩家列表 == null)
        {
            Debug.LogWarning("[多人游戏_网络管理器] 当前场景中没有 多人游戏_玩家列表");
            return;
        }

        玩家列表.添加玩家(conn.identity.netId, "Player", conn.identity.gameObject);
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        // base 会销毁玩家对象并把 conn.identity 置空，所以要先移除列表项。
        if (conn.identity != null)
        {
            var 玩家列表 = FindAnyObjectByType<多人游戏_玩家列表>();
            if (玩家列表 != null)
                玩家列表.移除玩家(conn.identity.netId);
        }

        base.OnServerDisconnect(conn);
    }
}
