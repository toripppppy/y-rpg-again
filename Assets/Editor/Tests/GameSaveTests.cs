using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// ゲームを起動して、進行状況を戻せることを確かめる
public class GameSaveTests
{
    [UnityTest]
    public IEnumerator 物語の途中の状態を復元できる()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        for (int i = 0; i < 10; i++) yield return null;

        foreach (Flowchart flowchart in Object.FindObjectsOfType<Flowchart>()) flowchart.StopAllBlocks();
        yield return null;

        var state = Object.FindObjectOfType<GameStateService>();
        GameSaveData data = MiddleOfStory(state);
        state.Restore(data);
        AssertRestored(state, data);

        // 会話の終わりにBGMがフェードで切り替わる途中でも、次の曲を保存する
        FungusManager.Instance.MusicManager.PlayMusic(GameStateService.FindMusic("jazzy"), true, 1f, 0f);
        Assert.AreEqual("jazzy", state.Capture().music.clip);
    }

    // 起動に時間がかかるため、ロードからイベント中の保存までを1回の起動で続けて確かめる
    [UnityTest]
    public IEnumerator ロードで続きから始まりイベント中のセーブは直前に戻る()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();

        string path = Path.Combine(Path.GetTempPath(), $"y-rpg-save-test-{Guid.NewGuid()}.json");
        GameSaveService.Repository = new SaveFileRepository(path);
        try
        {
            for (int i = 0; i < 10; i++) yield return null;

            // プロローグ中は戻る先がないので保存できない
            Assert.IsFalse(Object.FindObjectOfType<GameSaveService>().TrySave(out _));
            Assert.IsFalse(GameSaveService.Repository.Exists);

            // プロローグ中でもロードはできる
            GameSaveData data = MiddleOfStory(Object.FindObjectOfType<GameStateService>());
            GameSaveService.Repository.Save(data);
            yield return Load();
            AssertRestored(Object.FindObjectOfType<GameStateService>(), data);
            Flowchart flowchart = GameObject.Find("Flowchart").GetComponent<Flowchart>();
            Assert.IsEmpty(flowchart.GetExecutingBlocks(), "物語が最初から始まっている");

            // 待機中は現在の状態を保存する
            var player = Object.FindObjectOfType<PlayerController>();
            player.transform.position += Vector3.right;
            for (int i = 0; i < 5; i++) yield return null;
            GameSaveData idle = SaveAndRead();
            Assert.AreEqual(data.player.x + 1f, idle.player.x, 0.01f);
            Assert.AreEqual(17, idle.turn);

            // 会話中は、会話が始まる直前の状態を保存する
            var talker = Object.FindObjectsOfType<MessageTrigger>()
                .First(t => t.name == "Kanban");
            talker.fireOnCollision = true;
            PrivateAccess.Set(talker, "inCollision", true);
            yield return null;
            yield return null;
            Assert.IsNotEmpty(flowchart.GetExecutingBlocks(), "会話が始まっていない");
            Object.FindObjectOfType<GameManager>().ChangeTurn(20);
            player.transform.position += Vector3.right * 5f;
            for (int i = 0; i < 5; i++) yield return null;
            GameSaveData talking = SaveAndRead();
            Assert.AreEqual(17, talking.turn);
            Assert.AreEqual(idle.player.x, talking.player.x, 0.01f);

            // 会話中にロードしても、続きから遊べる
            yield return Load();
            AssertRestored(Object.FindObjectOfType<GameStateService>(), talking);

            // メニューを開くとゲームが止まり、ボタンで保存とロードができる
            var menu = Object.FindObjectOfType<ManualSaveMenu>();
            Click(menu, "openButton");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(ManualSaveMenu.CapturesClick);
            Assert.IsTrue(Object.FindObjectsOfType<DialogInput>(true).All(i => !i.enabled), "会話が送られてしまう");
            File.Delete(path);
            Click(menu, "saveButton");
            Assert.IsTrue(GameSaveService.Repository.Exists);
            Click(menu, "closeButton");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(Object.FindObjectsOfType<DialogInput>(true).All(i => i.enabled), "会話を送れない");
            Click(menu, "openButton");
            Click(menu, "loadButton");
            while (menu != null) yield return null;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(1f, Time.timeScale, "ロードした後もゲームが止まっている");
            AssertRestored(Object.FindObjectOfType<GameStateService>(), talking);

            // 戦闘中は、攻撃のタイミング待ちで何も実行中でなくても、敵と接触する直前の状態を保存する
            Object.FindObjectsOfType<EnemyController>().Single(e => e.name == "Reaper").Encountered();
            yield return AdvanceUntil(() => MenuDialog.ActiveMenuDialog != null
                && MenuDialog.ActiveMenuDialog.IsActive() && MenuDialog.ActiveMenuDialog.DisplayedOptionsCount > 0);
            MenuDialog.ActiveMenuDialog.CachedButtons[0].onClick.Invoke();
            Flowchart battle = GameObject.Find("BattleFlowchart").GetComponent<Flowchart>();
            yield return AdvanceUntil(() => battle.GetExecutingBlocks().Count == 0);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsEmpty(battle.GetExecutingBlocks());
            GameSaveData fighting = SaveAndRead();
            Assert.IsTrue(fighting.storyObjects.Single(o => o.id == "Reaper").active);
            Assert.AreEqual(talking.player.x, fighting.player.x, 0.01f);

            // 戦闘が終われば、また現在の状態を保存できる
            battle.SendFungusMessage("endBattle");
            yield return AdvanceUntil(() => GameObject.Find("BattleCanvas") == null
                && battle.GetExecutingBlocks().Count == 0
                && GameObject.Find("Flowchart").GetComponent<Flowchart>().GetExecutingBlocks().Count == 0);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(SaveAndRead().storyObjects.Single(o => o.id == "Reaper").active);
        }
        finally
        {
            File.Delete(path);
            GameSaveService.Repository = null;
        }
    }

    // 台詞を送りながら待つ
    private static IEnumerator AdvanceUntil(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 20f;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, end, "時間内に進まなかった");
            foreach (DialogInput input in Object.FindObjectsOfType<DialogInput>()) input.SetNextLineFlag();
            yield return null;
        }
    }

    private static IEnumerator Load()
    {
        var before = Object.FindObjectOfType<GameSaveService>();
        Assert.IsTrue(before.TryLoad(out string message), message);
        while (before != null) yield return null;
        for (int i = 0; i < 5; i++) yield return null;
    }

    private static void Click(ManualSaveMenu menu, string button)
    {
        var target = PrivateAccess.Get<UnityEngine.UI.Button>(menu, button);
        Assert.IsTrue(target.interactable, button);
        target.onClick.Invoke();
    }

    private static GameSaveData SaveAndRead()
    {
        Assert.IsTrue(Object.FindObjectOfType<GameSaveService>().TrySave(out string message), message);
        Assert.IsTrue(GameSaveService.Repository.TryLoad(out GameSaveData data, out string problem), problem);
        return data;
    }

    private static GameSaveData MiddleOfStory(GameStateService state)
    {
        GameSaveData data = state.Capture();
        data.turn = 17;
        data.player = new PlayerSaveData { name = "テスト", level = 50, xp = 5, x = 10.5f, y = -16.3f };
        data.collectedItemIds.Clear();
        data.collectedItemIds.AddRange(new[] { 0, 3 });
        data.music = new MusicSaveData { clip = "floor2", loop = true };

        StoryObjectSaveData pachi = data.storyObjects.Single(o => o.id == "Pachi");
        pachi.x = 0.5f;
        pachi.y = -26.5f;
        pachi.sprite = "pipo-charachip001b_1";
        data.storyObjects.Single(o => o.id == "Slime").active = false;
        data.storyObjects.Single(o => o.id == "hontai").active = true;
        data.storyObjects.Single(o => o.id == "Nanasi").alpha = 0f;
        data.storyObjects.Single(o => o.id == "Adventurer").active = false;
        return data;
    }

    private static void AssertRestored(GameStateService state, GameSaveData expected)
    {
        GameSaveData actual = state.Capture();
        actual.savedAt = expected.savedAt;
        Assert.AreEqual(JsonUtility.ToJson(expected, true), JsonUtility.ToJson(actual, true));

        // 保存データに入れず、復元時に揃えるもの
        Flowchart flowchart = GameObject.Find("Flowchart").GetComponent<Flowchart>();
        Assert.AreEqual(expected.turn, flowchart.GetIntegerVariable("turn"));
        Assert.AreEqual(expected.player.name, flowchart.GetStringVariable("player_name"));
        Assert.IsNotNull(GameObject.Find("MainUICanvas"));
        Assert.IsNull(GameObject.Find("BattleCanvas"));

        var player = Object.FindObjectOfType<PlayerController>();
        Assert.IsTrue(player.canMove);
        Assert.AreEqual(player.transform, Camera.main.transform.parent);

        foreach (WorldItem item in Object.FindObjectsOfType<WorldItem>(true))
        {
            int id = PrivateAccess.Get<int>(item, "itemId");
            Assert.AreEqual(!expected.collectedItemIds.Contains(id),
                item.GetComponent<SpriteRenderer>().enabled, $"マップのアイテム {id} の表示");
        }
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
