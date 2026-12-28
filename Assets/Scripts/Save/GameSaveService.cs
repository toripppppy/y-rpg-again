using System;
using Fungus;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// セーブとロードの窓口。イベント中かどうかを見張り、保存すべき状態を選んでファイルに書く。
/// </summary>
public sealed class GameSaveService : MonoBehaviour
{
    private const string GameScene = "Game";
    private const float FadeInSeconds = 0.5f;

    // シーンを読み込み直した後に復元するデータ。シーンをまたぐためstaticで持つ
    private static GameSaveData pendingData;
    private static float? pendingVolume;
    private static SaveSlots slots;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameStateService gameState;
    [SerializeField] private Flowchart flowchart;
    [SerializeField] private Flowchart battleFlowchart;
    [SerializeField] private SettingMenu settingMenu;

    [Header("表示中はイベント中とみなすもの")]
    [SerializeField] private GameObject battleCanvas;
    [SerializeField] private GameObject epilogueCanvas;

    private readonly SaveCheckpoint checkpoint = new SaveCheckpoint();
    private readonly AutoSaveTrigger autoSave = new AutoSaveTrigger();

    /// <summary>オートセーブをしたときに発生する。書き込めたらtrueを渡す。</summary>
    public event Action<bool> AutoSaved;

    /// <summary>保存先。テストでは、実際のセーブデータに触れないよう差し替える。</summary>
    public static SaveSlots Slots
    {
        get => slots ??= SaveSlots.Default;
        set => slots = value;
    }

    private void OnEnable()
    {
        gameManager.onTurnUpdate.AddListener(autoSave.TurnChanged);
        InteractionTrigger.EventStarting += HoldStateBeforeEvent;
        EnemyController.EventStarting += HoldStateBeforeEvent;
    }

    private void OnDisable()
    {
        gameManager.onTurnUpdate.RemoveListener(autoSave.TurnChanged);
        InteractionTrigger.EventStarting -= HoldStateBeforeEvent;
        EnemyController.EventStarting -= HoldStateBeforeEvent;
    }

    private void LateUpdate()
    {
        checkpoint.Observe(IsEventRunning());
        if (autoSave.TakeDue(checkpoint.InEvent))
            AutoSaved?.Invoke(TryWrite(Slots.Auto, gameState.Capture()));
    }

    private void HoldStateBeforeEvent()
    {
        checkpoint.BeginEvent(gameState.Capture);
    }

    // 選択肢の表示中と戦闘中は、実行中のブロックがないことがある
    private bool IsEventRunning()
    {
        MenuDialog menu = MenuDialog.ActiveMenuDialog;
        return flowchart.GetExecutingBlocks().Count > 0
            || battleFlowchart.GetExecutingBlocks().Count > 0
            || (menu != null && menu.IsActive() && menu.DisplayedOptionsCount > 0)
            || battleCanvas.activeInHierarchy
            || epilogueCanvas.activeInHierarchy;
    }

    /// <summary>
    /// 手動セーブをする。保存できたらtrueを返す。できなければ、messageに理由を入れる。
    /// </summary>
    public bool TrySave(out string message)
    {
        GameSaveData data = checkpoint.Resolve(gameState.Capture);
        if (data == null || data.FindProblem() != null)
        {
            message = "今はセーブできません";
            return false;
        }

        if (!TryWrite(Slots.Manual, data))
        {
            message = "セーブに失敗しました";
            return false;
        }

        message = checkpoint.InEvent ? "セーブしました（いまの出来事が始まる前に戻ります）" : "セーブしました";
        return true;
    }

    private bool TryWrite(SaveFileRepository destination, GameSaveData data)
    {
        try
        {
            data.MarkSaved(DateTime.Now);
            destination.Save(data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("セーブに失敗しました: " + exception, this);
            return false;
        }
    }

    /// <summary>
    /// タイトル画面からゲーム本編へ移る。dataがnullなら最初から始める。
    /// </summary>
    public static void BeginGame(GameSaveData data)
    {
        pendingData = data;
        pendingVolume = null;
        // 本編のシーンは、準備が済むまで戦闘画面などが見えてしまう
        HideScreen();
        SceneManager.LoadScene(GameScene);
    }

    /// <summary>
    /// 読み込めたら、シーンを最初の状態に戻してから復元する。できなければ、messageに理由を入れる。
    /// </summary>
    public bool TryLoad(SaveFileRepository source, out string message)
    {
        if (!source.TryLoad(out GameSaveData data, out message)) return false;

        pendingData = data;
        pendingVolume = settingMenu.volumeSlider.value;

        // FungusManagerはシーンをまたいで残る。動いている演出を止め、復元が済むまで画面を隠す
        LeanTween.cancelAll();
        HideScreen();
        FungusManager.Instance.MusicManager.StopAmbiance();

        SceneManager.LoadScene(gameObject.scene.name);
        return true;
    }

    /// <summary>
    /// 続きから始める場合やロードした場合は、状態を復元してtrueを返す。
    /// 全部品のStartが済んでから呼ぶ。
    /// </summary>
    public bool RestorePending()
    {
        if (pendingData == null) return false;

        GameSaveData data = pendingData;
        pendingData = null;
        HideScreen();
        gameState.Restore(data);
        // 復元でターンの通知が届くが、進んだわけではない
        autoSave.Cancel();
        FungusManager.Instance.CameraManager.Fade(0f, FadeInSeconds, null);

        // 音量は設定なので、ロードする前のものを引き継ぐ
        if (pendingVolume.HasValue)
        {
            settingMenu.volumeSlider.value = pendingVolume.Value;
            settingMenu.OnVolumeChanged();
        }
        return true;
    }

    /// <summary>
    /// シーンを切り替える前に隠した画面を、すぐに見せる。
    /// </summary>
    public void ShowScreen()
    {
        FungusManager.Instance.CameraManager.Fade(0f, 0f, null);
    }

    private static void HideScreen()
    {
        CameraManager cameraManager = FungusManager.Instance.CameraManager;
        cameraManager.ScreenFadeTexture = CameraManager.CreateColorTexture(Color.black, 32, 32);
        cameraManager.Fade(1f, 0f, null);
    }
}
