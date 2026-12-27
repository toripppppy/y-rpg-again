using UnityEngine;

/// <summary>
/// Unity adapter that turns an interaction into item collection.
/// </summary>
public class WorldItem : MonoBehaviour
{
    [SerializeField] private ItemCollectionService itemCollectionService;

    [Header("アイテムのID")]
    [SerializeField] private int itemId;

    private SpriteRenderer spriteRenderer;
    private MessageTrigger messageTrigger;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        messageTrigger = GetComponent<MessageTrigger>();
        itemCollectionService.Restored += HideIfCollected;
    }

    private void OnDestroy()
    {
        itemCollectionService.Restored -= HideIfCollected;
    }

    private void Start()
    {
        HideIfCollected();
    }

    // 取得済みのまま表示すると、もう一度拾えて物語が前のターンに戻ってしまう
    private void HideIfCollected()
    {
        if (itemCollectionService.HasCollected(itemId))
            Disable();
    }

    public void CollectItem()
    {
        itemCollectionService.CollectItem(itemId);
        Disable();
    }

    public void Disable()
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        if (messageTrigger != null)
            messageTrigger.SetInteractable(false);
    }
}
