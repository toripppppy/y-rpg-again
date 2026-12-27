using NUnit.Framework;

public class SaveCheckpointTests
{
    private SaveCheckpoint checkpoint;

    [SetUp]
    public void SetUp()
    {
        checkpoint = new SaveCheckpoint();
    }

    private int? ResolvedTurn(int currentTurn)
    {
        return checkpoint.Resolve(() => new GameSaveData { turn = currentTurn })?.turn;
    }

    private void Begin(int turn)
    {
        checkpoint.BeginEvent(() => new GameSaveData { turn = turn });
    }

    private void Observe(bool busy, int frames)
    {
        for (int i = 0; i < frames; i++) checkpoint.Observe(busy);
    }

    [Test]
    public void 待機中は現在の状態を使う()
    {
        Observe(false, 10);
        Assert.AreEqual(7, ResolvedTurn(7));
    }

    [Test]
    public void イベント中は開始直前の状態を使う()
    {
        Begin(7);
        Assert.AreEqual(7, ResolvedTurn(8));
        Observe(true, 10);
        Assert.AreEqual(7, ResolvedTurn(8));
    }

    [Test]
    public void イベントの中で別のイベントが始まっても最初の直前に戻す()
    {
        Begin(7);
        Observe(true, 5);
        Begin(9);
        Assert.AreEqual(7, ResolvedTurn(10));
    }

    [Test]
    public void 途中で一瞬止まってもイベントは続いている()
    {
        Begin(7);
        Observe(true, 5);
        Observe(false, SaveCheckpoint.IdleFramesToFinish - 1);
        Begin(8);
        Observe(true, 1);
        Observe(false, SaveCheckpoint.IdleFramesToFinish - 1);
        Assert.AreEqual(7, ResolvedTurn(9));
    }

    [Test]
    public void イベントが終われば現在の状態に戻り次の開始直前を控える()
    {
        Begin(7);
        Observe(true, 5);
        Observe(false, SaveCheckpoint.IdleFramesToFinish);
        Assert.AreEqual(8, ResolvedTurn(8));
        Begin(8);
        Assert.AreEqual(8, ResolvedTurn(9));
    }

    [Test]
    public void 直前の状態がないイベント中は保存できない()
    {
        Observe(true, 1);
        Assert.IsNull(ResolvedTurn(1));
        Begin(1);
        Assert.IsNull(ResolvedTurn(1));
    }
}
