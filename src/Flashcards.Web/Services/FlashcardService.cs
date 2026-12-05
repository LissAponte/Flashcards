using Flashcards.Web.Data;
using Flashcards.Web.Factories;
using Flashcards.Web.Models;

namespace Flashcards.Web.Services;

/// <summary>
/// The app's business logic: decks, cards, study results, search and stats.
///
/// FACTORY METHOD PATTERN — CLIENT
/// This class never writes "new BasicCard()" or "new MultipleChoiceCard()".
/// It receives every CardCreator from dependency injection (see Program.cs),
/// picks one by card type, and calls NewCard(). Adding a new card type
/// therefore needs no changes here.
/// </summary>
public class FlashcardService
{
    private const string DecksFile = "decks.json";
    private const string SessionsFile = "sessions.json";

    private readonly Dictionary<CardType, CardCreator> _creators;
    private readonly JsonDataStore _store;
    private readonly object _lock = new();

    private readonly List<Deck> _decks;
    private readonly List<StudySession> _sessions;

    /// <summary>Raised after any change so open pages can refresh.</summary>
    public event Action? OnDataChanged;

    public FlashcardService(IEnumerable<CardCreator> creators, JsonDataStore store)
    {
        _creators = creators.ToDictionary(c => c.Type);
        _store = store;

        bool firstRun = !_store.Exists(DecksFile);
        _decks = _store.LoadList<Deck>(DecksFile);
        _sessions = _store.LoadList<StudySession>(SessionsFile);

        if (firstRun)
            SeedSampleDeck();
    }

    // ───────────────────────── Card creators ─────────────────────────

    /// <summary>Every registered card type, used to build the "Card type" dropdown.</summary>
    public IReadOnlyList<CardCreator> CardCreators => _creators.Values.ToList();

    /// <summary>Picks the creator for a card type. The only place that maps type → creator.</summary>
    public CardCreator GetCreator(CardType type) =>
        _creators.TryGetValue(type, out var creator)
            ? creator
            : throw new NotSupportedException($"No creator is registered for card type '{type}'.");

    // ───────────────────────── Decks ─────────────────────────

    public IReadOnlyList<Deck> GetAllDecks()
    {
        lock (_lock) return _decks.OrderBy(d => d.Name).ToList();
    }

    public Deck? GetDeck(Guid id)
    {
        lock (_lock) return _decks.FirstOrDefault(d => d.Id == id);
    }

