using Flashcards.Web.Data;
using Flashcards.Web.Factories;
using Flashcards.Web.Models;
using Flashcards.Web.Services;

namespace Flashcards.Tests.Services;

/// <summary>
/// Tests the service as the Factory Method's client, using a temporary folder for storage.
/// </summary>
public class FlashcardServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "flashcards-tests-" + Guid.NewGuid());

    private static readonly CardCreator[] AllCreators =
    {
        new BasicCardCreator(), new MultipleChoiceCardCreator(), new TrueFalseCardCreator()
    };

    private FlashcardService NewService(params CardCreator[] creators) =>
        new(creators.Length > 0 ? creators : AllCreators, new JsonDataStore(_dir));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void FirstRun_SeedsSampleFolder_WithEveryCardType()
    {
        var service = NewService();

        var folder = Assert.IsType<DeckFolder>(Assert.Single(service.GetLibrary().Children));
        Assert.Equal(2, folder.DeckCount);
        var cards = folder.GetAllCards().ToList();
        Assert.Contains(cards, c => c is BasicCard);
        Assert.Contains(cards, c => c is MultipleChoiceCard);
        Assert.Contains(cards, c => c is TrueFalseCard);
    }

    [Fact]
    public void AddCard_UsesTheCreatorForTheRequestedType()
    {
        var service = NewService();
        var deck = service.AddDeck("Geography", "", "#000000");

        var card = service.AddCard(deck.Id, new CardInput
        {
            Type = CardType.TrueFalse, Question = "Paris is in France.", Answer = "true"
        });

        Assert.IsType<TrueFalseCard>(card);
        Assert.Same(card, service.GetDeck(deck.Id)!.Cards.Single());
    }

    [Fact]
    public void AddCard_ForUnregisteredType_Throws()
    {
        // Only the Basic creator is registered, so Multiple Choice isn't available.
        var service = NewService(new BasicCardCreator());
        var deck = service.AddDeck("Limited", "", "#000000");

        Assert.Throws<NotSupportedException>(() => service.AddCard(deck.Id, new CardInput
        {
            Type = CardType.MultipleChoice, Question = "Pick one", Answer = "A", WrongOptionsText = "B"
        }));
    }

    [Fact]
    public void CardTypes_SurviveSaveAndReload()
    {
        var service = NewService();
        var deck = service.AddDeck("Mixed", "", "#000000");
        service.AddCard(deck.Id, new CardInput
        {
            Type = CardType.MultipleChoice, Question = "Pick B", Answer = "B", WrongOptionsText = "A\nC"
        });

        // A new service instance reads decks.json from disk.
        var reloaded = NewService().GetDeck(deck.Id)!;

        var mc = Assert.IsType<MultipleChoiceCard>(Assert.Single(reloaded.Cards));
        Assert.Equal("B", mc.Answer);
        Assert.Equal(new[] { "A", "C" }, mc.WrongOptions);
    }

    [Fact]
    public void UpdateCard_CanChangeType_AndKeepsStats()
    {
        var service = NewService();
        var deck = service.AddDeck("Change", "", "#000000");
        var card = service.AddCard(deck.Id, new CardInput { Question = "Is C# typed?", Answer = "Yes" });
        service.RecordAnswer(card.Id, correct: true);

        var updated = service.UpdateCard(deck.Id, card.Id, new CardInput
        {
            Type = CardType.TrueFalse, Question = "C# is statically typed.", Answer = "True"
        });

        Assert.IsType<TrueFalseCard>(updated);
        Assert.Equal(card.Id, updated.Id);
        Assert.Equal(1, updated.TimesReviewed);
        Assert.Equal(1, updated.TimesCorrect);
    }

    [Fact]
    public void AddCard_RejectsDuplicateQuestionInSameDeck()
    {
        var service = NewService();
        var deck = service.AddDeck("Dupes", "", "#000000");
        service.AddCard(deck.Id, new CardInput { Question = "Same question", Answer = "A" });

        Assert.Throws<InvalidOperationException>(() =>
            service.AddCard(deck.Id, new CardInput { Question = "same question", Answer = "B" }));
    }

    [Fact]
    public void SearchCards_FiltersByType()
    {
        var service = NewService(); // includes the sample deck

        var results = service.SearchCards(null, type: CardType.TrueFalse);

        Assert.NotEmpty(results);
        Assert.All(results, r => Assert.IsType<TrueFalseCard>(r.Card));
    }
}
