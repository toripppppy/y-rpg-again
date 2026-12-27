using System;
using Fungus;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 手動セーブとロードの窓口。イベント中かどうかを見張り、保存すべき状態を選んでファイルに書く。
/// </summary>
public sealed class GameSaveService : MonoBehaviour
{
    private const float FadeInSeconds = 0.5f;

    // シーンを読み込み直した後に復元するデータ。シーンをまたぐためstaticで持つ
    private static GameSaveData pendingData;
    private static float pendingVolume;
    private static SaveFileRepository repository;

    [SerializeField] private GameStateService gameState;
    [SerializeField] private Flowchart flowchart;
    [SerializeField] private Flowchart battleFlowchart;
    [SerializeField] private SettingMenu settingMenu;

    [Header("表示中はイベント中とみなすもの")]
    [SerializeField] private GameObject battleCanvas;
    [SerializeField] private GameObject epilogueCanvas;

    private readonly SaveCheckpoint checkpoint = new SaveCheckpoint();

    /// <summary>保存先。テストでは、実際のセーブデータに触れないよう差し替える。</summary>
    public static SaveFileRepository Repository
    {
        get => repository ??= new SaveFileRepository(SaveFileRepository.DefaultPath);
        set => repository = value;
    }

    private void OnEnable()
    {
        InteractionTrigger.EventStarting += HoldStateBeforeEvent;
        EnemyController.EventStarting += HoldStateBeforeEvent;
    }

    private void OnDisable()
    {
        InteractionTrigger.EventStarting -= HoldStateBeforeEvent;
        EnemyController.EventStarting -= HoldStateBeforeEvent;
    }

    private void LateUpdate()
    {
        checkpoint.Observe(IsEventRunning());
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
    /// 保存できたらtrueを返す。できなければ、messageに理由を入れる。
    /// </summary>
    public bool TrySave(out string message)
    {
        GameSaveData data = checkpoint.Resolve(gameState.Capture);
        if (data == null || data.FindProblem() != null)
        {
            message = "今はセーブできません";
            return false;
        }

        try
        {
            Repository.Save(data);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("セーブに失敗しました: " + exception, this);
            message = "セーブに失敗しました";
            return false;
        }

        message = checkpoint.InEvent ? "セーブしました（いまの出来事が始まる前に戻ります）" : "セーブしました";
        return true;
    }

    /// <summary>
    /// 読み込めたら、シーンを最初の状態に戻してから復元する。できなければ、messageに理由を入れる。
    /// </summary>
    public bool TryLoad(out string message)
    {
        if (!Repository.TryLoad(out GameSaveData data, out message)) return false;

        pendingData = data;
        pendingVolume = settingMenu.volumeSlider.value;

        // FungusManagerはシーンをまたいで残る。動いている演出を止め、復元が済むまで画面を隠す
        LeanTween.cancelAll();
        CameraManager cameraManager = FungusManager.Instance.CameraManager;
        cameraManager.ScreenFadeTexture = CameraManager.CreateColorTexture(Color.black, 32, 32);
        cameraManager.Fade(1f, 0f, null);
        FungusManager.Instance.MusicManager.StopAmbiance();

        SceneManager.LoadScene(gameObject.scene.name);
        return true;
    }

    /// <summary>
    /// ロードによる読み込み直しなら、状態を復元してtrueを返す。
    /// 全部品のStartが済んでから呼ぶ。
    /// </summary>
    public bool RestorePending()
    {
        if (pendingData == null) return false;

        GameSaveData data = pendingData;
        pendingData = null;
        gameState.Restore(data);

        // 音量は設定なので、ロードする前のものを引き継ぐ
        settingMenu.volumeSlider.value = pendingVolume;
        settingMenu.OnVolumeChanged();

        FungusManager.Instance.CameraManager.Fade(0f, FadeInSeconds, null);
        return true;
    }
}
