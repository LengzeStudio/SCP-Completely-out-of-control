using System;
using TMPro;
using UnityEngine;

public class 回合等待器 : MonoBehaviour
{
    public GameObject 回合等待界面;
    public TMP_Text 回合等待界面_文字;
    public TMP_Text 回合等待界面_玩家数;

    private void Update()
    {
        if (多人_状态_对局开启.singleton == null)
        {
            return;
        }
        回合等待界面.SetActive(!多人_状态_对局开启.singleton.isStart);
        if (!多人_状态_对局开启.singleton.isStartTime)
        {
            回合等待界面_文字.text = "等待玩家加入";
        }
        else
        {
            回合等待界面_文字.text = "回合即将开启";
        }
        回合等待界面_玩家数.text = 多人游戏_玩家列表.singleton.PlayerList.Count.ToString();
    }
}
