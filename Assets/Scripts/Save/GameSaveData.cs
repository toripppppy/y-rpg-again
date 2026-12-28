using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// 1回分のセーブデータ。Unityのシーンに依存しない値だけを持つ。
/// 何を保存するかの一覧は docs/save-data.md にある。
/// </summary>
[Serializable]
public sealed class GameSaveData
{
    // 項目の意味を変えたら上げる。古い形式を誤って読み込まないため
    public const int CurrentVersion = 2;

    public int version = CurrentVersion;
    // 保存した時刻。文字の順に並べると、時刻の順になる
    public string savedAt = "";
    public int turn;
    public PlayerSaveData player = new PlayerSaveData();
    public List<int> collectedItemIds = new List<int>();
    public MusicSaveData music = new MusicSaveData();
    public List<OptionalEnemySaveData> optionalEnemies = new List<OptionalEnemySaveData>();

    public void MarkSaved(DateTime time)
    {
        savedAt = time.ToString("yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    public bool IsSavedAfter(GameSaveData other)
    {
        return string.CompareOrdinal(savedAt, other.savedAt) > 0;
    }

    /// <summary>
    /// 復元に使える内容かを確かめる。使えない場合は理由を返し、使える場合はnullを返す。
    /// </summary>
    public string FindProblem()
    {
        if (version != CurrentVersion) return $"対応していない形式です（version {version}）";
        if (turn < 1) return $"ターンが正しくありません（{turn}）";
        if (player == null || collectedItemIds == null || music == null || optionalEnemies == null)
            return "必要な項目がありません";
        if (player.level < 1 || player.xp < 0) return "プレイヤーの情報が正しくありません";

        var ids = new HashSet<string>();
        foreach (OptionalEnemySaveData enemy in optionalEnemies)
        {
            if (enemy == null || string.IsNullOrEmpty(enemy.id) || !ids.Add(enemy.id))
                return "敵の情報が正しくありません";
        }

        return null;
    }
}

[Serializable]
public sealed class PlayerSaveData
{
    // 受付で登録する前は空
    public string name = "";
    public int level = 1;
    public int xp;
    public float x;
    public float y;
}

[Serializable]
public sealed class MusicSaveData
{
    // 鳴っていなければ空
    public string clip = "";
    public bool loop;
}

/// <summary>
/// 倒すかどうかがプレイヤー次第の敵1体分の状態。
/// </summary>
[Serializable]
public sealed class OptionalEnemySaveData
{
    public string id = "";
    public bool present;
}
