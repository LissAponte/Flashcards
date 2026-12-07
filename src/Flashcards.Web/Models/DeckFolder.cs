namespace Flashcards.Web.Models;

// ============================================================================
//  COMPOSITE PATTERN — COMPOSITE
//  A folder holds child IStudyItems: decks (leaves) and other folders
//  (composites), nested as deep as you like. It answers every IStudyItem
//  question by asking its children and combining their answers, so the
//  work flows down the tree recursively.
// ============================================================================
public class DeckFolder : IStudyItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#8B78B5";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>The folder this one is inside (null = top level).</summary>
    public Guid? ParentId { get; set; }

    // ---- Child management (only composites have this) -------------------

    // Built in memory from FolderId/ParentId when the library is loaded;
    // not saved to folders.json.
    private readonly List<IStudyItem> _children = new();

    public void Add(IStudyItem item) => _children.Add(item);

    public bool Remove(IStudyItem item) => _children.Remove(item);

    // ---- IStudyItem (Composite behavior: delegate to children) ----------

    public bool IsFolder => true;

    public IReadOnlyList<IStudyItem> Children => _children;

    // Recursion: each child returns its own cards; sub-folders do the same for theirs.
    public IEnumerable<Flashcard> GetAllCards() => _children.SelectMany(c => c.GetAllCards());

    public int DeckCount => _children.Sum(c => c.DeckCount);

    public int TotalCards => _children.Sum(c => c.TotalCards);

    // Computed from ALL cards rather than averaging the children's accuracies,
    // so a 50-card deck counts more than a 2-card deck.
    public double Accuracy => StudyStats.AverageAccuracy(GetAllCards());
}
