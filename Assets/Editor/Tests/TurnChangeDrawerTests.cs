using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TurnChangeDrawerTests
{
    private GameObject gameObject;
    private SerializedObject serialized;
    private SerializedProperty change;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("TurnChangeDrawerTests");
        var target = gameObject.AddComponent<TurnDrivenObject>();
        PrivateAccess.Set(target, "changes", new List<TurnChange> { new TurnChange { firstTurn = 10 } });
        serialized = new SerializedObject(target);
        change = serialized.FindProperty("changes").GetArrayElementAtIndex(0);
    }

    [TearDown]
    public void TearDown()
    {
        serialized.Dispose();
        Object.DestroyImmediate(gameObject);
    }

    [Test]
    public void 種類を選ぶと設定できる項目が切り替わる()
    {
        CollectionAssert.AreEqual(new[] { "type", "firstTurn", "active", "position", "sprite", "fireOnCollision" },
            TurnChangeDrawer.VisibleFields(change).ToArray());

        change.FindPropertyRelative("active").boolValue = false;
        CollectionAssert.AreEqual(new[] { "type", "firstTurn", "active" },
            TurnChangeDrawer.VisibleFields(change).ToArray());

        change.FindPropertyRelative("type").enumValueIndex = (int)TurnChange.Type.Message;
        CollectionAssert.AreEqual(new[] { "type", "firstTurn", "message" },
            TurnChangeDrawer.VisibleFields(change).ToArray());
    }

    [Test]
    public void 見出しだけで内容が分かる()
    {
        Assert.AreEqual("10〜 State: 表示 (0, 0)", TurnChangeDrawer.Summary(change));
        change.FindPropertyRelative("type").enumValueIndex = (int)TurnChange.Type.Message;
        Assert.AreEqual("10〜 Message: （なし）", TurnChangeDrawer.Summary(change));
        change.FindPropertyRelative("message").stringValue = "pachi3";
        Assert.AreEqual("10〜 Message: pachi3", TurnChangeDrawer.Summary(change));
    }
}
