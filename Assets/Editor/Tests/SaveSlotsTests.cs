using System;
using System.IO;
using NUnit.Framework;

public class SaveSlotsTests
{
    private string directory;
    private SaveSlots slots;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "y-rpg-save-test-" + Guid.NewGuid());
        slots = new SaveSlots(directory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    [Test]
    public void 手動とオートは互いに上書きしない()
    {
        Save(slots.Manual, 3, "2026/12/28 10:00:00");
        Save(slots.Auto, 5, "2026/12/28 11:00:00");
        Assert.AreEqual(3, Load(slots.Manual).turn);
        Assert.AreEqual(5, Load(slots.Auto).turn);
    }

    [TestCase("2026/12/28 10:00:01", "2026/12/28 10:00:00", 3)]
    [TestCase("2026/12/28 10:00:00", "2026/12/28 10:00:01", 5)]
    // 以前の形式は秒を持たない
    [TestCase("2026/12/27 16:01", "2026/12/27 16:01:30", 5)]
    [TestCase("2026/12/27 16:02", "2026/12/27 16:01:30", 3)]
    public void 後に保存した方から始める(string manualTime, string autoTime, int expectedTurn)
    {
        Save(slots.Manual, 3, manualTime);
        Save(slots.Auto, 5, autoTime);
        Assert.IsTrue(slots.TryLoadLatest(out GameSaveData data, out string problem), problem);
        Assert.AreEqual(expectedTurn, data.turn);
    }

    [Test]
    public void 新しい方が壊れていれば読める方から始める()
    {
        Save(slots.Manual, 3, "2026/12/28 10:00:00");
        File.WriteAllText(Path.Combine(directory, "autosave.json"), "{ 壊れた");
        Assert.IsTrue(slots.TryLoadLatest(out GameSaveData data, out _));
        Assert.AreEqual(3, data.turn);
    }

    [Test]
    public void どちらも読めなければ理由を返す()
    {
        Assert.IsFalse(slots.AnyExists);
        Assert.IsFalse(slots.TryLoadLatest(out _, out string missing));
        Assert.IsNotEmpty(missing);

        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "autosave.json"), "{ 壊れた");
        Assert.IsTrue(slots.AnyExists);
        Assert.IsFalse(slots.TryLoadLatest(out GameSaveData data, out string broken));
        Assert.IsNull(data);
        Assert.AreNotEqual(missing, broken);
    }

    [Test]
    public void 保存した時刻の順に比べられる()
    {
        var earlier = new GameSaveData();
        var later = new GameSaveData();
        earlier.MarkSaved(new DateTime(2026, 9, 30, 23, 59, 59));
        later.MarkSaved(new DateTime(2026, 10, 1, 0, 0, 0));
        Assert.IsTrue(later.IsSavedAfter(earlier));
        Assert.IsFalse(earlier.IsSavedAfter(later));
        Assert.IsFalse(earlier.IsSavedAfter(earlier));
    }

    private static void Save(SaveFileRepository repository, int turn, string savedAt)
    {
        repository.Save(new GameSaveData { turn = turn, savedAt = savedAt });
    }

    private static GameSaveData Load(SaveFileRepository repository)
    {
        Assert.IsTrue(repository.TryLoad(out GameSaveData data, out string problem), problem);
        return data;
    }
}
