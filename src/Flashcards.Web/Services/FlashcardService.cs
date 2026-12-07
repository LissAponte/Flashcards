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
    private const string FoldersFile = "folders.json";

    private readonly Dictionary<CardType, CardCreator> _creators;
    private readonly JsonDataStore _store;
    private readonly object _lock = new();

    private readonly List<Deck> _decks;
    private readonly List<StudySession> _sessions;
    private readonly List<DeckFolder> _folders;

    /// <summary>Raised after any change so open pages can refresh.</summary>
    public event Action? OnDataChanged;

    public FlashcardService(IEnumerable<CardCreator> creators, JsonDataStore store)
    {
        _creators = creators.ToDictionary(c => c.Type);
        _store = store;

        bool firstRun = !_store.Exists(DecksFile);
        _decks = _store.LoadList<Deck>(DecksFile);
        _sessions = _store.LoadList<StudySession>(SessionsFile);
        _folders = _store.LoadList<DeckFolder>(FoldersFile);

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

    public Deck AddDeck(string name, string description, string color, Guid? folderId = null)
    {
        ValidateDeck(name, description);
        folderId = TopLevelAsNull(folderId);
        var deck = new Deck { Name = name.Trim(), Description = description.Trim(), Color = color, FolderId = folderId };
        lock (_lock)
        {
            RequireFolderOrRoot(folderId);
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

    /// <summary>Moves a deck into a folder (null = top level).</summary>
    public void MoveDeck(Guid deckId, Guid? folderId)
    {
        folderId = TopLevelAsNull(folderId);
        lock (_lock)
        {
            var deck = RequireDeck(deckId);
            RequireFolderOrRoot(folderId);
            deck.FolderId = folderId;
            SaveDecks();
        }
        Changed();
    }

    // ───────────────────────── Folders & library tree (Composite) ─────────────────────────

    /// <summary>Id used for the top-level "All decks" folder. It is never saved.</summary>
    public static readonly Guid RootId = Guid.Empty;

    /// <summary>
    /// COMPOSITE PATTERN — builds the tree.
    /// Returns a root folder ("All decks") holding top-level folders and decks;
    /// each folder holds its own decks and sub-folders. The tree is rebuilt from
    /// the flat saved lists (Deck.FolderId, DeckFolder.ParentId) on every call.
    /// </summary>
    public DeckFolder GetLibrary()
    {
        lock (_lock)
        {
            var root = new DeckFolder { Id = RootId, Name = "All decks" };

            // Fresh node per saved folder, so pages never share child lists.
            var nodes = _folders.ToDictionary(f => f.Id, f => new DeckFolder
            {
                Id = f.Id, Name = f.Name, Color = f.Color, CreatedAt = f.CreatedAt, ParentId = f.ParentId
            });

            DeckFolder ParentOf(Guid? id) =>
                id.HasValue && nodes.TryGetValue(id.Value, out var parent) ? parent : root;

            // Attach folders (alphabetical), then decks (alphabetical), to their parents.
            // A folder whose parent is missing, or which would create a loop, goes to the top level.
            foreach (var folder in nodes.Values.OrderBy(f => f.Name))
            {
                var parent = CreatesLoop(folder, nodes) ? root : ParentOf(folder.ParentId);
                parent.Add(folder);
            }
            foreach (var deck in _decks.OrderBy(d => d.Name))
                ParentOf(deck.FolderId).Add(deck);   // the real Deck object: a Leaf in the tree

            return root;
        }
    }

    /// <summary>Finds a deck or folder anywhere in the library (RootId = the whole library).</summary>
    public IStudyItem? FindItem(Guid id) => Flatten(GetLibrary()).FirstOrDefault(i => i.Id == id);

    /// <summary>Every folder with its full path ("CSC360 / Week 1"), for dropdowns.</summary>
    public IReadOnlyList<(Guid Id, string Path)> GetFolderOptions()
    {
        var options = new List<(Guid, string)>();
        void Walk(IStudyItem item, string prefix)
        {
            foreach (var child in item.Children.Where(c => c.IsFolder))
            {
                var path = prefix.Length == 0 ? child.Name : $"{prefix} / {child.Name}";
                options.Add((child.Id, path));
                Walk(child, path);
            }
        }
        Walk(GetLibrary(), "");
        return options;
    }

    public DeckFolder AddFolder(string name, Guid? parentId = null)
    {
        parentId = TopLevelAsNull(parentId);
        var folder = new DeckFolder { Name = ValidateFolderName(name), ParentId = parentId };
        lock (_lock)
        {
            RequireFolderOrRoot(parentId);
            EnsureUniqueFolderName(folder.Name, parentId, ignoreId: null);
            _folders.Add(folder);
            SaveFolders();
        }
        Changed();
        return folder;
    }

    public void RenameFolder(Guid id, string name)
    {
        var clean = ValidateFolderName(name);
        lock (_lock)
        {
            var folder = RequireFolder(id);
            EnsureUniqueFolderName(clean, folder.ParentId, ignoreId: id);
            folder.Name = clean;
            SaveFolders();
        }
        Changed();
    }

    /// <summary>
    /// Deletes a folder but NOT what's inside it: its decks and sub-folders
    /// move up one level, so no cards are ever lost.
    /// </summary>
    public void DeleteFolder(Guid id)
    {
        lock (_lock)
        {
            var folder = RequireFolder(id);
            foreach (var deck in _decks.Where(d => d.FolderId == id))
                deck.FolderId = folder.ParentId;
            foreach (var sub in _folders.Where(f => f.ParentId == id))
                sub.ParentId = folder.ParentId;
            _folders.Remove(folder);
            SaveDecks();
            SaveFolders();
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
    /// <remarks>
    /// Looks the card up by id across all decks, because a study session can be a
    /// whole folder whose cards come from many decks.
    /// </remarks>
    public void RecordAnswer(Guid cardId, bool correct)
    {
        lock (_lock)
        {
            var card = _decks.SelectMany(d => d.Cards).FirstOrDefault(c => c.Id == cardId);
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

    private void SaveFolders() => _store.SaveList(FoldersFile, _folders);

    private DeckFolder RequireFolder(Guid id) =>
        _folders.FirstOrDefault(f => f.Id == id) ?? throw new KeyNotFoundException("Folder not found.");

    /// <summary>The root id means "top level", which is saved as null.</summary>
    private static Guid? TopLevelAsNull(Guid? id) => id == RootId ? null : id;

    private void RequireFolderOrRoot(Guid? id)
    {
        if (id.HasValue && id.Value != RootId) RequireFolder(id.Value);
    }

    private static string ValidateFolderName(string name)
    {
        var clean = name?.Trim() ?? string.Empty;
        if (clean.Length < 1 || clean.Length > 60)
            throw new ArgumentException("Folder name must be 1–60 characters.");
        return clean;
    }

    private void EnsureUniqueFolderName(string name, Guid? parentId, Guid? ignoreId)
    {
        if (_folders.Any(f => f.Id != ignoreId && f.ParentId == parentId &&
                              f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("There is already a folder with that name here.");
    }

    /// <summary>True if following ParentId from this folder leads back to itself (bad data).</summary>
    private static bool CreatesLoop(DeckFolder folder, Dictionary<Guid, DeckFolder> nodes)
    {
        var seen = new HashSet<Guid> { folder.Id };
        var current = folder.ParentId;
        while (current.HasValue && nodes.TryGetValue(current.Value, out var parent))
        {
            if (!seen.Add(parent.Id)) return true;
            current = parent.ParentId;
        }
        return false;
    }

    private static IEnumerable<IStudyItem> Flatten(IStudyItem item) =>
        new[] { item }.Concat(item.Children.SelectMany(Flatten));

    private void Changed() => OnDataChanged?.Invoke();

    /// <summary>
    /// First run only: adds a sample folder holding two sample decks with every card type.
    /// The sample cards are made through the same creators as user cards.
    /// </summary>
    private void SeedSampleDeck()
    {
        var folder = new DeckFolder { Name = "CSC360 (sample)" };
        _folders.Add(folder);

        var deck = new Deck
        {
            Name = "Design Patterns (sample)",
            Description = "Sample deck showing all three card types.",
            Color = "#5E4690",
            FolderId = folder.Id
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

        var structural = new Deck
        {
            Name = "Structural Patterns (sample)",
            Description = "A second sample deck, so the folder has more than one deck.",
            Color = "#1F8A5B",
            FolderId = folder.Id
        };
        var structuralSamples = new[]
        {
            new CardInput { Type = CardType.MultipleChoice, Question = "Which pattern treats single objects and groups the same way?",
                Answer = "Composite", WrongOptionsText = "Adapter\nFacade", Difficulty = DifficultyLevel.Medium, Tags = "structural" },
            new CardInput { Type = CardType.TrueFalse, Question = "In the Composite pattern, a Leaf can contain children.",
                Answer = "False", Difficulty = DifficultyLevel.Easy, Tags = "structural" },
            new CardInput { Type = CardType.Basic, Question = "Name the parts of the Composite pattern.",
                Answer = "Component, Leaf, Composite, Client", Difficulty = DifficultyLevel.Hard, Tags = "structural" },
        };
        foreach (var input in structuralSamples.Where(i => _creators.ContainsKey(i.Type)))
            structural.Cards.Add(GetCreator(input.Type).NewCard(input));

        _decks.Add(deck);
        _decks.Add(structural);
        SaveDecks();
        SaveFolders();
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
