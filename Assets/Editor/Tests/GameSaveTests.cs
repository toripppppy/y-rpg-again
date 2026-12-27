using System.Collections;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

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
    }

    private static GameSaveData MiddleOfStory(GameStateService state)
    {
        GameSaveData data = state.Capture();
        data.turn = 17;
        data.player = new PlayerSaveData { name = "テスト", level = 50, xp = 5, x = -3f, y = -20f };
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
