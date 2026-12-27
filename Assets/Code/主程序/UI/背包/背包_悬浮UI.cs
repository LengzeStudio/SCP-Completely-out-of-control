using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 背包环形选项的悬浮高亮。
/// 不走 UI 射线命中：以背包中心为圆心，按鼠标相对圆心的角度把 360° 等分为 8 个扇区，
/// 每个选项对应一个扇区；鼠标位于中心圆形区域内时不切换当前的悬浮项。
/// </summary>
public class 背包_悬浮UI : MonoBehaviour
{
    public Image 图像;

    [Tooltip("中心圆形区域的半径（背包根节点的本地坐标）。鼠标进入该范围后保持当前悬浮项不变。")]
    public float 中心区域半径 = 170f;

    /// <summary>360° 等分的格数</summary>
    private const int 扇区数量 = 8;

    private const float 扇区角度 = 360f / 扇区数量;

    private RectTransform _根;
    private Canvas _画布;

    private void Awake()
    {
        _根 = transform.parent as RectTransform;
        if (_根 != null)
            _画布 = _根.GetComponentInParent<Canvas>();
    }

    private void OnDisable()
    {
        if (图像 != null)
            图像.color = Color.clear;
    }

    private void Update()
    {
        if (图像 == null || _根 == null)
            return;

        Camera 相机 = null;
        if (_画布 != null && _画布.renderMode != RenderMode.ScreenSpaceOverlay)
            相机 = _画布.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_根, Input.mousePosition, 相机, out Vector2 本地坐标))
            return;

        Vector2 圆心 = _根.rect.center;
        Vector2 鼠标方向 = 本地坐标 - 圆心;

        // 中心圆形区域：不切换悬浮，保留进入中心前的悬浮项
        float 半径 = Mathf.Max(0f, 中心区域半径);
        if (鼠标方向.sqrMagnitude < 半径 * 半径)
            return;

        float 鼠标角度 = Mathf.Atan2(鼠标方向.y, 鼠标方向.x) * Mathf.Rad2Deg;
        float 基准角度 = 获取基准角度(圆心);
        float 本项角度 = 获取角度(圆心);

        // 以第一个选项的方向为 0 号扇区的中心，每 45° 一格
        int 本项扇区 = Mathf.RoundToInt(Mathf.DeltaAngle(基准角度, 本项角度) / 扇区角度);
        本项扇区 = ((本项扇区 % 扇区数量) + 扇区数量) % 扇区数量;

        int 鼠标扇区 = Mathf.FloorToInt(Mathf.Repeat(鼠标角度 - 基准角度 + 扇区角度 * 0.5f, 360f) / 扇区角度) % 扇区数量;

        bool 悬浮 = 本项扇区 == 鼠标扇区;
        Color 目标颜色 = 悬浮 ? 主题色.MainColor : Color.clear;
        if (图像.color != 目标颜色)
            图像.color = 目标颜色;
    }

    /// <summary>取第一个带本组件的兄弟选项的方向角，作为扇区划分的基准</summary>
    private float 获取基准角度(Vector2 圆心)
    {
        for (int i = 0; i < _根.childCount; i++)
        {
            Transform 子项 = _根.GetChild(i);
            if (!子项.gameObject.activeInHierarchy || 子项.GetComponent<背包_悬浮UI>() == null)
                continue;

            Vector2 方向 = (Vector2)_根.InverseTransformPoint(子项.position) - 圆心;
            if (方向.sqrMagnitude > 0.0001f)
                return Mathf.Atan2(方向.y, 方向.x) * Mathf.Rad2Deg;
        }

        return 获取角度(圆心);
    }

    /// <summary>本选项相对背包圆心的方向角</summary>
    private float 获取角度(Vector2 圆心)
    {
        Vector2 方向 = (Vector2)_根.InverseTransformPoint(transform.position) - 圆心;
        return Mathf.Atan2(方向.y, 方向.x) * Mathf.Rad2Deg;
    }
}
