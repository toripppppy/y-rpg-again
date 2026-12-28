using System;
using System.Collections.Generic;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Game.unityの設定ミスを検査する。シーンは開くだけで、保存しない
public class GameSceneTests
{
    private const string ScenePath = "Assets/Scenes/Game.unity";

    private Scene scene;

    [OneTimeSetUp]
    public void OpenScene()
    {
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    [OneTimeTearDown]
    public void CloseScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [Test]
    public void スクリプトの欠落がない()
    {
        var errors = All<Transform>()
            .Where(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
            .Select(t => PathOf(t));
        AssertNoErrors(errors);
    }

    [TestCase("Player")]
    [TestCase("GameManager")]
    [TestCase("Flowchart")]
    [TestCase("BattleFlowchart")]
    [TestCase("Items")]
    [TestCase("MainUICanvas")]
    [TestCase("InputField")]
    public void スクリプトが名前で探すオブジェクトがある(string name)
    {
        Assert.IsNotNull(GameObject.Find(name), $"有効な '{name}' がシーンにない");
    }

    [Test]
    public void ターンを変えるとFlowchartの変数と通知も揃う()
    {
        GameManager gameManager = GameObject.Find("GameManager").GetComponent<GameManager>();
        Flowchart flowchart = GameObject.Find("Flowchart").GetComponent<Flowchart>();
        int before = gameManager.GetCurrentTurn();
        int beforeVariable = flowchart.GetIntegerVariable("turn");
        int notified = 0;
        UnityAction count = () => notified++;
        gameManager.onTurnUpdate.AddListener(count);
        try
        {
            gameManager.ChangeTurn(5);
            Assert.AreEqual(5, gameManager.GetCurrentTurn());
            Assert.AreEqual(5, flowchart.GetIntegerVariable("turn"));
            Assert.AreEqual(1, notified);
        }
        finally
        {
            gameManager.onTurnUpdate.RemoveListener(count);
            gameManager.ChangeTurn(before);
            flowchart.SetIntegerVariable("turn", beforeVariable);
        }
    }

    [Test]
    public void ビルドはタイトルから始まりゲーム本編を含む()
    {
        CollectionAssert.AreEqual(new[] { "Assets/Scenes/Title.unity", ScenePath },
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
    }

    [Test]
    public void セーブとアイテムのボタンは同じ大きさで並ぶ()
    {
        var save = PrivateAccess.Get<UnityEngine.UI.Button>(Object.FindObjectOfType<ManualSaveMenu>(), "openButton");
        var saveRect = (RectTransform)save.transform;
        var itemRect = (RectTransform)GameObject.Find("ItemCanvas/WindowButton").transform;
        Assert.AreEqual(itemRect.parent, saveRect.parent, "Canvasが違うと、画面の大きさによって大きさがずれる");
        Assert.AreEqual(itemRect.sizeDelta, saveRect.sizeDelta);
        Assert.AreEqual(itemRect.anchoredPosition.y, saveRect.anchoredPosition.y);
        Assert.Less(itemRect.anchoredPosition.x, saveRect.anchoredPosition.x - saveRect.sizeDelta.x, "アイテム、セーブの順に並ぶ");
    }

    [Test]
    public void オートセーブの表示は1行に収まる()
    {
        var label = Object.FindObjectOfType<AutoSaveIndicator>().GetComponentInChildren<TMPro.TMP_Text>();
        foreach (string text in new[] { AutoSaveIndicator.TextAt(0f, true),
            AutoSaveIndicator.TextAt(AutoSaveIndicator.Duration(true), true), AutoSaveIndicator.TextAt(0f, false) })
            Assert.LessOrEqual(label.GetPreferredValues(text, 9999f, 9999f).x, label.rectTransform.rect.width, text);
    }

    [Test]
    public void SetTurnコマンドはすべてturnを対象にしている()
    {
        SetTurn[] commands = All<SetTurn>().ToArray();
        Assert.Greater(commands.Length, 0, "検査対象が見つからない");
        foreach (SetTurn command in commands)
        {
            var target = PrivateAccess.Get<AnyVariableAndDataPair>(command, "anyVar");
            Assert.AreEqual("turn", target.variable != null ? target.variable.Key : null, $"itemId {command.ItemId}");
        }
    }

    [Test]
    public void ターンごとの変化はターン1から順に書かれている()
    {
        var errors = new List<string>();
        foreach (TurnDrivenObject target in All<TurnDrivenObject>())
        {
            string path = PathOf(target.transform);
            if (target.Changes.Count == 0) errors.Add($"{path}: 変化が1つもない");
            if (!target.Changes.Select(c => c.firstTurn).SequenceEqual(target.Changes.Select(c => c.firstTurn).OrderBy(t => t)))
                errors.Add($"{path}: ターンの順に並んでいない");

            foreach (var sameType in target.Changes.GroupBy(c => c.type))
            {
                if (sameType.First().firstTurn != 1) errors.Add($"{path}: {sameType.Key} がターン1から始まっていない");
                if (sameType.GroupBy(c => c.firstTurn).Any(g => g.Count() > 1))
                    errors.Add($"{path}: 同じターンの {sameType.Key} が複数ある");
            }

            var animator = target.GetComponent<Animator>();
            bool animated = animator != null && animator.enabled;
            var trigger = target.GetComponent<MessageTrigger>();
            foreach (TurnChange change in target.Changes)
            {
                if (change.type == TurnChange.Type.Message)
                {
                    if (trigger == null) errors.Add($"{path}: MessageTriggerがないのにMessageがある");
                    continue;
                }
                if (!change.active) continue;
                if (animated != (change.sprite == null))
                    errors.Add($"{path}: ターン {change.firstTurn} の sprite は、アニメーションするキャラだけ空にする");
                if (change.fireOnCollision && trigger == null)
                    errors.Add($"{path}: MessageTriggerがないので fireOnCollision は働かない");
            }
        }
        AssertNoErrors(errors);
    }

    // 編集画面で見える姿と、実際に始まったときの姿を揃える
    [Test]
    public void シーンに置かれた姿はターン1と一致する()
    {
        var errors = new List<string>();
        try
        {
            foreach (TurnDrivenObject target in All<TurnDrivenObject>())
            {
                string placed = DescribeState(target);
                target.Apply(1);
                if (DescribeState(target) != placed)
                    errors.Add($"{PathOf(target.transform)}: シーンは {placed}、ターン1は {DescribeState(target)}");
            }
        }
        finally
        {
            OpenScene();
        }
        AssertNoErrors(errors);
    }

    [Test]
    public void 会話だけが変わっても演出で動かした位置は戻らない()
    {
        var gameObject = new GameObject("TurnDrivenObjectProbe");
        try
        {
            var trigger = gameObject.AddComponent<MessageTrigger>();
            var target = gameObject.AddComponent<TurnDrivenObject>();
            PrivateAccess.Set(target, "changes", new List<TurnChange>
            {
                new TurnChange { type = TurnChange.Type.State, firstTurn = 1, position = Vector2.one },
                new TurnChange { type = TurnChange.Type.Message, firstTurn = 1, message = "a" },
                new TurnChange { type = TurnChange.Type.Message, firstTurn = 5, message = "b" },
                new TurnChange { type = TurnChange.Type.State, firstTurn = 9, position = Vector2.zero }
            });

            target.Apply(1);
            Assert.AreEqual(Vector3.one - Vector3.forward, gameObject.transform.localPosition);
            Assert.AreEqual("a", trigger.message);

            var moved = new Vector3(7f, 7f, 0f);
            gameObject.transform.localPosition = moved;
            target.Apply(6);
            Assert.AreEqual("b", trigger.message);
            Assert.AreEqual(moved, gameObject.transform.localPosition);

            target.Apply(9);
            Assert.AreEqual(Vector3.zero, gameObject.transform.localPosition);
        }
        finally
        {
            Object.DestroyImmediate(gameObject);
        }
    }

    // ロードでは、途中のターンを飛ばして現在のターンだけを反映する
    [Test]
    public void ターンごとの状態は途中のターンを飛ばしても同じになる()
    {
        TurnDrivenObject[] targets = All<TurnDrivenObject>().ToArray();
        int[] turns = All<SetTurn>()
            .Select(c => PrivateAccess.Get<AnyVariableAndDataPair>(c, "anyVar").data.integerData.Value)
            .Distinct().OrderBy(t => t).ToArray();
        Assert.IsNotEmpty(targets);
        Assert.Greater(turns.Length, 10, "検査対象が見つからない");

        var errors = new List<string>();
        try
        {
            foreach (TurnDrivenObject target in targets)
            {
                Action reset = RememberState(target);
                var inOrder = new List<string>();
                foreach (int turn in turns)
                {
                    target.Apply(turn);
                    inOrder.Add(DescribeState(target));
                }

                for (int i = 0; i < turns.Length; i++)
                {
                    reset();
                    target.Apply(turns[i]);
                    string direct = DescribeState(target);
                    if (direct != inOrder[i])
                        errors.Add($"{PathOf(target.transform)}: ターン {turns[i]} 順に進むと {inOrder[i]}、直接なら {direct}");
                }
                reset();
            }
        }
        finally
        {
            OpenScene();
        }
        AssertNoErrors(errors);
    }

    private static string DescribeState(TurnDrivenObject target)
    {
        // 見えない間の位置や絵は、遊ぶ人にとって意味がない
        if (!target.gameObject.activeSelf) return "非表示";

        var renderer = target.GetComponent<SpriteRenderer>();
        var trigger = target.GetComponent<MessageTrigger>();
        return $"表示 位置={target.transform.localPosition}"
            + $" 絵={(renderer != null ? renderer.sprite : null)} fireOnCollision={trigger != null && trigger.fireOnCollision}"
            + $" message={(trigger != null ? trigger.message : null)}";
    }

    private static Action RememberState(TurnDrivenObject target)
    {
        var renderer = target.GetComponent<SpriteRenderer>();
        var trigger = target.GetComponent<MessageTrigger>();
        bool active = target.gameObject.activeSelf;
        Vector3 position = target.transform.localPosition;
        Sprite sprite = renderer != null ? renderer.sprite : null;
        bool fireOnCollision = trigger != null && trigger.fireOnCollision;
        string message = trigger != null ? trigger.message : null;
        return () =>
        {
            target.gameObject.SetActive(active);
            target.transform.localPosition = position;
            if (renderer != null) renderer.sprite = sprite;
            if (trigger != null)
            {
                trigger.fireOnCollision = fireOnCollision;
                trigger.message = message;
            }
            // 読み込み直した直後と同じく、まだ何も反映していない状態にする
            PrivateAccess.Set(target, "appliedState", null);
            PrivateAccess.Set(target, "appliedMessage", null);
        };
    }

    // 復元時に毎回同じ状態へ揃えるか、イベント内だけで使うもの
    private static readonly string[] NotStoryObjects =
    {
        "Player", "Flowchart", "BattleCanvas", "MainUICanvas", "EventCanvas", "Screen", "Filter", "AttackObject",
        "Knowledji", // 会話のために近くへ来るが、終わるまでに元の場所へ戻る
        "PastSelf" // 回想の中だけに現れる
    };

    [Test]
    public void Flowchartが変えるオブジェクトの結果はターンかセーブデータから決まる()
    {
        OptionalEnemyRegistry registry = All<OptionalEnemyRegistry>().Single();
        CollectionAssert.AllItemsAreUnique(registry.Entries.Select(e => e.id));
        CollectionAssert.AllItemsAreNotNull(registry.Entries.Select(e => e.target));

        // 敵はEndBattleが変数経由で無効にするため、コマンドの対象には現れない
        List<GameObject> changed = All<EnemyController>().Select(e => e.gameObject).ToList();
        foreach (Command command in All<Command>())
        {
            switch (command)
            {
                case SetActive _:
                    changed.Add(PrivateAccess.Get<GameObjectData>(command, "_targetGameObject").gameObjectVal);
                    break;
                case SetPosition _:
                case Move _:
                    changed.Add(PrivateAccess.Get<GameObject>(command, "targetObject"));
                    break;
                case FadeSprite _:
                    changed.Add(PrivateAccess.Get<SpriteRenderer>(command, "spriteRenderer").gameObject);
                    break;
                case InvokeMethod _:
                    if (PrivateAccess.Get<string>(command, "targetMethod") == nameof(MessageTrigger.SetFireOnCollision))
                        changed.Add(PrivateAccess.Get<GameObject>(command, "targetObject"));
                    break;
                case SetSprite _:
                    changed.AddRange(PrivateAccess.Get<List<SpriteRenderer>>(command, "spriteRenderers")
                        .Select(r => r.gameObject));
                    break;
            }
        }

        Assert.Greater(changed.Count, 20, "検査対象が見つからない");
        AssertNoErrors(changed.Where(o => o != null).Distinct()
            .Where(o => !NotStoryObjects.Contains(o.name)
                && o.GetComponent<TurnDrivenObject>() == null
                && registry.Entries.All(e => e.target != o))
            .Select(o => $"{PathOf(o.transform)}: TurnDrivenObjectもOptionalEnemyRegistryへの登録もない"));
    }

    [Test]
    public void Flowchartが鳴らすBGMは名前から探せる()
    {
        AudioClip[] clips = All<PlayMusic>().Select(c => PrivateAccess.Get<AudioClip>(c, "musicClip"))
            .Where(c => c != null).Distinct().ToArray();
        Assert.IsNotEmpty(clips);
        AssertNoErrors(clips.Where(c => GameStateService.FindMusic(c.name) != c).Select(c => c.name));
    }

    [Test]
    public void 送るメッセージに受け手がある()
    {
        AssertNoErrors(MissingReceivers());
    }

    [Test]
    public void Fungusから呼ぶメソッドが存在する()
    {
        var errors = new List<string>();
        InvokeMethod[] commands = All<InvokeMethod>().ToArray();
        Assert.Greater(commands.Length, 0, "検査対象が見つからない");

        foreach (InvokeMethod command in commands)
        {
            var target = PrivateAccess.Get<GameObject>(command, "targetObject");
            string typeName = PrivateAccess.Get<string>(command, "targetComponentAssemblyName");
            string methodName = PrivateAccess.Get<string>(command, "targetMethod");
            var parameters = PrivateAccess.Get<InvokeMethodParameter[]>(command, "methodParameters");
            string label = $"{PathOf(command)} (itemId {command.ItemId}): {typeName} {methodName}";

            Type type = ReflectionHelper.GetType(typeName);
            Component component = target != null && type != null ? target.GetComponent(type) : null;
            if (component == null)
            {
                errors.Add(label + " -> 対象のコンポーネントがない");
                continue;
            }

            Type[] types = parameters.Select(p => ReflectionHelper.GetType(p.objValue.typeAssemblyname)).ToArray();
            if (types.Contains(null) || UnityEventBase.GetValidMethodInfo(component, methodName, types) == null)
            {
                errors.Add(label + " -> メソッドがない、または引数が合わない");
            }
        }
        AssertNoErrors(errors);
    }

    [Test]
    public void すべてのアイテムに入手手段が1つずつある()
    {
        ItemCollectionService service = All<ItemCollectionService>().Single();
        WorldItem[] worldItems = All<WorldItem>().ToArray();
        foreach (WorldItem item in worldItems)
        {
            Assert.AreSame(service, PrivateAccess.Get<ItemCollectionService>(item, "itemCollectionService"), PathOf(item));
        }

        // マップに置かれたアイテムと、会話からIDを指定して渡すアイテム
        IEnumerable<int> placed = worldItems.Select(item => PrivateAccess.Get<int>(item, "itemId"));
        IEnumerable<int> given = All<InvokeMethod>()
            .Where(c => PrivateAccess.Get<GameObject>(c, "targetObject") == service.gameObject
                && PrivateAccess.Get<string>(c, "targetMethod") == "CollectItem")
            .Select(c => PrivateAccess.Get<InvokeMethodParameter[]>(c, "methodParameters").Single().objValue.intValue);
        int[] ids = placed.Concat(given).ToArray();

        // ItemWindowManagerは0から順番にIDを使うため、抜けがあってはいけない
        Assert.Greater(service.ItemCount, 0, "アイテムの定義がない");
        CollectionAssert.AreEquivalent(Enumerable.Range(0, service.ItemCount), ids);
        foreach (int id in ids) Assert.IsNotNull(service.GetItem(id), $"ID {id} の定義がない");
    }

    [Test]
    public void 敵の名前とHPが設定されている()
    {
        EnemySetting[] enemies = All<EnemyController>().Select(e => e.GetComponent<EnemySetting>()).ToArray();
        Assert.Greater(enemies.Length, 0, "検査対象が見つからない");
        foreach (EnemySetting enemy in enemies)
        {
            Assert.IsNotNull(enemy, "EnemySettingのない敵がいる");
            Assert.IsNotEmpty(enemy.enemyName, PathOf(enemy));
            Assert.Greater(enemy.startingHp, 0, PathOf(enemy));
            Assert.Greater(enemy.level, 0, PathOf(enemy));
        }
    }

    private List<string> MissingReceivers()
    {
        var story = ReceivedMessages("Flowchart");
        var battle = ReceivedMessages("BattleFlowchart");
        var missing = new List<string>();
        int count = 0;

        void Check(ICollection<string> receivers, string message, Component sender)
        {
            if (string.IsNullOrEmpty(message)) return;
            count++;
            if (!receivers.Contains(message))
            {
                missing.Add($"{PathOf(sender)}: '{message}' の受け手がない");
            }
        }

        foreach (var trigger in All<MessageTrigger>())
        {
            if (PrivateAccess.Get<bool>(trigger, "isEnemy"))
            {
                Check(battle, "encounter", trigger);
                Check(story.Union(battle).ToList(), trigger.onBattleEndMessage, trigger);
            }
            else
            {
                Check(story, trigger.message, trigger);
            }
        }
        foreach (var target in All<TurnDrivenObject>())
        {
            foreach (TurnChange change in target.Changes.Where(c => c.type == TurnChange.Type.Message))
                Check(story, change.message, target);
        }

        Assert.Greater(count, 0, "検査対象が見つからない");
        return missing;
    }

    private static List<string> ReceivedMessages(string flowchartName)
    {
        return GameObject.Find(flowchartName).GetComponents<MessageReceived>()
            .Select(r => PrivateAccess.Get<string>(r, "message")).ToList();
    }

    // 無効なオブジェクトも含めて集める
    private IEnumerable<T> All<T>() where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
    }

    private static string PathOf(Component component)
    {
        string path = component.name;
        for (Transform t = component.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
        return path;
    }

    private static void AssertNoErrors(IEnumerable<string> errors)
    {
        string[] list = errors.ToArray();
        Assert.IsEmpty(list, string.Join("\n", list));
    }
}
