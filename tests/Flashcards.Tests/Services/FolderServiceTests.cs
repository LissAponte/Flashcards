using Flashcards.Web.Data;
using Flashcards.Web.Factories;
using Flashcards.Web.Models;
using Flashcards.Web.Services;

namespace Flashcards.Tests.Services;

/// <summary>
/// Tests how FlashcardService builds the library tree (Composite) from the
/// saved folders and decks, and how folders are created, moved and deleted.
/// </summary>
public class FolderServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "flashcards-folders-" + Guid.NewGuid());

    private static readonly CardCreator[] Creators =
    {
        new BasicCardCreator(), new MultipleChoiceCardCreator(), new TrueFalseCardCreator()
    };

    public FolderServiceTests()
    {
        // Write an empty decks.json first so the sample folder isn't seeded.
        new JsonDataStore(_dir).SaveList("decks.json", new List<Deck>());
    }

    private FlashcardService NewService() => new(Creators, new JsonDataStore(_dir));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private static void AddCards(FlashcardService service, Guid deckId, int count)
    {
        for (int i = 0; i < count; i++)
            service.AddCard(deckId, new CardInput { Question = $"Question {i}?", Answer = "A" });
    }

    [Fact]
    public void GetLibrary_BuildsNestedTree()
    {
        var service = NewService();
        var school = service.AddFolder("School");
        var course = service.AddFolder("CSC360", school.Id);
        var deck = service.AddDeck("Patterns", "", "#000000", course.Id);
        AddCards(service, deck.Id, 3);
        service.AddDeck("Loose deck", "", "#000000");          // top level

        var root = service.GetLibrary();

        Assert.Equal(2, root.Children.Count);                   // School + Loose deck
        var schoolNode = root.Children.Single(c => c.Name == "School");
        var courseNode = Assert.Single(schoolNode.Children);
        Assert.Equal("Patterns", Assert.Single(courseNode.Children).Name);
        Assert.Equal(3, schoolNode.TotalCards);
    }

    [Fact]
    public void FindItem_ReturnsDecksFoldersAndTheRoot()
    {
        var service = NewService();
        var folder = service.AddFolder("Biology");
        var deck = service.AddDeck("Cells", "", "#000000", folder.Id);

        Assert.IsType<DeckFolder>(service.FindItem(folder.Id));
        Assert.IsType<Deck>(service.FindItem(deck.Id));
        Assert.Equal("All decks", service.FindItem(FlashcardService.RootId)!.Name);
        Assert.Null(service.FindItem(Guid.NewGuid()));
    }

    [Fact]
    public void StudyingAFolder_GetsCardsFromEveryDeckInside()
    {
        var service = NewService();
        var folder = service.AddFolder("Exam");
        var sub = service.AddFolder("Chapter 1", folder.Id);
        AddCards(service, service.AddDeck("Deck A", "", "#000000", folder.Id).Id, 2);
        AddCards(service, service.AddDeck("Deck B", "", "#000000", sub.Id).Id, 3);

        var cards = service.FindItem(folder.Id)!.GetAllCards().ToList();

        Assert.Equal(5, cards.Count);
    }

    [Fact]
    public void RecordAnswer_FindsCardInAnyDeck()
    {
        var service = NewService();
        var deck = service.AddDeck("Deck", "", "#000000");
        var card = service.AddCard(deck.Id, new CardInput { Question = "Find me?", Answer = "Yes" });

        service.RecordAnswer(card.Id, correct: true);

        Assert.Equal(1, service.GetDeck(deck.Id)!.Cards.Single().TimesCorrect);
    }

    [Fact]
    public void DeleteFolder_MovesContentsUp_AndKeepsCards()
    {
        var service = NewService();
        var parent = service.AddFolder("Parent");
        var doomed = service.AddFolder("Doomed", parent.Id);
        var inner = service.AddFolder("Inner", doomed.Id);
        var deck = service.AddDeck("Keep me", "", "#000000", doomed.Id);
        AddCards(service, deck.Id, 2);

        service.DeleteFolder(doomed.Id);

        var parentNode = service.FindItem(parent.Id)!;
        Assert.Contains(parentNode.Children, c => c.Id == deck.Id);
        Assert.Contains(parentNode.Children, c => c.Id == inner.Id);
        Assert.Equal(2, parentNode.TotalCards);
        Assert.Null(service.FindItem(doomed.Id));
    }

    [Fact]
    public void MoveDeck_ChangesWhereItAppears()
    {
        var service = NewService();
        var folder = service.AddFolder("Target");
        var deck = service.AddDeck("Mover", "", "#000000");

        service.MoveDeck(deck.Id, folder.Id);
        Assert.Contains(service.FindItem(folder.Id)!.Children, c => c.Id == deck.Id);

        service.MoveDeck(deck.Id, FlashcardService.RootId);    // root = back to top level
        Assert.Null(service.GetDeck(deck.Id)!.FolderId);
    }

    [Fact]
    public void AddFolder_RejectsDuplicateNameInSameParent_ButAllowsElsewhere()
    {
        var service = NewService();
        var a = service.AddFolder("A");
        service.AddFolder("Notes", a.Id);

        Assert.Throws<InvalidOperationException>(() => service.AddFolder("notes", a.Id));
        service.AddFolder("Notes");                             // fine at top level
    }

    [Fact]
    public void AddDeck_IntoMissingFolder_Throws()
    {
        var service = NewService();
        Assert.Throws<KeyNotFoundException>(() => service.AddDeck("Lost", "", "#000000", Guid.NewGuid()));
    }

    [Fact]
    public void Folders_SurviveSaveAndReload()
    {
        var service = NewService();
        var folder = service.AddFolder("Saved");
        service.AddDeck("Inside", "", "#000000", folder.Id);

        var reloaded = NewService();

        var node = reloaded.FindItem(folder.Id)!;
        Assert.Equal("Saved", node.Name);
        Assert.Equal("Inside", Assert.Single(node.Children).Name);
    }
}
