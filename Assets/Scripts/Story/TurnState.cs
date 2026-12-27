using System;
using UnityEngine;

/// <summary>
/// あるターンの範囲で、オブジェクトがどうなっているべきか。
/// </summary>
[Serializable]
public sealed class TurnState
{
    public enum Reaction
    {
        KeepCurrent,
        OnClick,
        OnTouch
    }

    [Tooltip("この状態になる最初のターン")]
    public int firstTurn = 1;

    [Tooltip("この状態でいる最後のターン。0なら、以降ずっと")]
    public int lastTurn;

    public bool visible = true;

    [Tooltip("位置を決めるか。決めなければ、いまの位置のまま")]
    public bool setsPosition;
    public Vector2 position;

    [Tooltip("空なら、いまの見た目のまま")]
    public Sprite sprite;

    [Tooltip("話しかけたときに反応するか、触れただけで反応するか")]
    public Reaction reaction;

    public bool Includes(int turn)
    {
        return firstTurn <= turn && (lastTurn == 0 || turn <= lastTurn);
    }
}
