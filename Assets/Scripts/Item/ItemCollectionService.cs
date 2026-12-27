using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unity composition and presentation adapter for the item collection use cases.
/// Domain state is held by ItemCollection. 取得状況はセーブデータの一部として保存する。
/// </summary>
public class ItemCollectionService : MonoBehaviour
{
    [SerializeField] private ItemDictionary itemDictionary;

    private ItemCollection itemCollection = new ItemCollection();

    /// <summary>セーブデータから取得状況を復元したときに発生する。</summary>
    public event Action Restored;

    public IReadOnlyCollection<int> CollectedItemIds => itemCollection.CollectedItemIds;

    public void Restore(IEnumerable<int> itemIds)
    {
        itemCollection = ItemCollection.Restore(itemIds);
        Restored?.Invoke();
    }

    public bool CollectItem(int itemId)
    {
        if (!itemDictionary.TryGetItem(itemId, out Item item))
        {
            Debug.LogError($"Item ID {itemId} is not defined.", this);
            return false;
        }

        return itemCollection.Collect(item);
    }

    public bool HasCollected(int itemId)
    {
        return itemCollection.Contains(itemId);
    }

    public int ItemCount
    {
        get { return itemDictionary.Count; }
    }

    public Item GetItem(int id)
    {
        itemDictionary.TryGetItem(id, out Item item);
        return item;
    }

}
