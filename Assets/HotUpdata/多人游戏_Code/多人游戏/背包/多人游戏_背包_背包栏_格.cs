using UnityEngine;
using UnityEngine.EventSystems;

// 悬浮和离开
public class 多人游戏_背包_背包栏_格 : MonoBehaviour,IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField]
    private int _debugObjId;
    private long _objId;
    public long objId
    {
        get => _objId;
        set
        {
            if (_objId == value) return;
            _objId = value;
            if (value != 0) { /* 后续逻辑 */ }
        }
    }
    
    private void OnValidate()
    {
        if (_debugObjId >= 0 && _debugObjId != (int)_objId)
        {
            _objId = _debugObjId;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_objId != 0)
        {
            UI_背包_物品描述.singleton.SetItemInfo(_objId);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UI_背包_物品描述.singleton.SetItemInfo(0);
    }
}
