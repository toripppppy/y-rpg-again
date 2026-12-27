using System;
using NUnit.Framework;

public class TurnMessageMapTests
{
    private static string Find(int turn, params string[] entries)
    {
        return TurnMessageMap.Parse(entries).GetMessageKey(turn);
    }

    [TestCase(1, null)]
    [TestCase(2, "reception")]
    [TestCase(4, "reception")]
    [TestCase(5, "reception")]
    [TestCase(6, null)]
    public void 範囲指定は両端を含む(int turn, string expected)
    {
        Assert.AreEqual(expected, Find(turn, "reception[2:5]"));
    }

    [TestCase(2, "reception")]
    [TestCase(3, null)]
    [TestCase(6, "reception")]
    [TestCase(8, "reception")]
    public void 列挙指定は書いたターンだけ反応する(int turn, string expected)
    {
        Assert.AreEqual(expected, Find(turn, "reception[2,6,8]"));
    }

    [TestCase(12, "reception")]
    [TestCase(1, null)]
    [TestCase(2, null)]
    public void 単独指定はそのターンだけ反応する(int turn, string expected)
    {
        Assert.AreEqual(expected, Find(turn, "reception[12]"));
    }

    [TestCase(1, "pachi-other")]
    [TestCase(5, "pachi")]
    [TestCase(7, "pachi2")]
    [TestCase(100, "pachi3")]
    [TestCase(8, null)]
    public void 複数の項目をターンで使い分ける(int turn, string expected)
    {
        Assert.AreEqual(expected,
            Find(turn, "pachi[5]", "pachi2[7]", "pachi3[11:100]", "pachi-other[1:4]"));
    }

    [TestCase("")]
    [TestCase("reception")]
    [TestCase("reception[2")]
    [TestCase("reception[2:5")]
    [TestCase("reception[2:15")]
    [TestCase("reception[5:2]")]
    [TestCase("reception[1:2:3]")]
    [TestCase("reception[a]")]
    [TestCase("reception[]")]
    [TestCase("[2]")]
    public void 書き間違いは例外になる(string text)
    {
        Assert.Throws<FormatException>(() => TurnMessageMap.Parse(new[] { text }));
    }
}
