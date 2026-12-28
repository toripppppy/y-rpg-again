using TMPro;
using UnityEngine;

/// <summary>
/// オートセーブをしたことを、小さな文字の点滅で知らせる。
/// 書き込みは一瞬で終わるため、気付けるように決まった時間だけ見せる。
/// </summary>
public sealed class AutoSaveIndicator : MonoBehaviour
{
    private const float VisibleSeconds = 3f;
    private const int Blinks = 3;

    [SerializeField] private GameSaveService gameSave;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;

    private float elapsed = VisibleSeconds;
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
        label.text = success ? "AUTO SAVING..." : "AUTO SAVE FAILED";
        elapsed = 0f;
    }

    // メニューを開いて時間が止まっていても、表示は進める
    private void Update()
    {
        if (elapsed >= VisibleSeconds) return;

        elapsed += Time.unscaledDeltaTime;
        group.alpha = AlphaAt(elapsed, succeeded);
    }

    /// <summary>
    /// 成功は、透明から始まり透明で終わる滑らかな点滅。失敗は、見落とさないよう点滅させない。
    /// </summary>
    public static float AlphaAt(float seconds, bool success)
    {
        if (seconds >= VisibleSeconds) return 0f;
        if (!success) return 1f;
        return 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Blinks * seconds / VisibleSeconds);
    }
}
