using System;
using System.Collections;
using Mirror;
using UnityEngine;

public class 多人_状态_对局开启 : NetworkBehaviour
{
    [Tooltip("初始时间")]
    public int initTime = 10;
    [Tooltip("新玩家加时")]
    public int newPlayerTime = 5;
    [Tooltip("最大时间")]
    public int maxTime = 60;
    [SyncVar]
    public int time;
    public bool isStart;
    public bool isStartTime;
    
    public static 多人_状态_对局开启 singleton;
    void Awake()
    {
        singleton = this;
    }

    public void 开启计时()
    {
        time = initTime;
        // 开启协程
        StartCoroutine(计时());
    }
    public void 关闭计时()
    {
        StopCoroutine(计时());
        time = 0;
    }
    IEnumerator 计时()
    {
        yield return null;
        while (time>=0)
        {
            yield return new WaitForSeconds(1);
            time--;
        }
    }
    public void 加时()
    {
        if (time + newPlayerTime > maxTime)
        {
            time = maxTime;
        }
        else
        {
            time += newPlayerTime;
        }
    }

    public void Update()
    {
        if (isStart)
        {
            return;
        }
        if (多人游戏_玩家列表.singleton.PlayerList.Count > 1)
        {
            if (!isStartTime)
            {
                isStartTime = true;
                开启计时();
            }
        }
        else
        {
            isStartTime = false;
            关闭计时();
        }
    }
}
