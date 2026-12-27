using System;
using UnityEngine;
using UnityEngine.UI;

public class 主题色_设置_图像颜色 : MonoBehaviour
{
    public Image 图像;
    public Color DebugColor = Color.clear;

    private void OnEnable()
    {
        if (图像 == null)
            return;
        主题色.OnMainColorChanged += UpdateImageColor;
        图像.color = _当前颜色;
    }
    
    private void OnDisable()
    {
        if (图像 == null)
            return;
        主题色.OnMainColorChanged -= UpdateImageColor;
    }
    
    private void UpdateImageColor(Color color)
    {
        图像.color = _当前颜色;
    }

    public void OnValidate()
    {
        if (!Application.isPlaying)
            return;
        
        // 更新图像颜色
        图像.color = _当前颜色;
    }

    private Color _当前颜色
    {
        get
        {
            if (DebugColor != Color.clear)
            {
                return DebugColor;
            }
            return 主题色.MainColor;
        }
    }
}
