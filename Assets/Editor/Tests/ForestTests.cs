using System.Collections.Generic;
using System.Linq;
using Fungus;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// 北西の森（SRoom）の地形を検査する。木を塗り直したときに、物語が進まなくなるのを防ぐ
public class ForestTests
{
    // 森の床の範囲と、南の出入口
    private static readonly Rect Forest = Rect.MinMaxRect(-20f, -7f, -12f, 5f);
    private static readonly Vector2 Entrance = new Vector2(-14f, -9f);
    private const float Step = 0.25f;

    private Tilemap ground;
    private CapsuleCollider2D body;
    private List<string> savedPaths;
    private List<string> rebuiltPaths;

    [OneTimeSetUp]
    public void OpenScene()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        ground = GameObject.Find("Grid/Object").GetComponent<Tilemap>();
        RebuildCollision();
        body = GameObject.Find("Player").GetComponent<CapsuleCollider2D>();
        Physics2D.SyncTransforms();
    }

    [OneTimeTearDown]
    public void CloseScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    // 開いただけでは、シーンに保存された当たり判定のままになる。塗られたタイルから作り直して調べる
    private void RebuildCollision()
    {
        var tiles = ground.GetComponent<TilemapCollider2D>();
        var outline = ground.GetComponent<CompositeCollider2D>();
        savedPaths = PathsOf(outline);

        tiles.usedByComposite = false;
        tiles.ProcessTilemapChanges();
        Assert.Greater(tiles.shapeCount, 0, "タイルの当たり判定が作られていない");
        tiles.usedByComposite = true;
        outline.GenerateGeometry();
        rebuiltPaths = PathsOf(outline);
    }

    [Test]
    public void 保存された当たり判定は塗られたタイルと一致する()
    {
        CollectionAssert.AreEquivalent(rebuiltPaths, savedPaths);
    }

    [Test]
    public void 森のイベントの立ち位置へ出入口から歩いて行ける()
    {
        HashSet<Vector2> walkable = WalkFromEntrance();
        List<Vector2> places = EventPlaces();
        Assert.AreEqual(3, places.Count, "パチ、プレイヤー、スライムの位置が見つからない");
        CollectionAssert.IsSubsetOf(places, walkable);
    }

    [Test]
    public void 森からは出入口以外へ抜けられない()
    {
        Vector2[] outside = WalkFromEntrance()
            .Where(p => p.y > Forest.yMin && !Forest.Contains(p)).ToArray();
        CollectionAssert.IsEmpty(outside);
    }

    [Test]
    public void 木は葉と幹が同じマスに揃っている()
    {
        Tilemap[] leafMaps = { FindMap("LowerLayer"), FindMap("Layer") };
        var trunks = Trees(ground, "_Trunk");
        Assert.IsNotEmpty(trunks);
        CollectionAssert.AreEquivalent(trunks, leafMaps.SelectMany(map => Trees(map, "_Leaves")));
    }

    [Test]
    public void 塗られたタイルの絵がすべて実在する()
    {
        var missing = new List<string>();
        foreach (Tilemap map in Object.FindObjectsOfType<Tilemap>())
        {
            foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                if (map.HasTile(cell) && map.GetSprite(cell) == null) missing.Add($"{map.name} {cell}");
            }
        }
        CollectionAssert.IsEmpty(missing);
    }

    // 輪郭ごとに、点の数と範囲で表す
    private static List<string> PathsOf(CompositeCollider2D outline)
    {
        var paths = new List<string>();
        for (int i = 0; i < outline.pathCount; i++)
        {
            var points = new Vector2[outline.GetPathPointCount(i)];
            outline.GetPath(i, points);
            paths.Add($"{points.Length}点 x {points.Min(p => p.x):0.00}〜{points.Max(p => p.x):0.00}"
                + $" y {points.Min(p => p.y):0.00}〜{points.Max(p => p.y):0.00}");
        }
        return paths;
    }

    private static Tilemap FindMap(string name)
    {
        return GameObject.Find("Grid/" + name).GetComponent<Tilemap>();
    }

    private static List<string> Trees(Tilemap map, string part)
    {
        var trees = new List<string>();
        foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            TileBase tile = map.GetTile(cell);
            if (tile != null && tile.name.StartsWith("Tree") && tile.name.EndsWith(part))
                trees.Add($"{tile.name.Replace(part, "")} {cell}");
        }
        return trees;
    }

    private static List<Vector2> EventPlaces()
    {
        Block block = GameObject.Find("Flowchart").GetComponent<Flowchart>().FindBlock("enterSRoom");
        return block.CommandList.Select(c => new SerializedObject(c).FindProperty("position"))
            .Where(p => p != null && p.propertyType == SerializedPropertyType.Vector2)
            .Select(p => p.vector2Value).ToList();
    }

    // プレイヤーの体の大きさで、出入口から歩いて届く場所をすべて集める
    private HashSet<Vector2> WalkFromEntrance()
    {
        var reached = new HashSet<Vector2> { Entrance };
        var next = new Queue<Vector2>(reached);
        while (next.Count > 0)
        {
            Vector2 from = next.Dequeue();
            foreach (Vector2 direction in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                Vector2 to = from + direction * Step;
                // 南の廊下は森の検査に関係ないので、手前で止める
                if (to.y < Entrance.y || reached.Contains(to) || IsBlocked(to)) continue;
                Assert.Less(reached.Count, 10000, "森の外へ際限なく出られる");
                reached.Add(to);
                next.Enqueue(to);
            }
        }
        return reached;
    }

    private bool IsBlocked(Vector2 position)
    {
        return Physics2D.OverlapCapsuleAll(position + body.offset, body.size, body.direction, 0f)
            .Any(c => c.gameObject == ground.gameObject);
    }
}
