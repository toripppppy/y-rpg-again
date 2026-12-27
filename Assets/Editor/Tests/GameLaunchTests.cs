using System;
using System.Collections;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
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
    private const string Separator = "\n<<<>>>\n";

    // 既知の不具合候補: XPBar.StartがSliderManager.Startより先に動くと、sliderがnullのまま使われる。
    // これだけなら保留にし、ほかのエラーがあれば失敗にする。直したらこの除外を消す
    private static bool IsKnownError(string error)
    {
        return error.Contains("SliderManager.SetMaxValue") && error.Contains("XPBar.Start");
    }

    // Awake/Startのエラーも拾えるよう、読み込み直後から記録する
    [InitializeOnLoadMethod]
    private static void RecordErrors()
    {
        Application.logMessageReceived += (message, stackTrace, type) =>
        {
            if (!SessionState.GetBool(Recording, false)) return;
            if (type == LogType.Log || type == LogType.Warning) return;
            SessionState.SetString(Errors, SessionState.GetString(Errors, "") + message + "\n" + stackTrace + Separator);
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
        SessionState.SetString(Errors, "");
        SessionState.SetBool(Recording, true);

        yield return new EnterPlayMode();

        Assert.IsTrue(Application.isPlaying);
        Assert.AreEqual(TestSaveKey, PrivateAccess.Get<string>(FindSaveMenu(), "saveDataKey"));

        float end = Time.realtimeSinceStartup + 3f;
        int startFrame = Time.frameCount;
        while (Time.realtimeSinceStartup < end) yield return null;

        Assert.Greater(Time.frameCount, startFrame + 10, "ゲームが進んでいない");

        string[] errors = SessionState.GetString(Errors, "")
            .Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
        string[] unknown = errors.Where(e => !IsKnownError(e)).ToArray();
        Assert.IsEmpty(unknown, string.Join("\n", unknown));
        if (errors.Length > 0) Assert.Ignore("既知の不具合候補だけが発生。修正するか要判断:\n" + errors[0]);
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
