using TMPro;
using UnityEngine;

/// <summary>
/// オートセーブをしたことを、小さな文字の点滅で知らせる。
/// 書き込みは一瞬で終わるため、気付けるように決まった時間だけ見せる。
/// </summary>
public sealed class AutoSaveIndicator : MonoBehaviour
{
    private const float SavingSeconds = 3f;
    private const int Blinks = 3;
    private const float CompleteSeconds = 2f;
    private const float CompleteFadeSeconds = 0.4f;
    private const float FailedSeconds = 3f;

    [SerializeField] private GameSaveService gameSave;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;

    private float elapsed = float.PositiveInfinity;
    private bool succeeded;

    private void OnEnable()
    {
        gameSave.AutoSaved += Show;
        group.alpha = 0f;
    }

    private void OnDisable()
    {
        gameSave.AutoSaved -= Show;
    }

    private void Show(bool success)
    {
        succeeded = success;
        elapsed = 0f;
        label.text = TextAt(elapsed, succeeded);
    }

    // メニューを開いて時間が止まっていても、表示は進める
    private void Update()
    {
        if (float.IsPositiveInfinity(elapsed)) return;

        elapsed += Time.unscaledDeltaTime;
        label.text = TextAt(elapsed, succeeded);
        group.alpha = AlphaAt(elapsed, succeeded);
        if (elapsed >= Duration(succeeded)) elapsed = float.PositiveInfinity;
    }

    public static float Duration(bool success)
    {
        return success ? SavingSeconds + CompleteSeconds : FailedSeconds;
    }

    public static string TextAt(float seconds, bool success)
    {
        if (!success) return "AUTO SAVE FAILED";
        return seconds < SavingSeconds ? "AUTO SAVING..." : "AUTO SAVE COMPLETE!";
    }

    /// <summary>
    /// 成功は、滑らかに点滅した後、完了の文字を浮かび上がらせて消す。文字は透明な間に切り替わる。
    /// 失敗は、見落とさないよう点滅させない。
    /// </summary>
    public static float AlphaAt(float seconds, bool success)
    {
        if (seconds >= Duration(success)) return 0f;
        if (!success) return 1f;
        if (seconds < SavingSeconds)
            return 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Blinks * seconds / SavingSeconds);

        float shown = seconds - SavingSeconds;
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(shown, CompleteSeconds - shown) / CompleteFadeSeconds);
    }
}
