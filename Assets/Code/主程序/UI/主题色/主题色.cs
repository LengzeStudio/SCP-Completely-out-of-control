using System;
using UnityEngine;

public class 主题色
{
    /// <summary>
    /// 主题色,如果需要修改请使用 SetMainColor 方法
    /// </summary>
    public static Color MainColor { get; private set; } = new Color32(230, 126, 34, 255);
    
    /// <summary>
    /// 主题色改变事件
    /// </summary>
    public static event Action<Color> OnMainColorChanged;
    
    /// <summary>
    /// 设置主题色
    /// </summary>
    /// <param name="color">主题色</param>
    public static void SetMainColor(Color color)
    {
        MainColor = color;
        OnMainColorChanged?.Invoke(color);
    }
}
