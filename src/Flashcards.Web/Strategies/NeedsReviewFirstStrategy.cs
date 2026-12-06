using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — CONCRETE STRATEGY
//  Focuses on weak spots:
//    1. cards you've never studied
//    2. then the lowest accuracy
//    3. then the ones you haven't seen for the longest time
// ============================================================================
public class NeedsReviewFirstStrategy : IStudyOrderStrategy
{
    public string Name => "Needs review first";
    public string Description => "New cards first, then your weakest cards, then the ones you haven't seen in a while.";

    public IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards) =>
        cards.OrderBy(c => c.TimesReviewed > 0)                    // false (never studied) sorts first
             .ThenBy(c => c.AccuracyRate)
             .ThenBy(c => c.LastReviewedAt ?? DateTime.MinValue)    // longest ago first
             .ToList();
}
