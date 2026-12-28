using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// ゲームを起動して、進行状況を戻せることを確かめる
public class GameSaveTests
{
    [UnityTest]
    public IEnumerator 物語の途中の状態を復元できる()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        TestSaves.Use();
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

    [UnityTest]
    public IEnumerator 起動時に続きからを選ぶと新しい方のセーブから始まる()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        TestSaves.Use();
        GameSaveData older = MiddleOfStory(new GameSaveData());
        older.turn = 3;
        older.savedAt = "2026/12/28 10:00:00";
        GameSaveService.Slots.Manual.Save(older);
        GameSaveData newer = MiddleOfStory(new GameSaveData());
        newer.savedAt = "2026/12/28 10:00:01";
        GameSaveService.Slots.Auto.Save(newer);

        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        for (int i = 0; i < 10; i++) yield return null;

        var title = Object.FindObjectOfType<TitleScreen>();
        StringAssert.Contains("2026/12/28 10:00:01", PrivateAccess.Get<TMPro.TMP_Text>(title, "savedDataText").text);

        yield return ClickDuringUpdate(title, "continueButton");
        yield return WaitForGame();
        GameSaveService.Slots.Auto.TryLoad(out GameSaveData expected, out _);
        AssertRestored(Object.FindObjectOfType<GameStateService>(), expected);
        Assert.IsEmpty(GameObject.Find("Flowchart").GetComponent<Flowchart>().GetExecutingBlocks());

