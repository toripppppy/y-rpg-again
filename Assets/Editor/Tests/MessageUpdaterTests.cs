using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class MessageUpdaterTests
{
    private GameObject gameObject;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("MessageUpdaterTests");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(gameObject);
    }

    private MessageUpdater Create(params string[] messageList)
    {
        var updater = gameObject.AddComponent<MessageUpdater>();
        updater.messageList = new List<string>(messageList);
        PrivateAccess.Call(updater, "initMessageList");
        return updater;
    }

    [TestCase(1, null)]
    [TestCase(2, "reception")]
    [TestCase(4, "reception")]
    [TestCase(5, "reception")]
    [TestCase(6, null)]
    public void 範囲指定は両端を含む(int turn, string expected)
    {
        Assert.AreEqual(expected, Create("reception[2:5]").GetMessageByTurn(turn));
    }

    [TestCase(2, "reception")]
    [TestCase(3, null)]
    [TestCase(6, "reception")]
    [TestCase(8, "reception")]
    public void 列挙指定は書いたターンだけ反応する(int turn, string expected)
    {
        Assert.AreEqual(expected, Create("reception[2,6,8]").GetMessageByTurn(turn));
    }

    [TestCase(12, "reception")]
    [TestCase(1, null)]
    [TestCase(2, null)]
    public void 単独指定はそのターンだけ反応する(int turn, string expected)
    {
        Assert.AreEqual(expected, Create("reception[12]").GetMessageByTurn(turn));
    }

    [TestCase(1, "pachi-other")]
    [TestCase(5, "pachi")]
    [TestCase(7, "pachi2")]
    [TestCase(100, "pachi3")]
    [TestCase(8, null)]
    public void 複数の項目をターンで使い分ける(int turn, string expected)
    {
        var updater = Create("pachi[5]", "pachi2[7]", "pachi3[11:100]", "pachi-other[1:4]");
        Assert.AreEqual(expected, updater.GetMessageByTurn(turn));
    }

    // 以下は書き間違いに対する「現在の動作」の記録。望ましい仕様という意味ではない
    [TestCase("reception")]
    [TestCase("reception[2")]
    [TestCase("reception[2:5")]
    [TestCase("reception[a]")]
    public void 現状_書き間違いは例外になる(string text)
    {
        Assert.Throws<FormatException>(() => Create(text));
    }

    [TestCase("reception[2:15")]
    [TestCase("reception[5:2]")]
    public void 現状_一部の書き間違いは黙って無視される(string text)
    {
        var updater = Create(text);
        for (int turn = 0; turn <= 20; turn++) Assert.IsNull(updater.GetMessageByTurn(turn));
    }
}
