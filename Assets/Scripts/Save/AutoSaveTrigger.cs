/// <summary>
/// 「ターンが変わったら、その出来事が終わったときに1回だけオートセーブする」という規則を持つ。
/// ターンはほとんどが会話の途中で変わり、その時点の状態からは再開できないため、終わるまで待つ。
/// </summary>
public sealed class AutoSaveTrigger
{
    private bool turnChanged;

    public void TurnChanged()
    {
        turnChanged = true;
    }

    public void Cancel()
    {
        turnChanged = false;
    }

    /// <summary>
    /// 今オートセーブすべきならtrueを返す。同じ変化に対して2回はtrueにならない。
    /// </summary>
    public bool TakeDue(bool inEvent)
    {
        if (!turnChanged || inEvent) return false;

        turnChanged = false;
        return true;
    }
}