    public Deck AddDeck(string name, string description, string color)
    {
        ValidateDeck(name, description);
        var deck = new Deck { Name = name.Trim(), Description = description.Trim(), Color = color };
        lock (_lock)
        {
            if (_decks.Any(d => d.Name.Equals(deck.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A deck with that name already exists.");
            _decks.Add(deck);
            SaveDecks();
        }
        Changed();
        return deck;
    }

    public void UpdateDeck(Guid id, string name, string description, string color)
    {
        ValidateDeck(name, description);
        lock (_lock)
        {
            var deck = RequireDeck(id);
            if (_decks.Any(d => d.Id != id && d.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A deck with that name already exists.");
            deck.Name = name.Trim();
            deck.Description = description.Trim();
            deck.Color = color;
            SaveDecks();
        }
        Changed();
    }

    public void DeleteDeck(Guid id)
    {
        lock (_lock)
        {
            _decks.Remove(RequireDeck(id));
            SaveDecks();
        }
        Changed();
    }

    // ───────────────────────── Cards ─────────────────────────

    /// <summary>Creates a card of whatever type the input asks for and adds it to the deck.</summary>
    public Flashcard AddCard(Guid deckId, CardInput input)
    {
        // Factory Method in action: the creator decides which concrete card to build.
        Flashcard card = GetCreator(input.Type).NewCard(input);

        lock (_lock)
        {
            var deck = RequireDeck(deckId);
            EnsureNotDuplicate(deck, card, ignoreId: null);
            deck.Cards.Add(card);
            SaveDecks();
        }
        Changed();
        return card;
    }

    /// <summary>
    /// Replaces a card with a freshly created one (the type may change),
    /// keeping its id, creation date and study stats.
    /// </summary>
    public Flashcard UpdateCard(Guid deckId, Guid cardId, CardInput input)
    {
        Flashcard updated = GetCreator(input.Type).NewCard(input);

        lock (_lock)
        {
            var deck = RequireDeck(deckId);
            int index = deck.Cards.FindIndex(c => c.Id == cardId);
            if (index < 0) throw new KeyNotFoundException("Card not found.");

            var old = deck.Cards[index];
            updated.Id = old.Id;
            updated.CreatedAt = old.CreatedAt;
            updated.LastReviewedAt = old.LastReviewedAt;
            updated.TimesReviewed = old.TimesReviewed;
            updated.TimesCorrect = old.TimesCorrect;

            EnsureNotDuplicate(deck, updated, ignoreId: cardId);
            deck.Cards[index] = updated;
            SaveDecks();
        }
        Changed();
        return updated;
    }

    public void DeleteCard(Guid deckId, Guid cardId)
    {
        lock (_lock)
        {
            RequireDeck(deckId).Cards.RemoveAll(c => c.Id == cardId);
            SaveDecks();
        }
        Changed();
    }

    // ───────────────────────── Studying ─────────────────────────

    /// <summary>Updates a card's review stats after the user answers it.</summary>
    public void RecordAnswer(Guid deckId, Guid cardId, bool correct)
    {
        lock (_lock)
        {
            var card = GetDeck(deckId)?.Cards.FirstOrDefault(c => c.Id == cardId);
            if (card == null) return;
            card.TimesReviewed++;
            if (correct) card.TimesCorrect++;
            card.LastReviewedAt = DateTime.Now;
            SaveDecks();
        }
    }

    public void SaveSession(StudySession session)
    {
        session.EndedAt ??= DateTime.Now;
        lock (_lock)
        {
            _sessions.Add(session);
            _store.SaveList(SessionsFile, _sessions);
        }
        Changed();
    }

    public IReadOnlyList<StudySession> GetSessions()
    {
        lock (_lock) return _sessions.OrderByDescending(s => s.StartedAt).ToList();
    }

    public void ClearHistory()
    {
        lock (_lock)
        {
            _sessions.Clear();
            _store.SaveList(SessionsFile, _sessions);
        }
        Changed();
    }

    // ───────────────────────── Search & stats ─────────────────────────

    public IReadOnlyList<(Deck Deck, Flashcard Card)> SearchCards(
        string? text, CardType? type = null, DifficultyLevel? difficulty = null, string? tag = null)
    {
        lock (_lock)
        {
            var results = _decks.SelectMany(d => d.Cards.Select(c => (Deck: d, Card: c)));

            if (!string.IsNullOrWhiteSpace(text))
            {
                var q = text.Trim();
                results = results.Where(x =>
                    x.Card.Question.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    x.Card.Answer.Contains(q, StringComparison.OrdinalIgnoreCase));
            }
            if (type.HasValue)
                results = results.Where(x => x.Card.Type == type);
            if (difficulty.HasValue)
                results = results.Where(x => x.Card.Difficulty == difficulty);
            if (!string.IsNullOrWhiteSpace(tag))
                results = results.Where(x => x.Card.GetTagList().Contains(tag, StringComparer.OrdinalIgnoreCase));

            return results.OrderBy(x => x.Deck.Name).ThenBy(x => x.Card.Question).ToList();
        }
    }

    public IReadOnlyList<string> GetAllTags()
    {
        lock (_lock)
            return _decks.SelectMany(d => d.Cards)
                         .SelectMany(c => c.GetTagList())
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(t => t)
                         .ToList();
    }

    public DashboardStats GetDashboardStats()
    {
        lock (_lock)
        {
            var cards = _decks.SelectMany(d => d.Cards).ToList();
            var reviewed = cards.Where(c => c.TimesReviewed > 0).ToList();

            return new DashboardStats
            {
                TotalDecks = _decks.Count,
                TotalCards = cards.Count,
                TotalReviews = cards.Sum(c => c.TimesReviewed),
                OverallAccuracy = reviewed.Any() ? Math.Round(reviewed.Average(c => c.AccuracyRate), 1) : 0,
                CardsByType = cards.GroupBy(c => c.TypeLabel)
                                   .ToDictionary(g => g.Key, g => g.Count()),
                RecentSessions = _sessions.OrderByDescending(s => s.StartedAt).Take(5).ToList()
            };
        }
    }

    // ───────────────────────── Helpers ─────────────────────────

    private Deck RequireDeck(Guid id) =>
        _decks.FirstOrDefault(d => d.Id == id) ?? throw new KeyNotFoundException("Deck not found.");

    private static void ValidateDeck(string name, string description)
    {
        var n = name?.Trim() ?? string.Empty;
        if (n.Length < 2 || n.Length > 100)
            throw new ArgumentException("Deck name must be 2–100 characters.");
        if ((description?.Length ?? 0) > 300)
            throw new ArgumentException("Description cannot be longer than 300 characters.");
    }

    private static void EnsureNotDuplicate(Deck deck, Flashcard card, Guid? ignoreId)
    {
        if (deck.Cards.Any(c => c.Id != ignoreId &&
                                c.Question.Equals(card.Question, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("This deck already has a card with that question.");
    }

    private void SaveDecks() => _store.SaveList(DecksFile, _decks);

    private void Changed() => OnDataChanged?.Invoke();

    /// <summary>
    /// First run only: adds a sample deck with one of each card type.
    /// The sample cards are made through the same creators as user cards.
    /// </summary>
    private void SeedSampleDeck()
    {
        var deck = new Deck
        {
            Name = "Design Patterns (sample)",
            Description = "Sample deck showing all three card types.",
            Color = "#5E4690"
        };

        var samples = new[]
        {
            new CardInput { Type = CardType.Basic, Question = "What does the Factory Method pattern do?",
                Answer = "It lets subclasses decide which class to create.", Difficulty = DifficultyLevel.Medium, Tags = "creational" },
            new CardInput { Type = CardType.MultipleChoice, Question = "Which category does Factory Method belong to?",
                Answer = "Creational", WrongOptionsText = "Structural\nBehavioral", Difficulty = DifficultyLevel.Easy, Tags = "creational" },
            new CardInput { Type = CardType.TrueFalse, Question = "Singleton is a Structural design pattern.",
                Answer = "False", Difficulty = DifficultyLevel.Easy, Tags = "creational" },
            new CardInput { Type = CardType.MultipleChoice, Question = "Which pattern adds behavior to an object by wrapping it?",
                Answer = "Decorator", WrongOptionsText = "Adapter\nFacade\nProxy", Difficulty = DifficultyLevel.Medium, Tags = "structural" },
            new CardInput { Type = CardType.TrueFalse, Question = "Observer lets objects get notified when another object changes.",
                Answer = "True", Difficulty = DifficultyLevel.Easy, Tags = "behavioral" },
            new CardInput { Type = CardType.Basic, Question = "Name the four parts of the Factory Method pattern.",
                Answer = "Creator, Concrete Creator, Product, Concrete Product", Difficulty = DifficultyLevel.Hard, Tags = "creational" },
        };

        // Skip any sample whose card type has no registered creator.
        foreach (var input in samples.Where(i => _creators.ContainsKey(i.Type)))
            deck.Cards.Add(GetCreator(input.Type).NewCard(input));

        _decks.Add(deck);
        SaveDecks();
    }
}

/// <summary>Numbers shown on the dashboard.</summary>
public class DashboardStats
{
    public int TotalDecks { get; init; }
    public int TotalCards { get; init; }
    public int TotalReviews { get; init; }
    public double OverallAccuracy { get; init; }
    public Dictionary<string, int> CardsByType { get; init; } = new();
    public List<StudySession> RecentSessions { get; init; } = new();
}
