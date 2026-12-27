using NUnit.Framework;

public class GameSaveDataTests
{
    private static GameSaveData Valid()
    {
        var data = new GameSaveData { turn = 3 };
        data.storyObjects.Add(new StoryObjectSaveData { id = "a" });
        data.storyObjects.Add(new StoryObjectSaveData { id = "b" });
        return data;
    }

    [Test]
    public void 正しい内容なら問題なし()
    {
        Assert.IsNull(Valid().FindProblem());
    }

    [Test]
    public void 違う版や不正な値は復元に使えない()
    {
        var data = Valid(); data.version = GameSaveData.CurrentVersion + 1;
        Assert.IsNotNull(data.FindProblem());

        data = Valid(); data.turn = 0;
        Assert.IsNotNull(data.FindProblem());

        data = Valid(); data.player = null;
        Assert.IsNotNull(data.FindProblem());

        data = Valid(); data.player.level = 0;
        Assert.IsNotNull(data.FindProblem());
    }

    [Test]
    public void 同じIDのオブジェクトが2つあると復元に使えない()
    {
        var data = Valid();
        data.storyObjects[1].id = "a";
        Assert.IsNotNull(data.FindProblem());
    }
}
