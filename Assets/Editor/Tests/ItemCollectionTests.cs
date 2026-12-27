using NUnit.Framework;
using UnityEngine;

public class ItemCollectionTests
{
    private const string Key = "CollectItemBit";

    private Texture2D texture;
    private Sprite sprite;
    private bool hadKey;
    private int savedBit;

    [SetUp]
    public void SetUp()
    {
        // PlayerPrefsは実際のゲームと共有されるため、必ず元に戻す
        hadKey = PlayerPrefs.HasKey(Key);
        savedBit = PlayerPrefs.GetInt(Key, 0);
        texture = new Texture2D(1, 1);
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadKey) PlayerPrefs.SetInt(Key, savedBit);
        else PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        Object.DestroyImmediate(sprite);
        Object.DestroyImmediate(texture);
    }

    private Item CreateItem(int id)
    {
        return new Item(id, "アイテム" + id, "", sprite);
    }

    [Test]
    public void 取得すると該当アイテムだけが記録される()
    {
        var collection = new ItemCollection();
        Assert.IsTrue(collection.Collect(CreateItem(2)));
        CollectionAssert.AreEquivalent(new[] { 2 }, collection.CollectedItemIds);
        Assert.IsFalse(collection.Contains(1));
    }

    [Test]
    public void 同じアイテムを2回取得しても変わらない()
    {
        var collection = new ItemCollection();
        collection.Collect(CreateItem(1));
        Assert.IsFalse(collection.Collect(CreateItem(1)));
        CollectionAssert.AreEquivalent(new[] { 1 }, collection.CollectedItemIds);
    }

    [Test]
    public void 保存されたビット列から取得状況を読み込む()
    {
        PlayerPrefs.SetInt(Key, 0b101);
        CollectionAssert.AreEquivalent(new[] { 0, 2 }, new PlayerPrefsItemRepository().Load().CollectedItemIds);
    }

    [Test]
    public void 保存した取得状況を読み戻せる()
    {
        var repository = new PlayerPrefsItemRepository();
        repository.Save(ItemCollection.Restore(new[] { 0, 8, 31 }));
        CollectionAssert.AreEquivalent(new[] { 0, 8, 31 }, repository.Load().CollectedItemIds);
    }
}
