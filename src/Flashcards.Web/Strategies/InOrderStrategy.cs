using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — CONCRETE STRATEGY
//  The order the cards were added to the deck (oldest first).
// ============================================================================
public class InOrderStrategy : IStudyOrderStrategy
{
    public string Name => "In order";
    public string Description => "The order the cards were added, oldest first.";

    public IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards) =>
        cards.OrderBy(c => c.CreatedAt).ToList();
}
