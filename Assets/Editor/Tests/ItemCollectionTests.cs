using NUnit.Framework;
using UnityEngine;

public class ItemCollectionTests
{
    private Texture2D texture;
    private Sprite sprite;

    [SetUp]
    public void SetUp()
    {
        texture = new Texture2D(1, 1);
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
    }

    [TearDown]
    public void TearDown()
    {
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
    public void 取得済みのIDから復元し続きを取得できる()
    {
        ItemCollection collection = ItemCollection.Restore(new[] { 0, 8, 40 });
        collection.Collect(CreateItem(3));
        CollectionAssert.AreEquivalent(new[] { 0, 3, 8, 40 }, collection.CollectedItemIds);
    }

    [Test]
    public void 復元すると前の取得状況は残らず通知される()
    {
        var gameObject = new GameObject("ItemCollectionTests");
        try
        {
            var service = gameObject.AddComponent<ItemCollectionService>();
            int notified = 0;
            service.Restored += () => notified++;
            service.Restore(new[] { 1, 2 });
            service.Restore(new[] { 5 });
            CollectionAssert.AreEquivalent(new[] { 5 }, service.CollectedItemIds);
            Assert.AreEqual(2, notified);
        }
        finally
        {
            Object.DestroyImmediate(gameObject);
        }
    }
}
