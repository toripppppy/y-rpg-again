using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
    // 体がぎりぎり通れる隙間も見つけられる細かさ
    private const float Step = 0.0625f;

    // 木は32x32のタイルを組み合わせて表す。重なる木は、奥（Back）と手前（Front）の組に塗り分ける
    private static readonly string[] Sets = { "Back", "Front" };
    private static readonly Regex PieceName = new Regex(@"^(Tree\w+)_r(\d+)_c(\d+)$");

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

        foreach (string set in Sets)
        {
            var trunks = FindTreeMap(set + "Trunk").GetComponent<TilemapCollider2D>();
            trunks.ProcessTilemapChanges();
            Assert.Greater(trunks.shapeCount, 0, set + "Trunk の当たり判定が作られていない");
        }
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
    public void 木を作るタイルが欠けずに揃っている()
    {
        Dictionary<string, string[]> kinds = PiecesByKind();
        var broken = new List<string>();
        int count = 0;
        foreach (string set in Sets)
        {
            foreach (var tree in PaintedPieces(set).GroupBy(p => (p.kind, p.corner)))
            {
                count++;
                string[] missing = kinds[tree.Key.kind].Except(tree.Select(p => p.name))
                    .Where(name => !IsHiddenBySouthWall(tree.Key.corner, name, kinds[tree.Key.kind])).ToArray();
                if (missing.Length > 0)
                    broken.Add($"{set} {tree.Key.kind} 左上{tree.Key.corner} 不足: {string.Join(", ", missing)}");
            }
        }
        Assert.Greater(count, 0, "木が1本もない");
        CollectionAssert.IsEmpty(broken);
    }

    [Test]
    public void 当たり判定のある木のタイルは幹に塗られている()
    {
        var misplaced = new List<string>();
        foreach (string set in Sets)
        {
            Tilemap leaves = FindTreeMap(set + "Leaves");
            foreach (Vector3Int cell in leaves.cellBounds.allPositionsWithin)
            {
                if (leaves.HasTile(cell) && leaves.GetColliderType(cell) != Tile.ColliderType.None)
                    misplaced.Add($"{leaves.name} {cell} {leaves.GetTile(cell).name}");
            }
        }
        CollectionAssert.IsEmpty(misplaced);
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

    private static Tilemap FindTreeMap(string name)
    {
        return GameObject.Find("TreeGrid/" + name).GetComponent<Tilemap>();
    }

    // 南の壁の裏に生えた木は、壁に隠れる部分を塗らない。木の中心が隠れる段は、横にはみ出す影も塗らない
    private bool IsHiddenBySouthWall(Vector3Int corner, string name, string[] pieces)
    {
        Tilemap trees = FindTreeMap("BackLeaves");
        Vector3Int cell = corner - CornerOffset(PieceName.Match(name));
        int width = pieces.Max(piece => -CornerOffset(PieceName.Match(piece)).x) + 1;
        var middle = new Vector3Int(corner.x + width / 2, cell.y, 0);
        return trees.GetCellCenterWorld(cell).y < Forest.yMin
            && new[] { cell, middle }.Any(c => ground.HasTile(ground.WorldToCell(trees.GetCellCenterWorld(c))));
    }

    // タイルのマスから、木の左上のマスまでの差
    private static Vector3Int CornerOffset(Match piece)
    {
        return new Vector3Int(-int.Parse(piece.Groups[3].Value), int.Parse(piece.Groups[2].Value), 0);
    }

    // 木の種類ごとに、1本を作るのに必要なタイルの名前
    private static Dictionary<string, string[]> PiecesByKind()
    {
        return AssetDatabase.FindAssets("t:Tile", new[] { "Assets/Sprites/Tilemap/Tree" })
            .Select(id => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(id)))
            .GroupBy(name => PieceName.Match(name).Groups[1].Value)
            .ToDictionary(group => group.Key, group => group.ToArray());
    }

    // 塗られたタイルと、それが属する木の左上のマス
    private static List<(string kind, Vector3Int corner, string name)> PaintedPieces(string set)
    {
        var pieces = new List<(string kind, Vector3Int corner, string name)>();
        foreach (Tilemap map in new[] { FindTreeMap(set + "Trunk"), FindTreeMap(set + "Leaves") })
        {
            foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                if (!map.HasTile(cell)) continue;
                string name = map.GetTile(cell).name;
                Match match = PieceName.Match(name);
                Assert.IsTrue(match.Success, $"{map.name} {cell} に木以外のタイル {name} がある");
                pieces.Add((match.Groups[1].Value, cell + CornerOffset(match), name));
            }
        }
        return pieces;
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
                Assert.Less(reached.Count, 40000, "森の外へ際限なく出られる");
                reached.Add(to);
                next.Enqueue(to);
            }
        }
        return reached;
    }

    private bool IsBlocked(Vector2 position)
    {
        // 森のエリア（SRoom）は、入ったことを知るだけで体をさえぎらない
        return Physics2D.OverlapCapsuleAll(position + body.offset, body.size, body.direction, 0f)
            .Any(c => !c.isTrigger && c.GetComponent<Tilemap>() != null);
    }
}
