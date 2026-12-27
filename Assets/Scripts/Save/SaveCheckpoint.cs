using System;

/// <summary>
/// 「イベント中に保存したら、そのイベントが始まる直前の状態を使う」という規則を持つ。
/// ブロックの呼び出し、選択肢、戦闘でつながる一連の流れを、1つのイベントとして扱う。
/// </summary>
public sealed class SaveCheckpoint
{
    // 選択肢を選んだ直後など、イベントの途中でも一瞬だけ何も動いていないフレームがある
    public const int IdleFramesToFinish = 3;

    private GameSaveData beforeEvent;
    private bool inEvent;

    public bool InEvent => inEvent;
    private int idleFrames;

    /// <summary>
    /// イベントが始まる直前に呼ぶ。すでにイベント中なら、最初の状態を残す。
    /// </summary>
    public void BeginEvent(Func<GameSaveData> capture)
    {
        if (inEvent) return;

        beforeEvent = capture();
        inEvent = true;
        idleFrames = 0;
    }

    /// <summary>
    /// 毎フレーム、イベントの処理が動いているかを伝える。
    /// </summary>
    public void Observe(bool busy)
    {
        if (busy)
        {
            // BeginEventを通らずに始まったもの（プロローグ）は、戻る先がない
            inEvent = true;
            idleFrames = 0;
            return;
        }

        if (!inEvent || ++idleFrames < IdleFramesToFinish) return;

        inEvent = false;
        beforeEvent = null;
    }

    /// <summary>
    /// いま保存すべき状態を返す。保存できる状態がなければnullを返す。
    /// </summary>
    public GameSaveData Resolve(Func<GameSaveData> capture)
    {
        return inEvent ? beforeEvent : capture();
    }
}
