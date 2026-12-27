using NUnit.Framework;
using UnityEngine;

public class PlayerProfileServiceTests
{
    private GameObject gameObject;
    private PlayerProfileService service;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("PlayerProfileServiceTests");
        service = gameObject.AddComponent<PlayerProfileService>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(gameObject);
    }

    [Test]
    public void 名前とレベルとXPを復元できる()
    {
        service.Restore("勇者", 50, 5);
        Assert.AreEqual("勇者", service.Profile.Name.Value);
        Assert.AreEqual(50, service.Profile.Level.Value);
        Assert.AreEqual(5, service.Profile.Xp.Value);
    }

    [TestCase("")]
    [TestCase(null)]
    public void 名前の登録前に戻すとプロフィールはなくなる(string name)
    {
        service.Restore("勇者", 50, 5);
        service.Restore(name, 1, 0);
        Assert.IsNull(service.Profile);
    }
}
