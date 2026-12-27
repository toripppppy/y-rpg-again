using NUnit.Framework;
using UnityEngine;

public class BattleManagerTests
{
    private GameObject gameObject;
    private BattleManager battleManager;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("BattleManagerTests");
        battleManager = gameObject.AddComponent<BattleManager>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(gameObject);
    }

    [TestCase(3f, false, 30)]
    [TestCase(3f, true, 60)]
    [TestCase(0f, true, 0)]
    [TestCase(1.25f, false, 12)]
    public void ダメージは攻撃力の10倍でクリティカルは2倍(float atk, bool isCritical, int expected)
    {
        Assert.AreEqual(expected, PrivateAccess.Call(battleManager, "CalculateDamage", atk, isCritical));
    }
}
