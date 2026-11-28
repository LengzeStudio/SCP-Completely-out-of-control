using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YooAsset;

public class UI_背包_物品描述 : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text itemNameText;// 物品名称
    public TMP_Text itemDescriptionText;// 物品描述
    public GameObject itemTypeList;// 物品类型列表
    public GameObject itemTypePrefab;// 物品类型预制体
    public GameObject itemDescriptionRootGameObject;// 物品描述根游戏对象
    public 物品数据 _物品数据;// 物品数据
    
    
    public static UI_背包_物品描述 singleton;
    void Awake()
    {
        singleton = this;
        // Test
        SetItemInfo(10000);
    }
    // 设置物品信息
    public void SetItemInfo(long itemID)
    {
        // 如果物品ID为0，则隐藏物品描述
        if (itemID == 0)
        {
            itemDescriptionRootGameObject.SetActive(false);
            return;
        }
        itemDescriptionRootGameObject.SetActive(true);
        bool noFind = false;
        物品数据Entity itemData = new 物品数据Entity();
        if (_物品数据 is null)
        {
            noFind = true;
        }
        else
        {
            // 查找数据
            itemData = _物品数据.Main.Find(x => x.id == itemID);
            if (itemData == null)
            {
                noFind = true;
            }
        }

        if (noFind)
        {
            var 替换 = new 物品数据Entity()
            {
                id = 0,
                name = "错误物品",
                introduction = $"物品ID: {itemID}",
                obj_type = new string[] { "错误物品" }
            };
            itemData = 替换;
        }
        
        // 设置UI
        itemNameText.text = itemData.name;
        itemDescriptionText.text = itemData.introduction;
        var itemTypeListForTable = itemData.obj_type;
        // 清空列表
        for (int i = itemTypeList.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(itemTypeList.transform.GetChild(i).gameObject);
        }
        // 添加列表
        foreach (var itemType in itemTypeListForTable)
        {
            var itemTypeGO = Instantiate(itemTypePrefab, itemTypeList.transform);
            itemTypeGO.GetComponentInChildren<TMP_Text>().text = itemType;
        }
    }
}
