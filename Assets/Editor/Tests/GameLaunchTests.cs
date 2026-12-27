using System.Collections;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class GameLaunchTests
{
    private const string TestSaveKey = "y_rpg_launch_test";
    private const string ItemKey = "CollectItemBit";

    // 再生開始時にC#の状態が初期化されるため、値はSessionStateで引き継ぐ
    private const string Recording = "GameLaunchTests.Recording";
    private const string Errors = "GameLaunchTests.Errors";
    private const string HadItemKey = "GameLaunchTests.HadItemKey";
    private const string ItemBit = "GameLaunchTests.ItemBit";

    // Awake/Startのエラーも拾えるよう、読み込み直後から記録する
    [InitializeOnLoadMethod]
    private static void RecordErrors()
    {
        Application.logMessageReceived += (message, stackTrace, type) =>
        {
            if (!SessionState.GetBool(Recording, false)) return;
            if (type == LogType.Log || type == LogType.Warning) return;
            SessionState.SetString(Errors, SessionState.GetString(Errors, "") + message + "\n" + stackTrace + "\n");
        };
    }

    [UnityTest]
    public IEnumerator ゲームを起動して数秒間エラーが出ない()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);

        // 実際のセーブデータを読み書き・削除しないよう、テスト専用のキーに替える（シーンは保存しない）
        var saveMenu = new SerializedObject(FindSaveMenu());
        saveMenu.FindProperty("saveDataKey").stringValue = TestSaveKey;
        saveMenu.ApplyModifiedPropertiesWithoutUndo();

        SessionState.SetBool(HadItemKey, PlayerPrefs.HasKey(ItemKey));
        SessionState.SetInt(ItemBit, PlayerPrefs.GetInt(ItemKey, 0));
        PlayerPrefs.SetInt(ItemKey, 0b111111111); // 前回すべて取得した状態から始める
        SessionState.SetString(Errors, "");
        SessionState.SetBool(Recording, true);

        yield return new EnterPlayMode();

        Assert.IsTrue(Application.isPlaying);
        Assert.AreEqual(TestSaveKey, PrivateAccess.Get<string>(FindSaveMenu(), "saveDataKey"));

        float end = Time.realtimeSinceStartup + 3f;
        int startFrame = Time.frameCount;
        while (Time.realtimeSinceStartup < end) yield return null;

        Assert.Greater(Time.frameCount, startFrame + 10, "ゲームが進んでいない");

        string errors = SessionState.GetString(Errors, "");
        Assert.IsEmpty(errors, errors);

        // SliderManagerの準備より先にXPBarが使うと、最大値が設定されない
        var xpSlider = Object.FindObjectOfType<XPBar>(true).GetComponentInChildren<Slider>(true);
        Assert.AreEqual(10f, xpSlider.maxValue);

        CheckItemsAreReset();
        CheckConversationCanRestart();
    }

    // 物語は毎回最初から始まるため、前回の取得状況が残ると、シャベルを取れず進行不能になる
    private static void CheckItemsAreReset()
    {
        var service = Object.FindObjectOfType<ItemCollectionService>();
        WorldItem[] items = Object.FindObjectsOfType<WorldItem>(true);
        Assert.IsNotEmpty(items);
        foreach (WorldItem item in items)
        {
            int id = PrivateAccess.Get<int>(item, "itemId");
            Assert.IsFalse(service.HasCollected(id), $"マップのアイテム {id} が前回から取得済みのまま");
        }
    }

    // 敵は戦闘の終わりに無効化される。有効に戻した後（2回目のヌシ戦）も開始できること
    private static void CheckConversationCanRestart()
    {
        // 開始直後は無効になっているが、MessageTriggerの準備に必要
        GameObject player = Object.FindObjectsOfType<PlayerController>(true)
            .Select(c => c.gameObject).First(o => o.name == "Player");
        bool wasActive = player.activeSelf;
        player.SetActive(true);

        var gameObject = new GameObject("ConversationProbe");
        var trigger = gameObject.AddComponent<MessageTrigger>();
        trigger.message = "launch-test-no-receiver";
        var session = PrivateAccess.Get<FungusConversationSession>(trigger, "conversationSession");

        trigger.InvokeBlock();
        Assert.IsTrue(session.IsRunning, "会話が始まっていない");
        gameObject.SetActive(false);
        gameObject.SetActive(true);
        Assert.IsFalse(session.IsRunning, "無効化した後も会話中のままになっている");
        Object.Destroy(gameObject);
        player.SetActive(wasActive);
    }

    // SaveMenuは無効になっていることがあるため、無効なものも含めて探す
    private static SaveMenu FindSaveMenu()
    {
        SaveMenu saveMenu = Object.FindObjectOfType<SaveMenu>(true);
        Assert.IsNotNull(saveMenu, "SaveMenuが見つからない");
        return saveMenu;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();

        SessionState.SetBool(Recording, false);
        SaveManager.Delete(TestSaveKey);
        if (SessionState.GetBool(HadItemKey, false)) PlayerPrefs.SetInt(ItemKey, SessionState.GetInt(ItemBit, 0));
        else PlayerPrefs.DeleteKey(ItemKey);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
