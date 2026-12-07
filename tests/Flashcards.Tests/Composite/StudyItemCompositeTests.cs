using Flashcards.Web.Models;

namespace Flashcards.Tests.Composite;

/// <summary>
/// Tests the Composite structure by itself: a Deck (Leaf) and a DeckFolder
/// (Composite) answer the same IStudyItem questions, and folders add up
/// everything inside them, however deep.
/// </summary>
public class StudyItemCompositeTests
{
    private static Deck DeckWith(string name, params (int reviewed, int correct)[] cards) => new()
    {
        Name = name,
        Cards = cards.Select((c, i) => (Flashcard)new BasicCard
        {
            Question = $"{name} card {i}", TimesReviewed = c.reviewed, TimesCorrect = c.correct
        }).ToList()
    };

    [Fact]
    public void Leaf_HasNoChildren_AndCountsItself()
    {
        IStudyItem deck = DeckWith("Spanish", (0, 0), (0, 0));

        Assert.False(deck.IsFolder);
        Assert.Empty(deck.Children);
        Assert.Equal(1, deck.DeckCount);
        Assert.Equal(2, deck.TotalCards);
    }

    [Fact]
    public void Composite_AddsUpItsChildren()
    {
        var folder = new DeckFolder { Name = "Languages" };
        folder.Add(DeckWith("Spanish", (0, 0), (0, 0)));
        folder.Add(DeckWith("French", (0, 0), (0, 0), (0, 0)));

        Assert.True(folder.IsFolder);
        Assert.Equal(2, folder.DeckCount);
        Assert.Equal(5, folder.TotalCards);
        Assert.Equal(5, folder.GetAllCards().Count());
    }

    [Fact]
    public void Composite_WorksAtAnyDepth()
    {
        // School / CSC360 / Week 1 / (2 decks)   and   School / (1 deck)
        var week1 = new DeckFolder { Name = "Week 1" };
        week1.Add(DeckWith("Patterns", (0, 0), (0, 0)));
        week1.Add(DeckWith("UML", (0, 0)));

        var course = new DeckFolder { Name = "CSC360" };
        course.Add(week1);

        var school = new DeckFolder { Name = "School" };
        school.Add(course);
        school.Add(DeckWith("Math", (0, 0), (0, 0), (0, 0), (0, 0)));

        Assert.Equal(3, school.DeckCount);
        Assert.Equal(7, school.TotalCards);
        Assert.Equal(3, course.TotalCards);
    }

    [Fact]
    public void Composite_Accuracy_WeighsEveryCard_NotEveryDeck()
    {
        // Deck A: one card at 100%.  Deck B: three cards at 0%.
        // Averaging the two decks would give 50%; averaging the 4 cards gives 25%.
        var folder = new DeckFolder();
        folder.Add(DeckWith("A", (1, 1)));
        folder.Add(DeckWith("B", (1, 0), (1, 0), (1, 0)));

        Assert.Equal(25, folder.Accuracy);
    }

    [Fact]
    public void Composite_IgnoresUnreviewedCards_InAccuracy()
    {
        var folder = new DeckFolder();
        folder.Add(DeckWith("A", (2, 1), (0, 0)));   // one reviewed at 50%, one never reviewed

        Assert.Equal(50, folder.Accuracy);
    }

    [Fact]
    public void EmptyFolder_HasZeroOfEverything()
    {
        var folder = new DeckFolder();

        Assert.Equal(0, folder.DeckCount);
        Assert.Equal(0, folder.TotalCards);
        Assert.Equal(0, folder.Accuracy);
        Assert.Empty(folder.GetAllCards());
    }

    [Fact]
    public void Remove_TakesAChildOutOfTheTotals()
    {
        var folder = new DeckFolder();
        var deck = DeckWith("Temp", (0, 0));
        folder.Add(deck);

        Assert.True(folder.Remove(deck));
        Assert.Equal(0, folder.TotalCards);
    }
}
