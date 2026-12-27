using UnityEngine;

/// <summary>
/// ターンの変化を、シーン内のすべてのTurnDrivenObjectに伝える。
/// 非表示のオブジェクトは自分で通知を受け取れないため、まとめて受け取る。
/// </summary>
public sealed class TurnDrivenObjectUpdater : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private TurnDrivenObject[] targets;

    private void Awake()
    {
        targets = FindObjectsOfType<TurnDrivenObject>(true);
        gameManager.onTurnUpdate.AddListener(UpdateObjects);
    }

    private void OnDestroy()
    {
        gameManager.onTurnUpdate.RemoveListener(UpdateObjects);
    }

    private void UpdateObjects()
    {
        int turn = gameManager.GetCurrentTurn();
        foreach (TurnDrivenObject target in targets) target.Apply(turn);
    }
}
