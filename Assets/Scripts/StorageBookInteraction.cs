using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class StorageBookInteraction : MonoBehaviour
{
    [SerializeField, Range(0, 3)] int shelfSlot;
    [SerializeField] DialogueDatabase bookDatabase;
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
        GetComponent<SpriteRenderer>().enabled = available;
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
            next.ShowConversation("", new[] { "밖에서 시끄러운 소리가 들린다", "촌장님이 화내는 목소리가 들린다" }, null, speakerPlayer: reader);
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