using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — CONCRETE STRATEGY
//  Hard cards first, then Medium, then Easy. Within the same difficulty,
//  the card you get wrong most often comes first.
// ============================================================================
public class HardestFirstStrategy : IStudyOrderStrategy
{
    public string Name => "Hardest first";
    public string Description => "Hard → Medium → Easy; lowest accuracy first within each level.";

    public IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards) =>
        cards.OrderByDescending(c => c.Difficulty)   // Hard (2) before Easy (0)
             .ThenBy(c => c.AccuracyRate)
             .ThenBy(c => c.CreatedAt)
             .ToList();
}
