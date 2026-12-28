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

    // 再生開始時にC#の状態が初期化されるため、値はSessionStateで引き継ぐ
    private const string Recording = "GameLaunchTests.Recording";
    private const string Errors = "GameLaunchTests.Errors";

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
        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity", OpenSceneMode.Single);

        SessionState.SetString(Errors, "");
        SessionState.SetBool(Recording, true);

        TestSaves.Use();
        yield return new EnterPlayMode();

        Assert.IsTrue(Application.isPlaying);

        // セーブがないときは、続きからを選べない
        for (int i = 0; i < 5; i++) yield return null;
        var title = Object.FindObjectOfType<TitleScreen>();
        Assert.IsFalse(PrivateAccess.Get<Button>(title, "continueButton").interactable);
        PrivateAccess.Get<Button>(title, "newGameButton").onClick.Invoke();
        while (title != null) yield return null;

        float end = Time.realtimeSinceStartup + 3f;
        int startFrame = Time.frameCount;
        while (Time.realtimeSinceStartup < end) yield return null;

        Assert.Greater(Time.frameCount, startFrame + 10, "ゲームが進んでいない");
        Assert.AreEqual(1, Object.FindObjectOfType<GameManager>().GetCurrentTurn(), "物語が始まっていない");

        string errors = SessionState.GetString(Errors, "");
        Assert.IsEmpty(errors, errors);

        // SliderManagerの準備より先にXPBarが使うと、最大値が設定されない
        var xpSlider = Object.FindObjectOfType<XPBar>(true).GetComponentInChildren<Slider>(true);
        Assert.AreEqual(10f, xpSlider.maxValue);

        CheckItemsAreReset();
        CheckConversationCanRestart();
    }

    // 最初から始めたときに取得済みだと、シャベルを取れず進行不能になる
    private static void CheckItemsAreReset()
    {
        var service = Object.FindObjectOfType<ItemCollectionService>();
        WorldItem[] items = Object.FindObjectsOfType<WorldItem>(true);
        Assert.IsNotEmpty(items);
        foreach (WorldItem item in items)
        {
            int id = PrivateAccess.Get<int>(item, "itemId");
            Assert.IsFalse(service.HasCollected(id), $"マップのアイテム {id} が最初から取得済みになっている");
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

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        TestSaves.Release();

        SessionState.SetBool(Recording, false);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
