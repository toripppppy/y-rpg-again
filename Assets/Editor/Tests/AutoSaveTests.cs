using NUnit.Framework;

public class AutoSaveTests
{
    private AutoSaveTrigger trigger;

    [SetUp]
    public void SetUp()
    {
        trigger = new AutoSaveTrigger();
    }

    [Test]
    public void ターンが変わらなければ保存しない()
    {
        Assert.IsFalse(trigger.TakeDue(true));
        Assert.IsFalse(trigger.TakeDue(false));
    }

    [Test]
    public void 出来事が終わったときに1回だけ保存する()
    {
        trigger.TurnChanged();
        Assert.IsFalse(trigger.TakeDue(true));
        trigger.TurnChanged();
        Assert.IsFalse(trigger.TakeDue(true));
        Assert.IsTrue(trigger.TakeDue(false));
        Assert.IsFalse(trigger.TakeDue(false));

        trigger.TurnChanged();
        Assert.IsTrue(trigger.TakeDue(false));
    }

    [Test]
    public void ロードで届いた通知では保存しない()
    {
        trigger.TurnChanged();
        trigger.Cancel();
        Assert.IsFalse(trigger.TakeDue(false));
    }

    [Test]
    public void 表示は滑らかに点滅して消える()
    {
        Assert.AreEqual(0f, AutoSaveIndicator.AlphaAt(0f, true), 0.001f);
        Assert.AreEqual(0f, AutoSaveIndicator.AlphaAt(60f, true));

        float previous = 0f;
        float brightest = 0f;
        for (float seconds = 0f; seconds < 5f; seconds += 1f / 60f)
        {
            float alpha = AutoSaveIndicator.AlphaAt(seconds, true);
            Assert.AreEqual(previous, alpha, 0.1f, $"{seconds} 秒で急に変わる");
            previous = alpha;
            brightest = UnityEngine.Mathf.Max(brightest, alpha);
        }
        Assert.AreEqual(1f, brightest, 0.01f);
    }

    [Test]
    public void 失敗の表示は点滅させない()
    {
        Assert.AreEqual(1f, AutoSaveIndicator.AlphaAt(0.1f, false));
        Assert.AreEqual(1f, AutoSaveIndicator.AlphaAt(1f, false));
        Assert.AreEqual(0f, AutoSaveIndicator.AlphaAt(60f, false));
    }
}
