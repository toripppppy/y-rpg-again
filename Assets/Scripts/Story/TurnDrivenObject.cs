using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ターンで変わるオブジェクト。何ターンからどうなるかの一覧を、ターン1から持つ。
/// StateとMessageは互いに影響しない。使わない種類は、シーンに置かれたときの値のままになる。
/// 会話中の一時的な動きはFlowchartが演出し、終わるまでに元に戻す。
/// </summary>
public sealed class TurnDrivenObject : MonoBehaviour
{
    [SerializeField] private List<TurnChange> changes = new List<TurnChange>();

    // すでに反映した変化。同じ変化の間は反映し直さず、Flowchartの演出を壊さない
    [NonSerialized] private TurnChange appliedState;
    [NonSerialized] private TurnChange appliedMessage;

    public IReadOnlyList<TurnChange> Changes => changes;

    public void Apply(int turn)
    {
        TurnChange state = FindCurrent(TurnChange.Type.State, turn);
        if (state != null && state != appliedState) ApplyState(state);
        appliedState = state;

        TurnChange message = FindCurrent(TurnChange.Type.Message, turn);
        if (message != null && message != appliedMessage) GetComponent<MessageTrigger>().message = message.message;
        appliedMessage = message;
    }

    private TurnChange FindCurrent(TurnChange.Type type, int turn)
    {
        TurnChange current = null;
        foreach (TurnChange change in changes)
        {
            if (change.type != type || change.firstTurn > turn) continue;
            if (current == null || change.firstTurn >= current.firstTurn) current = change;
        }

        return current;
    }

    private void ApplyState(TurnChange state)
    {
        if (state.active)
        {
            transform.localPosition = new Vector3(state.position.x, state.position.y, transform.localPosition.z);
            if (state.sprite != null) GetComponent<SpriteRenderer>().sprite = state.sprite;

            var messageTrigger = GetComponent<MessageTrigger>();
            if (messageTrigger != null) messageTrigger.SetFireOnCollision(state.fireOnCollision);
        }

        gameObject.SetActive(state.active);
    }
}
