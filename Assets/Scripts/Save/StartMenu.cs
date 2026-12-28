using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 起動時に、続きから始めるか最初から始めるかを選ぶ画面。セーブデータがなければ出さない。
/// </summary>
public sealed class StartMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private TMP_Text savedDataText;

    private GameSaveData latest;
    private bool decided;

    /// <summary>続きから始めるときのデータ。最初から始めるときはnull。</summary>
    public GameSaveData Chosen { get; private set; }

    public bool IsOpen => panel.activeSelf;

    // 選ぶ前のゲーム画面が一瞬見えないよう、最初の描画より前に出す
    private void Awake()
    {
        continueButton.onClick.AddListener(() => Decide(latest));
        newGameButton.onClick.AddListener(() => Decide(null));

        bool needsChoice = !GameSaveService.IsLoading && GameSaveService.Slots.AnyExists;
        panel.SetActive(needsChoice);
        if (!needsChoice) return;

        // 選ぶまでは、後ろにいるプレイヤーやキャラを動かさない
        Time.timeScale = 0f;

        continueButton.interactable = GameSaveService.Slots.TryLoadLatest(out latest, out string problem);
        savedDataText.text = latest != null ? SaveSummary.Describe(latest) : problem;
    }

    public IEnumerator WaitForChoice()
    {
        if (!IsOpen) yield break;

        while (!decided) yield return null;
        // 選んだフレームでは、まだ時間が進まない。そこで会話を始めると、
        // 会話ウィンドウが透明なまま、表示し終わったとみなされて消えてしまう
        yield return null;
        // 待つ間に後ろのゲーム画面が見えないよう、最後に閉じる
        panel.SetActive(false);
    }

    private void Decide(GameSaveData chosen)
    {
        if (decided) return;

        decided = true;
        Chosen = chosen;
        Time.timeScale = 1f;
    }
}
