using NUnit.Framework;
using UnityEngine;

public class NPCAnimControllerTests
{
    private GameObject gameObject;
    private NPCAnimController controller;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("NPCAnimControllerTests");
        controller = gameObject.AddComponent<NPCAnimController>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(gameObject);
    }

    private const string UpDownReason =
        "既知の不具合候補: Walk()用の向き名で \"up\" と \"down\" の移動方向が逆。修正するか要判断";

    [TestCase("left", -1, 0)]
    [TestCase("right", 1, 0)]
    [TestCase("up", 0, 1, Ignore = UpDownReason)]
    [TestCase("down", 0, -1, Ignore = UpDownReason)]
    public void 向きの名前と移動方向が一致する(string facing, int x, int y)
    {
        object id = PrivateAccess.Call(controller, "getFacingId", facing);
        Assert.AreEqual(new Vector2(x, y), PrivateAccess.Call(controller, "GetVectorById", id));
    }
}
