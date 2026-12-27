using System;
using UnityEngine;

/// <summary>
/// 「このターンから、こうなる」という変化1つ分。同じ種類の次の変化まで続く。
/// </summary>
[Serializable]
public sealed class TurnChange
{
    public enum Type
    {
        /// <summary>表示、位置、見た目、触れただけで反応するか</summary>
        State,

        /// <summary>話しかけたときにFlowchartへ送るメッセージ</summary>
        Message
    }

    public Type type;

    [Tooltip("この変化が始まるターン。同じ種類の次の変化まで続く")]
    public int firstTurn = 1;

    [Tooltip("表示するか")]
    public bool active = true;
    public Vector2 position;

    [Tooltip("アニメーションが絵を決めるキャラでは空にする")]
    public Sprite sprite;

    [Tooltip("当たり判定内に入っただけで反応するか（MessageTriggerと同じ意味）")]
    public bool fireOnCollision;

    [Tooltip("Flowchartへ送るメッセージ。空なら反応しない")]
    public string message = "";
}
