using Flashcards.Web.Models;
using Flashcards.Web.Strategies;

namespace Flashcards.Tests.Strategies;

/// <summary>
/// Tests the Context: it stores a strategy, applies it, and can swap it at runtime.
/// </summary>
public class StudyQueueTests
{
    private static List<Flashcard> Cards() => new()
    {
        new BasicCard { Question = "Easy one", Difficulty = DifficultyLevel.Easy,   CreatedAt = new DateTime(2026, 1, 1) },
        new BasicCard { Question = "Hard one", Difficulty = DifficultyLevel.Hard,   CreatedAt = new DateTime(2026, 1, 2) },
        new BasicCard { Question = "Mid one",  Difficulty = DifficultyLevel.Medium, CreatedAt = new DateTime(2026, 1, 3) },
    };

    [Fact]
    public void Load_UsesTheStrategyItWasGiven()
    {
        var queue = new StudyQueue(new InOrderStrategy());
        queue.Load(Cards());

        Assert.Equal("Easy one", queue.Current!.Question);
        Assert.Equal("In order", queue.Strategy.Name);
    }

    [Fact]
    public void SetStrategy_ReordersTheSameCards_AndRestarts()
    {
        var queue = new StudyQueue(new InOrderStrategy());
        queue.Load(Cards());
        queue.MoveNext();                       // move off the first card

        queue.SetStrategy(new HardestFirstStrategy());

        Assert.Equal(0, queue.Position);
        Assert.Equal(new[] { "Hard one", "Mid one", "Easy one" }, queue.Cards.Select(c => c.Question));
    }

    [Fact]
    public void MoveNext_WalksThroughEveryCard_ThenFinishes()
    {
        var queue = new StudyQueue(new InOrderStrategy());
        queue.Load(Cards());

        Assert.True(queue.MoveNext());
        Assert.True(queue.MoveNext());
        Assert.False(queue.MoveNext());        // that was the last card

        Assert.True(queue.IsFinished);
        Assert.Null(queue.Current);
        Assert.Equal(100, queue.PercentComplete);
    }

    [Fact]
    public void Queue_CallsWhateverStrategyItHolds()
    {
        // A tiny fake strategy proves the queue has no ordering logic of its own.
        var queue = new StudyQueue(new ReverseAlphabetStrategy());
        queue.Load(Cards());

        Assert.Equal(new[] { "Mid one", "Hard one", "Easy one" }, queue.Cards.Select(c => c.Question));
    }

    private class ReverseAlphabetStrategy : IStudyOrderStrategy
    {
        public string Name => "Z to A";
        public string Description => "Test only.";
        public IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards) =>
            cards.OrderByDescending(c => c.Question).ToList();
    }
}
