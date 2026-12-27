using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 倒すかどうかや呼び出すかどうかがプレイヤー次第の敵。
/// ターンからは決まらないため、いるかどうかをセーブデータに残す。
/// ターンで決まる敵やキャラは、TurnDrivenObjectを使う。
/// </summary>
public sealed class OptionalEnemyRegistry : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        [Tooltip("セーブデータに書くID。一度決めたら変えない")]
        public string id;
        public GameObject target;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    public List<OptionalEnemySaveData> Capture()
    {
        return entries.ConvertAll(e => new OptionalEnemySaveData { id = e.id, present = e.target.activeSelf });
    }

    public void Restore(IEnumerable<OptionalEnemySaveData> enemies)
    {
        foreach (OptionalEnemySaveData data in enemies)
        {
            Entry entry = entries.Find(e => e.id == data.id);
            if (entry == null) Debug.LogWarning($"セーブデータの敵 '{data.id}' は登録されていないため、復元しません", this);
            else entry.target.SetActive(data.present);
        }
    }
}
