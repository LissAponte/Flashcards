using Flashcards.Web.Models;
using Flashcards.Web.Strategies;

namespace Flashcards.Tests.Strategies;

/// <summary>
/// Each Concrete Strategy is tested on its own with the same set of cards.
/// They all take the same input and return a different order.
/// </summary>
public class StudyOrderStrategyTests
{
    private static readonly DateTime Day0 = new(2026, 1, 1);

    // A = oldest, Easy, never reviewed
    // B = Hard, reviewed, 50% accuracy, seen 3 days ago
    // C = Medium, reviewed, 100% accuracy, seen 1 day ago
    // D = Hard, reviewed, 25% accuracy, seen 2 days ago
    private static List<Flashcard> SampleCards() => new()
    {
        new BasicCard { Question = "A", CreatedAt = Day0,            Difficulty = DifficultyLevel.Easy },
        new BasicCard { Question = "B", CreatedAt = Day0.AddDays(1), Difficulty = DifficultyLevel.Hard,
                        TimesReviewed = 2, TimesCorrect = 1, LastReviewedAt = Day0.AddDays(7) },
        new BasicCard { Question = "C", CreatedAt = Day0.AddDays(2), Difficulty = DifficultyLevel.Medium,
                        TimesReviewed = 2, TimesCorrect = 2, LastReviewedAt = Day0.AddDays(9) },
        new BasicCard { Question = "D", CreatedAt = Day0.AddDays(3), Difficulty = DifficultyLevel.Hard,
                        TimesReviewed = 4, TimesCorrect = 1, LastReviewedAt = Day0.AddDays(8) },
    };

    private static string Letters(IEnumerable<Flashcard> cards) => string.Concat(cards.Select(c => c.Question));

    [Fact]
    public void InOrder_SortsByDateAdded()
    {
        var shuffledInput = SampleCards().AsEnumerable().Reverse();
        Assert.Equal("ABCD", Letters(new InOrderStrategy().Order(shuffledInput)));
    }

    [Fact]
    public void HardestFirst_SortsByDifficultyThenLowestAccuracy()
    {
        // Hard: D (25%) then B (50%) → Medium: C → Easy: A
        Assert.Equal("DBCA", Letters(new HardestFirstStrategy().Order(SampleCards())));
    }

    [Fact]
    public void NeedsReviewFirst_PutsNewCardsFirst_ThenLowestAccuracy()
    {
        // A never studied → D 25% → B 50% → C 100%
        Assert.Equal("ADBC", Letters(new NeedsReviewFirstStrategy().Order(SampleCards())));
    }

    [Fact]
    public void NeedsReviewFirst_BreaksTiesByLongestSinceReviewed()
    {
        var cards = new List<Flashcard>
        {
            new BasicCard { Question = "recent", TimesReviewed = 1, LastReviewedAt = Day0.AddDays(5) },
            new BasicCard { Question = "old",    TimesReviewed = 1, LastReviewedAt = Day0 },
        };
        var ordered = new NeedsReviewFirstStrategy().Order(cards);
        Assert.Equal("old", ordered[0].Question);
    }

    [Fact]
    public void Shuffle_KeepsEveryCard_AndIsRepeatableWithSameSeed()
    {
        var cards = SampleCards();

        var first = new ShuffleStrategy(new Random(42)).Order(cards);
        var second = new ShuffleStrategy(new Random(42)).Order(cards);

        Assert.Equal(Letters(first), Letters(second));            // same seed → same order
        Assert.Equal("ABCD", string.Concat(Letters(first).Order())); // nothing lost or duplicated
    }

    [Fact]
    public void Shuffle_DoesNotChangeTheDecksOwnList()
    {
        var cards = SampleCards();
        new ShuffleStrategy(new Random(1)).Order(cards);
        Assert.Equal("ABCD", Letters(cards));
    }

    [Theory]
    [MemberData(nameof(AllStrategies))]
    public void EveryStrategy_HandlesEmptyDeck(IStudyOrderStrategy strategy)
    {
        Assert.Empty(strategy.Order(Array.Empty<Flashcard>()));
    }

    public static TheoryData<IStudyOrderStrategy> AllStrategies() => new()
    {
        new ShuffleStrategy(new Random(1)),
        new InOrderStrategy(),
        new HardestFirstStrategy(),
        new NeedsReviewFirstStrategy(),
    };
}
