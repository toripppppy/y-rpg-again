/// <summary>
/// どのセーブデータかを見分けるための、画面に出す短い説明を作る。
/// </summary>
public static class SaveSummary
{
    public static string Describe(GameSaveData data)
    {
        string player = string.IsNullOrEmpty(data.player.name)
            ? "名前未登録"
            : $"{data.player.name}  Lv.{data.player.level}";
        return $"{data.savedAt}\n{player}";
    }
}
