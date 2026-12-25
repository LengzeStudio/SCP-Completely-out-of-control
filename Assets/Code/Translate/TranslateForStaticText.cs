using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TranslateForStaticText : MonoBehaviour
{
    private Text text1;
    private TMP_Text text2;
    public string TranslateKey = "KEY";
    
    void Awake()
    {
        text1 = GetComponent<Text>();
        text2 = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        Translate.Instance.onTranslateReload += Reload;
        Reload();
    }
    private void OnDisable()
    {
        Translate.Instance.onTranslateReload -= Reload;
    }

    /// <summary>
    /// 重新加载
    /// </summary>
    void Reload()
    {
        if (text1 != null)
        {
            text1.text = Translate.Instance.TranslateText(TranslateKey);
        }
        if (text2 != null)
        {
            text2.text = Translate.Instance.TranslateText(TranslateKey);
        }
    }
}
