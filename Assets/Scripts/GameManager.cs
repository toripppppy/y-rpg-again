using System.Collections;
using Fungus;
using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    private const string FirstBlock = "GameStart";

    [SerializeField] private Flowchart flowchart;
    [SerializeField] private GameSaveService gameSave;
    [SerializeField] private StartMenu startMenu;

    // 0は、物語がまだ始まっていないことを表す
    private int turn;

    public UnityEvent onTurnUpdate = new UnityEvent();

    private IEnumerator Start()
    {
        // Flowchartのコマンドや各部品がStartで準備を終えるのを待つ
        yield return null;
        if (gameSave.RestorePending()) yield break;

        yield return startMenu.WaitForChoice();
        if (startMenu.Chosen != null)
        {
            gameSave.Restore(startMenu.Chosen);
            yield break;
        }

        flowchart.ExecuteBlock(FirstBlock);
    }

    public int GetCurrentTurn()
    {
        return turn;
    }

    public void SendFungusMessage(string message)
    {
        print("send " + message);
        flowchart.SendFungusMessage(message);
    }

    /// <summary>
    /// ターンを変える唯一の入口。ターンの正本はGameManagerで、
    /// Flowchartの変数は、ブロック内の分岐で使うための写し。
    /// </summary>
    public void ChangeTurn(int newTurn)
    {
        turn = newTurn;
        flowchart.SetIntegerVariable("turn", newTurn);
        onTurnUpdate.Invoke();
    }
}
