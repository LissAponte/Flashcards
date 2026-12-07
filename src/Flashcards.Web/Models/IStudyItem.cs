namespace Flashcards.Web.Models;

// ============================================================================
//  COMPOSITE PATTERN — COMPONENT INTERFACE
//
//  Real-world analogy: folders and files on your computer. A folder can hold
//  files AND other folders, and you can ask any of them "how big are you?"
//  A file answers with its own size; a folder adds up the sizes of
//  everything inside it.
//
//  Here a Deck is the "file" (Leaf) and a DeckFolder is the "folder"
//  (Composite). Both implement this interface, so the Study page, the
//  library tree and the stats can treat a single deck and a whole folder
//  tree exactly the same way.
// ============================================================================
public interface IStudyItem
{
    Guid Id { get; }
    string Name { get; }
    string Color { get; }

    /// <summary>True for folders. Used only to choose an icon and a link.</summary>
    bool IsFolder { get; }

    /// <summary>What's directly inside this item. Always empty for a deck.</summary>
    IReadOnlyList<IStudyItem> Children { get; }

    /// <summary>Every card in this item, including inside nested folders.</summary>
    IEnumerable<Flashcard> GetAllCards();

    /// <summary>How many decks this item contains (a deck counts itself as 1).</summary>
    int DeckCount { get; }

    int TotalCards { get; }

    /// <summary>Average accuracy of every reviewed card inside this item.</summary>
    double Accuracy { get; }
}
