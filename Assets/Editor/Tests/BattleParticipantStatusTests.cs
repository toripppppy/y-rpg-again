using System;
using NUnit.Framework;

public class BattleParticipantStatusTests
{
    [TestCase(30, 70, false)]
    [TestCase(99, 1, false)]
    [TestCase(100, 0, true)]
    [TestCase(120, 0, true)]
    public void HPは0未満にならず0で倒れる(int damage, int expectedHp, bool expectedDefeated)
    {
        var status = BattleParticipantStatus.StartEnemyBattle(100);
        Assert.AreEqual(expectedDefeated, status.TakeDamage(damage));
        Assert.AreEqual(expectedHp, status.Hp.Value);
        Assert.AreEqual(expectedDefeated, status.IsDefeated);
    }

    // レベル50は森の戦闘後。ここでHPが増えないと、終盤のヌシに勝てない
    [TestCase(1, 100)]
    [TestCase(49, 100)]
    [TestCase(50, 300)]
    public void プレイヤーの初期HPはレベル50で300になる(int level, int expectedHp)
    {
        Assert.AreEqual(expectedHp, BattleParticipantStatus.StartPlayerBattle(level).Hp.Value);
    }

    [Test]
    public void 負のダメージは受け付けない()
    {
        var status = BattleParticipantStatus.StartEnemyBattle(100);
        Assert.Throws<ArgumentOutOfRangeException>(() => status.TakeDamage(-1));
    }
}
