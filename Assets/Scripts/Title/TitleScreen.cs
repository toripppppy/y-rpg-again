using Fungus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面。続きから始めるか最初から始めるかを選び、ゲーム本編へ移る。
/// </summary>
public sealed class TitleScreen : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private TMP_Text savedDataText;
    [SerializeField] private GameObject overwriteNote;
    [SerializeField] private AudioClip startSound;

    private void Awake()
    {
        SaveSlots slots = GameSaveService.Slots;
        continueButton.interactable = slots.TryLoadLatest(out GameSaveData latest, out string problem);
        savedDataText.text = latest != null ? SaveSummary.Describe(latest) : problem;
        overwriteNote.SetActive(slots.Auto.Exists);

        continueButton.onClick.AddListener(() => Begin(latest));
        newGameButton.onClick.AddListener(() => Begin(null));
    }

    private void Begin(GameSaveData data)
    {
        // シーンが切り替わるまでの間に、もう一度押されないようにする
        continueButton.interactable = false;
        newGameButton.interactable = false;

        // FungusManagerはシーンをまたいで残るので、切り替わっても音が途切れない
        FungusManager.Instance.MusicManager.PlaySound(startSound, 1f);
        GameSaveService.BeginGame(data);
    }
}
