using System;
using System.IO;
using NUnit.Framework;

public class SaveFileRepositoryTests
{
    private string directory;
    private string path;
    private SaveFileRepository repository;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "y-rpg-save-test-" + Guid.NewGuid());
        path = Path.Combine(directory, "save.json");
        repository = new SaveFileRepository(path);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    [Test]
    public void 保存した内容をすべて読み戻せる()
    {
        var data = new GameSaveData { turn = 17, savedAt = "2026-12-27 12:00" };
        data.player = new PlayerSaveData { name = "勇者\"改\"", level = 50, xp = 5, x = -1.25f, y = 30.5f };
        data.collectedItemIds.AddRange(new[] { 0, 3, 8 });
        data.music = new MusicSaveData { clip = "floor2", loop = true };
        data.storyObjects.Add(new StoryObjectSaveData
        {
            id = "Pachi", active = true, x = 0.5f, y = -26.5f, sprite = "pachi_1", alpha = 0.25f,
            fireOnCollision = true
        });

        Assert.IsFalse(repository.Exists);
        repository.Save(data);

        Assert.IsTrue(repository.TryLoad(out GameSaveData loaded, out string problem), problem);
        Assert.AreEqual(UnityEngine.JsonUtility.ToJson(data), UnityEngine.JsonUtility.ToJson(loaded));
        Assert.AreEqual("勇者\"改\"", loaded.player.name);
        Assert.AreEqual(-26.5f, loaded.storyObjects[0].y);
    }

    [Test]
    public void 上書きすると新しい内容だけが残る()
    {
        repository.Save(new GameSaveData { turn = 3 });
        repository.Save(new GameSaveData { turn = 5 });
        Assert.IsTrue(repository.TryLoad(out GameSaveData loaded, out _));
        Assert.AreEqual(5, loaded.turn);
        Assert.AreEqual(1, Directory.GetFiles(directory).Length);
    }

    [Test]
    public void 不正な内容の保存は断り以前のデータを残す()
    {
        repository.Save(new GameSaveData { turn = 3 });
        Assert.Throws<InvalidOperationException>(() => repository.Save(new GameSaveData { turn = 0 }));
        Assert.IsTrue(repository.TryLoad(out GameSaveData loaded, out _));
        Assert.AreEqual(3, loaded.turn);
    }

    [TestCase("")]
    [TestCase("{ 壊れた")]
    [TestCase("{}")]
    [TestCase("{\"version\":999,\"turn\":3}")]
    public void 壊れたファイルは理由を付けて断る(string content)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(path, content);
        Assert.IsFalse(repository.TryLoad(out GameSaveData loaded, out string problem));
        Assert.IsNull(loaded);
        Assert.IsNotEmpty(problem);
    }

    [Test]
    public void ファイルがなければ読み込めない()
    {
        Assert.IsFalse(repository.TryLoad(out _, out string problem));
        Assert.IsNotEmpty(problem);
    }
}
