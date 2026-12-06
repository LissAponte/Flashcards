using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — CONCRETE STRATEGY
//  Random order, so you can't memorize the sequence instead of the answers.
// ============================================================================
public class ShuffleStrategy : IStudyOrderStrategy
{
    private readonly Random _random;

    // A Random can be passed in so tests get the same "random" order every time.
    public ShuffleStrategy(Random? random = null) => _random = random ?? Random.Shared;

    public string Name => "Shuffle";
    public string Description => "Random order every time.";

    public IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards)
    {
        var list = cards.ToList();

        // Fisher–Yates shuffle: swap each card with a random card at or before it.
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
