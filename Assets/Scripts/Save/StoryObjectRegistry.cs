using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物語で変化するオブジェクトの登録簿。セーブデータのIDとシーン上の実物を対応させる。
/// Flowchartで新しいオブジェクトの表示、位置、見た目を変えるときは、ここに登録する
/// （登録漏れはGameSceneTestsが検出する）。
/// </summary>
public sealed class StoryObjectRegistry : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        [Tooltip("セーブデータに書くID。一度決めたら変えない")]
        public string id;
        public GameObject target;

        [Tooltip("Flowchartがこのオブジェクトに設定するスプライト")]
        public List<Sprite> sprites = new List<Sprite>();
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    public List<StoryObjectSaveData> Capture()
    {
        var result = new List<StoryObjectSaveData>();
        foreach (Entry entry in entries)
        {
            Vector3 position = entry.target.transform.position;
            var data = new StoryObjectSaveData
            {
                id = entry.id,
                active = entry.target.activeSelf,
                x = position.x,
                y = position.y
            };

            var renderer = entry.target.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                data.alpha = renderer.color.a;
                // 登録外のスプライトは、シーンの初期状態かアニメーションの途中なので保存しない
                if (renderer.sprite != null && entry.sprites.Contains(renderer.sprite))
                    data.sprite = renderer.sprite.name;
            }

            var trigger = entry.target.GetComponentInChildren<MessageTrigger>(true);
            if (trigger != null) data.fireOnCollision = trigger.fireOnCollision;

            result.Add(data);
        }

        return result;
    }

    public void Restore(IEnumerable<StoryObjectSaveData> storyObjects)
    {
        foreach (StoryObjectSaveData data in storyObjects)
        {
            Entry entry = entries.Find(e => e.id == data.id);
            if (entry == null)
            {
                Debug.LogWarning($"セーブデータの '{data.id}' は登録簿にないため、復元しません", this);
                continue;
            }

            Transform target = entry.target.transform;
            target.position = new Vector3(data.x, data.y, target.position.z);

            var renderer = entry.target.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                Color color = renderer.color;
                color.a = data.alpha;
                renderer.color = color;

                Sprite sprite = entry.sprites.Find(s => s.name == data.sprite);
                if (sprite != null) renderer.sprite = sprite;
            }

            var trigger = entry.target.GetComponentInChildren<MessageTrigger>(true);
            if (trigger != null) trigger.fireOnCollision = data.fireOnCollision;

            entry.target.SetActive(data.active);
        }
    }
}
