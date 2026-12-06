using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — STRATEGY INTERFACE
//
//  Real-world analogy: a GPS app. You can ask for the fastest route, the
//  shortest route, or a route with no tolls. The trip is the same, and the
//  GPS screen is the same; only the route-picking algorithm changes.
//  Here the "trip" is a study session and the "route" is the order the
//  cards are shown in.
//
//  Every way of ordering cards implements this one interface, so the
//  Context (StudyQueue) can use any of them without knowing which it has.
//
//  Concrete strategies: ShuffleStrategy, InOrderStrategy,
//                       HardestFirstStrategy, NeedsReviewFirstStrategy.
// ============================================================================
public interface IStudyOrderStrategy
{
    /// <summary>Name shown in the "Order" dropdown and saved in study history.</summary>
    string Name { get; }

    /// <summary>One-line explanation shown under the dropdown.</summary>
    string Description { get; }

    /// <summary>The algorithm: returns the cards in the order they should be studied.</summary>
    IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards);
}
