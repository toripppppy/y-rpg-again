using System.Collections.Generic;
using Fungus;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 手動セーブとロードのメニュー。開いている間はゲームを止める。
/// </summary>
// クリックが会話や攻撃に伝わる前に判定するため、ほかのUpdateより先に動かす
[DefaultExecutionOrder(-100)]
public sealed class ManualSaveMenu : MonoBehaviour
{
    [SerializeField] private GameSaveService gameSave;
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text savedDataText;
    [SerializeField] private TMP_Text resultText;

    private readonly List<DialogInput> pausedInputs = new List<DialogInput>();
    private DialogInput[] dialogInputs;
    private float timeScaleBeforeOpen = 1f;

    /// <summary>
    /// クリックがこのメニューへの操作かどうか。trueの間、ゲーム側はクリックを無視する。
    /// </summary>
    public static bool CapturesClick { get; private set; }

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        saveButton.onClick.AddListener(Save);
        loadButton.onClick.AddListener(Load);
        closeButton.onClick.AddListener(Close);
        panel.SetActive(false);
    }

    private void Start()
    {
        dialogInputs = FindObjectsOfType<DialogInput>(true);
    }

    private void Update()
    {
        CapturesClick = panel.activeSelf || RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)openButton.transform, Input.mousePosition);

        if (CapturesClick) PauseDialogInputs();
        else ResumeDialogInputs();
    }

    private void OnDisable()
    {
        if (panel.activeSelf) Close();
        CapturesClick = false;
        ResumeDialogInputs();
    }

    public void Open()
    {
        timeScaleBeforeOpen = Time.timeScale;
        Time.timeScale = 0f;
        resultText.text = "";
        panel.SetActive(true);
        ShowSavedData();
        ClearSelection();
    }

    public void Close()
    {
        panel.SetActive(false);
        Time.timeScale = timeScaleBeforeOpen;
        ClearSelection();
    }

    private void Save()
    {
        gameSave.TrySave(out string message);
        resultText.text = message;
        ShowSavedData();
        ClearSelection();
    }

    private void Load()
    {
        // 成功するとシーンごと読み込み直され、このメニューも閉じる
        if (!gameSave.TryLoad(out string message)) resultText.text = message;
        ClearSelection();
    }

    private void ShowSavedData()
    {
        bool canLoad = GameSaveService.Repository.TryLoad(out GameSaveData data, out string problem);
        loadButton.interactable = canLoad;
        if (!canLoad)
        {
            savedDataText.text = problem;
            return;
        }

        string player = string.IsNullOrEmpty(data.player.name)
            ? "名前未登録"
            : $"{data.player.name}  Lv.{data.player.level}";
        savedDataText.text = $"{data.savedAt}\n{player}";
    }

    // 選択されたままだと、会話を送るキーでもう一度ボタンが押される
    private static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void PauseDialogInputs()
    {
        foreach (DialogInput input in dialogInputs)
        {
            if (input == null || !input.enabled) continue;
            input.enabled = false;
            pausedInputs.Add(input);
        }
    }

    private void ResumeDialogInputs()
    {
        foreach (DialogInput input in pausedInputs)
        {
            if (input != null) input.enabled = true;
        }

        pausedInputs.Clear();
    }
}
