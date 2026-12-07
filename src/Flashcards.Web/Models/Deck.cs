namespace Flashcards.Web.Models;

// ============================================================================
//  COMPOSITE PATTERN — LEAF
//  A deck holds cards, never other decks or folders, so it is the end of a
//  branch. It answers every IStudyItem question using only its own cards.
// ============================================================================
public class Deck : IStudyItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Color { get; set; } = "#5E4690";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>The folder this deck is in (null = top level).</summary>
    public Guid? FolderId { get; set; }

    // Typed as the abstract Product: a deck doesn't care which kinds of cards it holds.
    public List<Flashcard> Cards { get; set; } = new();

    // ---- IStudyItem (Leaf behavior) -------------------------------------

    public bool IsFolder => false;

    // A leaf has no children.
    public IReadOnlyList<IStudyItem> Children => Array.Empty<IStudyItem>();

    public IEnumerable<Flashcard> GetAllCards() => Cards;

    public int DeckCount => 1;

    public int TotalCards => Cards.Count;

    public double Accuracy => StudyStats.AverageAccuracy(Cards);
}

/// <summary>Shared math used by both Deck and DeckFolder.</summary>
public static class StudyStats
{
    /// <summary>Average accuracy of cards that have been reviewed at least once (0 if none).</summary>
    public static double AverageAccuracy(IEnumerable<Flashcard> cards)
    {
        var reviewed = cards.Where(c => c.TimesReviewed > 0).ToList();
        return reviewed.Count == 0 ? 0 : Math.Round(reviewed.Average(c => c.AccuracyRate), 1);
    }
}
