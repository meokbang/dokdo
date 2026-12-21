using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class StorageBookInteraction : MonoBehaviour
{
    [SerializeField, Range(0, 3)] int shelfSlot;
    [SerializeField] DialogueDatabase bookDatabase;
    [Tooltip("상호작용 범위와 분리하여 표시하는 반짝임입니다.")]
    [SerializeField] SpriteRenderer sparkleVisual;
    DialogueSystem dialogue;
    Move reader;
    bool takeSelected;
    int readingBook;
    bool lastAvailability;

    void OnEnable()
    {
        StorageBookState.Changed += Refresh;
        Refresh();
    }

    void Update()
    {
        if (lastAvailability != StorageBookState.BooksAvailable) Refresh();
    }

    void Refresh()
    {
        bool available = StorageBookState.BooksAvailable;
        lastAvailability = available;
        GetComponent<SpriteRenderer>().enabled = available && sparkleVisual == null;
        if (sparkleVisual != null) sparkleVisual.gameObject.SetActive(available);
        GetComponent<BoxCollider2D>().enabled = available;
    }

    public bool TryRead(Move player)
    {
        if (player == null || player.InputBlocked || !StorageBookState.BooksAvailable || bookDatabase == null) return false;
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return false;
        Unsubscribe();
        dialogue = next;
        reader = player;
        takeSelected = false;
        readingBook = StorageBookState.BookAt(shelfSlot);
        dialogue.ChoiceSelected += ChoiceSelected;
        dialogue.DialogueCompleted += Completed;
        if (dialogue.TryStart(gameObject, player, bookDatabase, "storage_book_" + readingBook)) return true;
        Unsubscribe();
        return false;
    }

    void ChoiceSelected(GameObject target, int index)
    {
        if (target == gameObject) takeSelected = index == 0;
    }

    void Completed(GameObject target)
    {
        if (target != gameObject) return;
        var next = dialogue;
        Unsubscribe();
        if (!takeSelected || !StorageBookState.Take(readingBook)) return;
        if (readingBook == 0)
            next.ShowConversation("플레이어", new[] { "빨리 돌아가자" }, null, isPlayerLine: true, speakerPlayer: reader);
    }

    void Unsubscribe()
    {
        if (dialogue == null) return;
        dialogue.ChoiceSelected -= ChoiceSelected;
        dialogue.DialogueCompleted -= Completed;
        dialogue = null;
    }

    void OnDisable()
    {
        StorageBookState.Changed -= Refresh;
        Unsubscribe();
    }
}