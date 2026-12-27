using System;
using UnityEngine;
using Mirror;

public class 多人游戏_回合控制器 : NetworkBehaviour
{
    [SerializeField] private GameObject 回合控制器面板;

    // 只由服务端修改
    [SyncVar(hook = nameof(OnRoundStartedChanged))]
    private bool roundStarted;

    public bool RoundStarted => roundStarted;
    
    public static event Action OnRoundStarted;

    /// <summary>开始回合</summary>
    [Server]
    public void 开始回合()
    {
        if (roundStarted) return;

        Debug.Log($"[{nameof(多人游戏_回合控制器)}] 开始回合");
        roundStarted = true;
    }

    /// <summary>结束回合，供多回合赛制使用</summary>
    [Server]
    public void 结束回合()
    {
        if (!roundStarted) return;

        Debug.Log($"[{nameof(多人游戏_回合控制器)}] 结束回合");
        roundStarted = false;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        // 处理中途加入的客户端：初始 SyncVar 已在 OnStartClient 前完成反序列化
        ApplyRoundState(roundStarted);
    }

    // 远程客户端在 SyncVar 变化时调用
    private void OnRoundStartedChanged(bool oldValue, bool newValue)
    {
        ApplyRoundState(newValue);
    }

    private void ApplyRoundState(bool started)
    {
        if (回合控制器面板 != null)
            回合控制器面板.SetActive(!started);
        
        if (started)
            OnRoundStarted?.Invoke();
    }
}