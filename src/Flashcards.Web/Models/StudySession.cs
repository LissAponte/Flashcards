namespace Flashcards.Web.Models;

/// <summary>One run through a deck: when, how many cards, how many correct.</summary>
public class StudySession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    // The deck OR folder that was studied (any IStudyItem). The names are kept
    // as "Deck..." so sessions saved before folders existed still load.
    public Guid DeckId { get; set; }
    public string DeckName { get; set; } = string.Empty;

    /// <summary>Name of the study-order strategy used (e.g. "Hardest first").</summary>
    public string OrderName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.Now;
    public DateTime? EndedAt { get; set; }
    public int CardsStudied { get; set; }
    public int CorrectAnswers { get; set; }

    public TimeSpan Duration => EndedAt.HasValue ? EndedAt.Value - StartedAt : TimeSpan.Zero;

    public double Score =>
        CardsStudied == 0 ? 0 : Math.Round((double)CorrectAnswers / CardsStudied * 100, 1);
}
