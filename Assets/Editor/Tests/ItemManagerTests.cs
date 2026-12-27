using NUnit.Framework;
using UnityEngine;

public class ItemManagerTests
{
    private const string Key = "CollectItemBit";

    private GameObject gameObject;
    private ItemManager itemManager;
    private bool hadKey;
    private int savedBit;

    [SetUp]
    public void SetUp()
    {
        // PlayerPrefsは実際のゲームと共有されるため、必ず元に戻す
        hadKey = PlayerPrefs.HasKey(Key);
        savedBit = PlayerPrefs.GetInt(Key, 0);

        gameObject = new GameObject("ItemManagerTests");
        itemManager = gameObject.AddComponent<ItemManager>();
        itemManager.numberOfItems = 3;
        for (int i = 0; i < itemManager.numberOfItems; i++)
        {
            var child = new GameObject("Item" + i);
            child.transform.SetParent(gameObject.transform);
            child.AddComponent<Item>().itemId = i;
        }
    }

    [TearDown]
    public void TearDown()
    {
        if (hadKey) PlayerPrefs.SetInt(Key, savedBit);
        else PlayerPrefs.DeleteKey(Key);
        Object.DestroyImmediate(gameObject);
    }

    [Test]
    public void 保存されたビット列から取得状況を読み込む()
    {
        PlayerPrefs.SetInt(Key, 0b101);
        itemManager.LoadCollectItemBit();
        CollectionAssert.AreEqual(new[] { true, false, true }, itemManager.collectItemList);
    }

    [Test]
    public void 取得すると該当アイテムだけが記録される()
    {
        PlayerPrefs.SetInt(Key, 0b001);
        itemManager.LoadCollectItemBit();
        itemManager.AddCollectItemBit(2);

        CollectionAssert.AreEqual(new[] { true, false, true }, itemManager.collectItemList);
        Assert.AreEqual(0b101, PrivateAccess.Get<int>(itemManager, "collectItemBit"));
    }

    [Test]
    public void 同じアイテムを2回取得しても変わらない()
    {
        PlayerPrefs.SetInt(Key, 0);
        itemManager.LoadCollectItemBit();
        itemManager.AddCollectItemBit(1);
        itemManager.AddCollectItemBit(1);
        Assert.AreEqual(0b010, PrivateAccess.Get<int>(itemManager, "collectItemBit"));
    }

    [Test]
    public void GetItemは範囲外ならnullを返す()
    {
        PrivateAccess.Call(itemManager, "InitItems");
        Assert.IsNull(itemManager.GetItem(-1));
        Assert.AreEqual(0, itemManager.GetItem(0).itemId);
        Assert.AreEqual(2, itemManager.GetItem(2).itemId);
        Assert.IsNull(itemManager.GetItem(3));
    }
}
