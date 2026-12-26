using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class UI_文本_版本号 : MonoBehaviour
{
    private Text _text;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
        _text = GetComponent<Text>();
        _text.text = Version.版本号;
    }
}
