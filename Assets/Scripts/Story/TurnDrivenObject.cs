using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ターンごとの状態の一覧を持つオブジェクト。
/// ターンが変わると、該当する状態に揃う。該当がなければ何も変えない。
/// 会話中の一時的な動きはFlowchartが演出し、出来事の結果はここに書く。
/// </summary>
public sealed class TurnDrivenObject : MonoBehaviour
{
    [SerializeField] private List<TurnState> states = new List<TurnState>();

    public IReadOnlyList<TurnState> States => states;

    public void Apply(int turn)
    {
        TurnState state = states.Find(s => s.Includes(turn));
        if (state == null) return;

        if (state.setsPosition)
        {
            transform.localPosition =
                new Vector3(state.position.x, state.position.y, transform.localPosition.z);
        }

        if (state.sprite != null) GetComponent<SpriteRenderer>().sprite = state.sprite;

        if (state.reaction != TurnState.Reaction.KeepCurrent)
        {
            GetComponent<MessageTrigger>()
                .SetFireOnCollision(state.reaction == TurnState.Reaction.OnTouch);
        }

        gameObject.SetActive(state.visible);
    }
}
