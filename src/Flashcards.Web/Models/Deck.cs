namespace Flashcards.Web.Models;

/// <summary>A named collection of flashcards (any mix of card types).</summary>
public class Deck
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Color { get; set; } = "#5E4690";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Typed as the abstract Product: a deck doesn't care which kinds of cards it holds.
    public List<Flashcard> Cards { get; set; } = new();

    public int TotalCards => Cards.Count;

    public double Accuracy =>
        Cards.Any(c => c.TimesReviewed > 0)
            ? Math.Round(Cards.Where(c => c.TimesReviewed > 0).Average(c => c.AccuracyRate), 1)
            : 0;
}
