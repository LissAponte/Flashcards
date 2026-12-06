using Flashcards.Web.Models;

namespace Flashcards.Web.Strategies;

// ============================================================================
//  STRATEGY PATTERN — CONTEXT
//
//  Holds the cards for one study session and walks through them.
//  It STORES a strategy and APPLIES it to decide the order, but it doesn't
//  contain any ordering code itself. Swap the strategy with SetStrategy()
//  and the same queue studies the deck in a different order.
// ============================================================================
public class StudyQueue
{
    private IStudyOrderStrategy _strategy;
    private List<Flashcard> _source = new();
    private IReadOnlyList<Flashcard> _ordered = Array.Empty<Flashcard>();

    public StudyQueue(IStudyOrderStrategy strategy) => _strategy = strategy;

    /// <summary>The strategy currently in use.</summary>
    public IStudyOrderStrategy Strategy => _strategy;

    /// <summary>
    /// Changes the ordering algorithm at runtime, then restarts the queue
    /// from the first card in the new order.
    /// </summary>
    public void SetStrategy(IStudyOrderStrategy strategy)
    {
        _strategy = strategy;
        Restart();
    }

    /// <summary>Loads a deck's cards and orders them with the current strategy.</summary>
    public void Load(IEnumerable<Flashcard> cards)
    {
        _source = cards.ToList();
        Restart();
    }

    /// <summary>Re-applies the strategy and goes back to the first card.</summary>
    public void Restart()
    {
        _ordered = _strategy.Order(_source);   // ← the Context delegates to the Strategy here
        Position = 0;
    }

    // ---- Walking through the queue ----------------------------------------

    public IReadOnlyList<Flashcard> Cards => _ordered;
    public int Count => _ordered.Count;

    /// <summary>Index of the current card (0-based).</summary>
    public int Position { get; private set; }

    public bool IsFinished => Position >= Count;

    public Flashcard? Current => IsFinished ? null : _ordered[Position];

    /// <summary>Moves to the next card. Returns false when there are no more.</summary>
    public bool MoveNext()
    {
        if (!IsFinished) Position++;
        return !IsFinished;
    }

    /// <summary>Percent of the deck done, for the progress bar.</summary>
    public int PercentComplete => Count == 0 ? 0 : Position * 100 / Count;
}
