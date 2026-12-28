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

    /// <summary>続きから始めるときのデータ。最初から始めるときはnull。</summary>
    public GameSaveData Chosen { get; private set; }

    public bool IsOpen => panel.activeSelf;

    // 選ぶ前のゲーム画面が一瞬見えないよう、最初の描画より前に出す
    private void Awake()
    {
        continueButton.onClick.AddListener(Continue);
        newGameButton.onClick.AddListener(Close);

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
        while (IsOpen) yield return null;
    }

    private void Continue()
    {
        Chosen = latest;
        Close();
    }

    private void Close()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
    }
}
