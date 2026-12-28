using System.Collections.Generic;
using Fungus;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 手動セーブと、手動・オートそれぞれのロードのメニュー。開いている間はゲームを止める。
/// </summary>
// クリックが会話や攻撃に伝わる前に判定するため、ほかのUpdateより先に動かす
[DefaultExecutionOrder(-100)]
public sealed class ManualSaveMenu : MonoBehaviour
{
    [SerializeField] private GameSaveService gameSave;
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button manualLoadButton;
    [SerializeField] private TMP_Text manualDataText;
    [SerializeField] private Button autoLoadButton;
    [SerializeField] private TMP_Text autoDataText;
    [SerializeField] private TMP_Text resultText;

    private readonly List<DialogInput> pausedInputs = new List<DialogInput>();
    private DialogInput[] dialogInputs;
    private float timeScaleBeforeOpen = 1f;
    private Camera openButtonCamera;

    /// <summary>
    /// クリックがこのメニューへの操作かどうか。trueの間、ゲーム側はクリックを無視する。
    /// </summary>
    public static bool CapturesClick { get; private set; }

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        saveButton.onClick.AddListener(Save);
        manualLoadButton.onClick.AddListener(() => Load(GameSaveService.Slots.Manual));
        autoLoadButton.onClick.AddListener(() => Load(GameSaveService.Slots.Auto));
        closeButton.onClick.AddListener(Close);
        panel.SetActive(false);
    }

    private void Start()
    {
        dialogInputs = FindObjectsOfType<DialogInput>(true);
        // 開くボタンは、アイテムボタンと同じCanvasにある
        openButtonCamera = openButton.GetComponentInParent<Canvas>().worldCamera;
    }

    private void Update()
    {
        CapturesClick = panel.activeSelf || RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)openButton.transform, Input.mousePosition, openButtonCamera);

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
        if (panel.activeSelf) return;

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

    private void Load(SaveFileRepository source)
    {
        // 成功するとシーンごと読み込み直され、このメニューも閉じる
        if (!gameSave.TryLoad(source, out string message)) resultText.text = message;
        ClearSelection();
    }

    private void ShowSavedData()
    {
        ShowSlot(GameSaveService.Slots.Manual, manualDataText, manualLoadButton);
        ShowSlot(GameSaveService.Slots.Auto, autoDataText, autoLoadButton);
    }

    private static void ShowSlot(SaveFileRepository slot, TMP_Text text, Button loadButton)
    {
        bool canLoad = slot.TryLoad(out GameSaveData data, out string problem);
        loadButton.interactable = canLoad;
        text.text = canLoad ? SaveSummary.Describe(data) : problem;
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
