using System;
using Fungus;
using UnityEngine;

/// <summary>
/// 各所に分かれている進行状況を1つのGameSaveDataに集め、また各所へ戻す。
/// 何をどこから集めるかを知っているのは、このクラスだけにする。
/// </summary>
public sealed class GameStateService : MonoBehaviour
{
    // Flowchartが鳴らすBGMの置き場所。セーブデータには名前だけを書く
    private static readonly string[] MusicFolders = { "BGM", "SE" };

    [SerializeField] private GameManager gameManager;
    [SerializeField] private Flowchart flowchart;
    [SerializeField] private OptionalEnemyRegistry optionalEnemies;
    [SerializeField] private ItemCollectionService items;

    [Header("プレイヤー")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerProfileService playerProfile;
    [SerializeField] private XPBar xpBar;

    [Header("復元時に待機中の状態へ揃えるもの")]
    [SerializeField] private CameraController cameraController;
    [SerializeField] private SayDialog talkSayDialog;
    [SerializeField] private GameObject mainUICanvas;
    [SerializeField] private GameObject eventCanvas;
    [SerializeField] private GameObject battleCanvas;

    public GameSaveData Capture()
    {
        PlayerProfile profile = playerProfile.Profile;
        Vector3 position = player.transform.position;
        var data = new GameSaveData
        {
            savedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm"),
            turn = gameManager.GetCurrentTurn(),
            player = new PlayerSaveData { x = position.x, y = position.y },
            music = CaptureMusic(),
            optionalEnemies = optionalEnemies.Capture()
        };

        if (profile != null)
        {
            data.player.name = profile.Name.Value;
            data.player.level = profile.Level.Value;
            data.player.xp = profile.Xp.Value;
        }

        data.collectedItemIds.AddRange(items.CollectedItemIds);
        data.collectedItemIds.Sort();
        return data;
    }

    /// <summary>
    /// 読み込み直した直後のシーンに状態を戻す。途中の状態で当たり判定が反応しないよう、
    /// 1フレームの中で終える。
    /// </summary>
    public void Restore(GameSaveData data)
    {
        // MessageTriggerは有効になるときに名前でプレイヤーを探すため、先に有効にする
        player.gameObject.SetActive(true);
        mainUICanvas.SetActive(true);
        eventCanvas.SetActive(true);
        battleCanvas.SetActive(false);

        items.Restore(data.collectedItemIds);
        optionalEnemies.Restore(data.optionalEnemies);

        playerProfile.Restore(data.player.name, data.player.level, data.player.xp);
        flowchart.SetStringVariable("player_name", data.player.name);
        if (playerProfile.Profile != null) xpBar.UpdateProgress(data.player.level, data.player.xp);

        // 物語のキャラ、会話の相手、ミッションの表示は、ターンの通知を受けて揃う
        gameManager.ChangeTurn(data.turn);

        Transform playerTransform = player.transform;
        playerTransform.position = new Vector3(data.player.x, data.player.y, playerTransform.position.z);
        cameraController.StopScroll();
        cameraController.FollowObject(player.gameObject);
        SayDialog.ActiveSayDialog = talkSayDialog;
        player.EnableCanMove();

        RestoreMusic(data.music);
    }

    private static MusicSaveData CaptureMusic()
    {
        MusicManager musicManager = FungusManager.Instance.MusicManager;
        return musicManager.RequestedMusic == null
            ? new MusicSaveData()
            : new MusicSaveData { clip = musicManager.RequestedMusic.name, loop = musicManager.RequestedLoop };
    }

    private void RestoreMusic(MusicSaveData music)
    {
        MusicManager musicManager = FungusManager.Instance.MusicManager;
        musicManager.StopMusic();
        if (string.IsNullOrEmpty(music.clip)) return;

        AudioClip clip = FindMusic(music.clip);
        if (clip == null) Debug.LogWarning($"BGM '{music.clip}' が見つからないため、鳴らしません", this);
        else musicManager.PlayMusic(clip, music.loop, 0f, 0f);
    }

    public static AudioClip FindMusic(string clipName)
    {
        foreach (string folder in MusicFolders)
        {
            var clip = Resources.Load<AudioClip>($"{folder}/{clipName}");
            if (clip != null) return clip;
        }

        return null;
    }
}