        // ゲーム中のロードでは、タイトルに戻らない
        yield return Load();
        Assert.AreEqual(3, Object.FindObjectOfType<GameManager>().GetCurrentTurn());
    }

    [UnityTest]
    public IEnumerator プロローグが終わるとオートセーブされ画面に表示が出る()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        TestSaves.Use();
        yield return new EnterPlayMode();
        yield return CheckAutoSaveAfterPrologue();
    }

    private static IEnumerator CheckAutoSaveAfterPrologue()
    {
        var results = new System.Collections.Generic.List<bool>();
        Object.FindObjectOfType<GameSaveService>().AutoSaved += results.Add;
        for (int i = 0; i < 5; i++) yield return null;

        Time.timeScale = 20f;
        yield return PlayUntilTurn(3);
        Time.timeScale = 1f;
        CollectionAssert.AreEqual(new[] { true }, results, "プロローグの終わりに1回だけ保存する");
        Assert.IsTrue(GameSaveService.Slots.Auto.TryLoad(out GameSaveData data, out string problem), problem);
        Assert.AreEqual(3, data.turn);
        Assert.IsFalse(GameSaveService.Slots.Manual.Exists);

        var group = Object.FindObjectOfType<AutoSaveIndicator>().GetComponent<CanvasGroup>();
        float brightest = 0f;
        bool completed = false;
        float end = Time.realtimeSinceStartup + 10f;
        while (Time.realtimeSinceStartup < end && (!completed || group.alpha > 0f))
        {
            completed |= group.alpha > 0.5f
                && group.GetComponentInChildren<TMPro.TMP_Text>().text == "AUTO SAVE COMPLETE!";
            brightest = Mathf.Max(brightest, group.alpha);
            yield return null;
        }
        Assert.Greater(brightest, 0.5f, "表示が出ない");
        Assert.IsTrue(completed, "完了の表示が出ない");
        Assert.AreEqual(0f, group.alpha, "表示が消えない");

        // ロードでターンの通知が届いても、オートセーブはしない
        var service = Object.FindObjectOfType<GameSaveService>();
        Assert.IsTrue(service.TryLoad(GameSaveService.Slots.Auto, out string message), message);
        while (service != null) yield return null;
        results.Clear();
        Object.FindObjectOfType<GameSaveService>().AutoSaved += results.Add;
        for (int i = 0; i < 20; i++) yield return null;
        Assert.AreEqual(3, Object.FindObjectOfType<GameManager>().GetCurrentTurn());
        CollectionAssert.IsEmpty(results);
    }

    [UnityTest]
    public IEnumerator セーブが壊れていても最初から始められる()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity", OpenSceneMode.Single);
        TestSaves.Use();
        Directory.CreateDirectory(TestSaves.SaveDirectory);
        File.WriteAllText(Path.Combine(TestSaves.SaveDirectory, "save.json"), "{ 壊れた");
        yield return new EnterPlayMode();
        for (int i = 0; i < 10; i++) yield return null;

        var title = Object.FindObjectOfType<TitleScreen>();
        Assert.IsFalse(PrivateAccess.Get<UnityEngine.UI.Button>(title, "continueButton").interactable);
        yield return ClickDuringUpdate(title, "newGameButton");
        yield return WaitForGame();
        Assert.AreEqual(0f, ScreenDarkness(), "画面が隠れたままになっている");
        Assert.AreEqual(1, Object.FindObjectOfType<GameManager>().GetCurrentTurn(), "物語が始まっていない");
        Assert.IsTrue(GameSaveService.Slots.Manual.Exists, "手動セーブが消えている");

        float end = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(Object.FindObjectsOfType<SayDialog>().Any(d => d.GetComponent<CanvasGroup>().alpha == 1f),
            "最初の会話が表示されていない");
    }

    // 本編のシーンは、準備が済むまで戦闘画面が有効になっている。その間は画面を隠しておく
    private static IEnumerator WaitForGame()
    {
        while (Object.FindObjectOfType<GameManager>() == null) yield return null;
        for (int i = 0; i < 5; i++)
        {
            Assert.IsTrue(GameObject.Find("BattleCanvas") == null || ScreenDarkness() == 1f, "準備中の戦闘画面が見える");
            yield return null;
        }
        Assert.IsNull(GameObject.Find("BattleCanvas"));
    }

    private static float ScreenDarkness()
    {
        return PrivateAccess.Get<float>(FungusManager.Instance.CameraManager, "fadeAlpha");
    }

    // 実際のクリックは、フレームの途中のUpdateで処理される。
    // テストから直接押すとフレームの外になり、処理の順番の不具合を見落とす
    private static IEnumerator ClickDuringUpdate(MonoBehaviour menu, string button)
    {
        PlayerLoopSystem original = PlayerLoop.GetCurrentPlayerLoop();
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        int update = Array.FindIndex(loop.subSystemList, s => s.type == typeof(UnityEngine.PlayerLoop.Update));
        bool clicked = false;
        var click = new PlayerLoopSystem
        {
            type = typeof(GameSaveTests),
            updateDelegate = () =>
            {
                if (clicked) return;
                clicked = true;
                Click(menu, button);
            }
        };
        loop.subSystemList[update].subSystemList =
            new[] { click }.Concat(loop.subSystemList[update].subSystemList).ToArray();
        PlayerLoop.SetPlayerLoop(loop);
        while (!clicked) yield return null;
        PlayerLoop.SetPlayerLoop(original);
    }

    // 起動に時間がかかるため、ロードからイベント中の保存までを1回の起動で続けて確かめる
    [UnityTest]
    public IEnumerator ロードで続きから始まりイベント中のセーブは直前に戻る()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        TestSaves.Use();
        yield return new EnterPlayMode();
        yield return CheckLoadAndSaveDuringEvents();
    }

    // 再生の開始をまたぐと、ラムダ式が使う変数は失われる。そのため、起動した後の処理を分ける
    private static IEnumerator CheckLoadAndSaveDuringEvents()
    {
        for (int i = 0; i < 10; i++) yield return null;

        // プロローグ中は戻る先がないので保存できない
        Assert.IsFalse(Object.FindObjectOfType<GameSaveService>().TrySave(out _));
        Assert.IsFalse(GameSaveService.Slots.Manual.Exists);

        // プロローグ中でもロードはできる
        GameSaveData data = MiddleOfStory(Object.FindObjectOfType<GameStateService>());
        GameSaveService.Slots.Manual.Save(data);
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
        Directory.Delete(TestSaves.SaveDirectory, true);
        Click(menu, "saveButton");
        Assert.IsTrue(GameSaveService.Slots.Manual.Exists);
        Click(menu, "closeButton");
        yield return null;
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsTrue(Object.FindObjectsOfType<DialogInput>(true).All(i => i.enabled), "会話を送れない");
        Click(menu, "openButton");
        Click(menu, "manualLoadButton");
        while (menu != null) yield return null;
        for (int i = 0; i < 5; i++) yield return null;
        Assert.AreEqual(1f, Time.timeScale, "ロードした後もゲームが止まっている");
        AssertRestored(Object.FindObjectOfType<GameStateService>(), talking);

        // 戦闘中は、攻撃のタイミング待ちで何も実行中でなくても、敵と接触する直前の状態を保存する
        Object.FindObjectsOfType<EnemyController>().Single(e => e.name == "Reaper").Encountered();
        yield return AdvanceUntil(() => MenuDialog.ActiveMenuDialog != null
            && MenuDialog.ActiveMenuDialog.IsActive() && MenuDialog.ActiveMenuDialog.DisplayedOptionsCount > 0);
        ChooseMenu(0);
        Flowchart battle = GameObject.Find("BattleFlowchart").GetComponent<Flowchart>();
        yield return AdvanceUntil(() => Object.FindObjectOfType<AttackManager>() != null
            && battle.GetExecutingBlocks().Count == 0);
        for (int i = 0; i < 10; i++) yield return null;
        Assert.IsEmpty(battle.GetExecutingBlocks());
        GameSaveData fighting = SaveAndRead();
        Assert.IsTrue(fighting.optionalEnemies.Single(e => e.id == "Reaper").present);
        Assert.AreEqual(talking.player.x, fighting.player.x, 0.01f);

        // 戦闘が終われば、また現在の状態を保存できる
        battle.SendFungusMessage("endBattle");
        yield return AdvanceUntil(() => GameObject.Find("BattleCanvas") == null
            && battle.GetExecutingBlocks().Count == 0
            && GameObject.Find("Flowchart").GetComponent<Flowchart>().GetExecutingBlocks().Count == 0);
        for (int i = 0; i < 10; i++) yield return null;
        Assert.IsFalse(SaveAndRead().optionalEnemies.Single(e => e.id == "Reaper").present);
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
        Assert.IsTrue(before.TryLoad(GameSaveService.Slots.Manual, out string message), message);
        while (before != null) yield return null;
        for (int i = 0; i < 5; i++) yield return null;
    }

    private static void Click(MonoBehaviour menu, string button)
    {
        var target = PrivateAccess.Get<UnityEngine.UI.Button>(menu, button);
        Assert.IsTrue(target.interactable, button);
        target.onClick.Invoke();
    }

    private static GameSaveData SaveAndRead()
    {
        Assert.IsTrue(Object.FindObjectOfType<GameSaveService>().TrySave(out string message), message);
        Assert.IsTrue(GameSaveService.Slots.Manual.TryLoad(out GameSaveData data, out string problem), problem);
        return data;
    }

    // 出来事を実際に最後まで進めた画面と、その直後にセーブしてロードした画面が一致すること。
    // 会話で動かした結果をTurnDrivenObjectに書き忘れると、ここで食い違う
    [UnityTest]
    [Timeout(240000)]
    public IEnumerator 出来事の後にセーブとロードをしても見た目が変わらない()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        TestSaves.Use();
        yield return new EnterPlayMode();

        try
        {
            for (int i = 0; i < 5; i++) yield return null;

            var events = new (int turn, string block, int endTurn)[]
            {
                (3, "NIgeria", 5), (7, "enterSRoom", 11), (11, "goToFloor2FirstTime", 13), (13, "okWorker", 15),
                (19, "goToNigeria", 23), (25, "foundKnowledji", 27), (27, "nanasi1", 29)
            };
            foreach ((int turn, string block, int endTurn) in events)
            {
                GameSaveData start = Object.FindObjectOfType<GameStateService>().Capture();
                start.turn = turn;
                start.player = new PlayerSaveData { name = "テスト", level = 1, x = 10.5f, y = -16.3f };
                GameSaveService.Slots.Manual.Save(start);
                yield return Load();

                GameObject.Find("Flowchart").GetComponent<Flowchart>().ExecuteBlock(block);
                Time.timeScale = 20f;
                yield return PlayUntilTurn(endTurn);
                Time.timeScale = 1f;

                // 出来事が終わると、手動セーブには触れずにオートセーブされる
                Assert.IsTrue(GameSaveService.Slots.Auto.TryLoad(out GameSaveData auto, out string problem), problem);
                Assert.AreEqual(endTurn, auto.turn, $"{block} の後のオートセーブ");
                GameSaveData current = Object.FindObjectOfType<GameStateService>().Capture();
                current.savedAt = auto.savedAt;
                Assert.AreEqual(JsonUtility.ToJson(current, true), JsonUtility.ToJson(auto, true));
                Assert.IsTrue(GameSaveService.Slots.Manual.TryLoad(out GameSaveData manual, out problem), problem);
                Assert.AreEqual(turn, manual.turn, "手動セーブが上書きされている");

                string played = DescribeStory();
                SaveAndRead();
                yield return Load();
                Assert.AreEqual(played, DescribeStory(), $"{block} の後");
            }

            // 2回目のヌシ戦では、1回目に倒したヌシがもう一度現れる
            Assert.IsNull(GameObject.Find("Nusi_Enemy"));
            GameObject.Find("Flowchart").GetComponent<Flowchart>().ExecuteBlock("goToNigeria");
            Time.timeScale = 20f;
            yield return AdvanceUntil(() => GameObject.Find("BattleCanvas") != null);
            Assert.AreEqual(31, Object.FindObjectOfType<GameManager>().GetCurrentTurn());
            Assert.IsNotNull(GameObject.Find("Nusi_Enemy"));
            Assert.IsNotNull(GameObject.Find("Nusi"));
        }
        finally
        {
            Time.timeScale = 1f;
        }
    }

    // 台詞を送り、選択肢は同じ会話を繰り返さないよう順に選び、戦闘はすぐに終わらせながら進める
    private static IEnumerator PlayUntilTurn(int endTurn)
    {
        var gameManager = Object.FindObjectOfType<GameManager>();
        var gameSave = Object.FindObjectOfType<GameSaveService>();
        Flowchart battle = GameObject.Find("BattleFlowchart").GetComponent<Flowchart>();
        int chosen = 0;
        float end = Time.realtimeSinceStartup + 20f;
        while (gameManager.GetCurrentTurn() != endTurn
            || PrivateAccess.Get<SaveCheckpoint>(gameSave, "checkpoint").InEvent)
        {
            if (Time.realtimeSinceStartup > end)
            {
                string running = string.Join(", ", Object.FindObjectsOfType<Flowchart>(true)
                    .SelectMany(f => f.GetExecutingBlocks())
                    .Select(b => $"{b.BlockName}: {b.ActiveCommand.GetType().Name} (itemId {b.ActiveCommand.ItemId})"));
                Assert.Fail($"ターン {endTurn} まで進まなかった。ターン {gameManager.GetCurrentTurn()}、実行中 [{running}]");
            }
            foreach (DialogInput input in Object.FindObjectsOfType<DialogInput>()) input.SetNextLineFlag();

            MenuDialog menu = MenuDialog.ActiveMenuDialog;
            if (menu != null && menu.IsActive() && menu.DisplayedOptionsCount > 0)
            {
                if (GameObject.Find("BattleCanvas") == null) ChooseMenu(chosen++ % menu.DisplayedOptionsCount);
                else
                {
                    menu.Clear();
                    battle.SendFungusMessage("endBattle");
                }
            }
            yield return null;
        }
    }

    // MenuDialogは選択後に描画の終わりを待つが、画面のないバッチ実行ではそこで止まる。
    // そのため、選んだ項目のブロックを直接始める
    private static void ChooseMenu(int index)
    {
        MenuDialog menu = MenuDialog.ActiveMenuDialog;
        var label = new TextAdapter();
        label.InitFromGameObject(menu.CachedButtons[index].gameObject, true);
        Menu command = Object.FindObjectsOfType<Menu>()
            .First(c => c.GetFlowchart().SubstituteVariables(PrivateAccess.Get<string>(c, "text")) == label.Text);
        Block target = PrivateAccess.Get<Block>(command, "targetBlock");
        menu.Clear();
        menu.SetActive(false);
        target.StartExecution();
    }

    // アニメーション中の絵は毎フレーム変わるので、比べるのは固定の絵だけにする
    private static string DescribeStory()
    {
        var lines = new System.Collections.Generic.List<string>();
        foreach (string parent in new[] { "StoryNPCs", "Enemys" })
        {
            foreach (Transform t in GameObject.Find(parent).GetComponentsInChildren<Transform>(true))
            {
                if (t.parent == null) continue;
                if (!t.gameObject.activeInHierarchy)
                {
                    if (t.parent.gameObject.activeInHierarchy) lines.Add($"{t.parent.name}/{t.name} 非表示");
                    continue;
                }

                var renderer = t.GetComponent<SpriteRenderer>();
                var animator = t.GetComponent<Animator>();
                var trigger = t.GetComponent<MessageTrigger>();
                string sprite = renderer == null || (animator != null && animator.enabled) || renderer.sprite == null
                    ? "-" : renderer.sprite.name;
                string touch = trigger == null ? "-" : trigger.fireOnCollision + "/" + trigger.message;
                lines.Add($"{t.parent.name}/{t.name} ({t.position.x:F0}, {t.position.y:F0}) 絵={sprite}"
                    + $" 濃さ={(renderer != null ? renderer.color.a : 0f)} 反応={touch}");
            }
        }
        return string.Join("\n", lines);
    }

    private static GameSaveData MiddleOfStory(GameStateService state)
    {
        return MiddleOfStory(state.Capture());
    }

    private static GameSaveData MiddleOfStory(GameSaveData data)
    {
        data.turn = 17;
        data.player = new PlayerSaveData { name = "テスト", level = 50, xp = 5, x = 10.5f, y = -16.3f };
        data.collectedItemIds.Clear();
        data.collectedItemIds.AddRange(new[] { 0, 3 });
        data.music = new MusicSaveData { clip = "floor2", loop = true };

        data.optionalEnemies = Object.FindObjectOfType<OptionalEnemyRegistry>().Capture();
        data.optionalEnemies.Single(e => e.id == "Zen").present = false;
        data.optionalEnemies.Single(e => e.id == "hontai").present = true;
        return data;
    }

    private static void AssertRestored(GameStateService state, GameSaveData expected)
    {
        GameSaveData actual = state.Capture();
        actual.savedAt = expected.savedAt;
        Assert.AreEqual(JsonUtility.ToJson(expected, true), JsonUtility.ToJson(actual, true));

        // 保存データに入れず、復元時に揃えるもの
        Assert.IsNull(GameObject.Find("Adventurer"));
        Assert.IsNull(GameObject.Find("Slime"));
        Assert.AreEqual(-26.5f, GameObject.Find("Pachi").transform.position.y, 0.5f);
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
        TestSaves.Release();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
