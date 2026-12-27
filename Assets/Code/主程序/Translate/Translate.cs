using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
public class Translate : MonoBehaviour
{
    // 创建翻译
    public Dictionary<string, string> translateDict;
    public event Action onTranslateReload;
    
    // 翻译文件夹路径
    private string translatePath = "Translate";
    // 默认语言
    private string defaultLanguage = "zh";

    public static Translate Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<Translate>();
                if (instance == null)
                {
                    var obj = new GameObject("Translate");
                    obj.AddComponent<Translate>();
                }
            }
            return instance;
        }
    }
    private static Translate instance;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this);
            Init();
        }
        else
        {
            if (instance != this)
            {
                Destroy(this);
            }
        }
    }

    private void Init()
    {
        var path = Path.Combine(Application.streamingAssetsPath, translatePath);
        Debug.Log($"Translate path: {path}");

        // 获取PlayerPrefs中的语言设置，如果没有则使用默认语言
        string language = PlayerPrefs.GetString("Language", defaultLanguage);
        Debug.Log($"User Language: {language}");

        // 加载翻译文件
        path = Path.Combine(path, language);
        Debug.Log($"Translate file path: {path}");
        
        // 检查翻译文件夹是否存在
        if (!Directory.Exists(path))
        {
            Debug.LogError("Translate directory not found");
            return;
        }

        // 获取当前文件夹下的所有文件
        string[] files = Directory.GetFiles(path);

        // 将每个文件加载到翻译字典中
        translateDict = new Dictionary<string, string>();

        string allText = "";
        // 累加所有文件内容
        foreach (string file in files)
        {
            allText += File.ReadAllText(file);
        }

        // 解析所有文件内容
        string[] lines = allText.Split('\n');
        foreach (string line in lines)
        {
            string[] parts = line.Split('=');
            if (parts.Length == 2)
            {
                // 判断字典中是否已存在该键
                if (!translateDict.ContainsKey(parts[0]))
                {
                    translateDict.Add(parts[0], parts[1]);
                }
                else
                {
                    Debug.LogWarning($"Key {parts[0]} already exists in translate dictionary");
                }
            }
        }

        Debug.Log($"Translate dictionary size: {translateDict.Count}");
    }
    
    public string TranslateText(string key)
    {
        if (translateDict.ContainsKey(key))
        {
            return translateDict[key];
        }
        else
        {
            Debug.LogWarning($"Key {key} not found in translate dictionary");
            return $"Not found KEY:{key}";
        }
    }
    public void Reload()
    {
        Init();
        onTranslateReload?.Invoke();
    }
}