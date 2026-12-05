namespace Flashcards.Web.Models;

/// <summary>
/// The raw values typed into the "Add / Edit card" form.
/// A creator turns this into the right kind of <see cref="Flashcard"/>.
/// </summary>
public class CardInput
{
    public CardType Type { get; set; } = CardType.Basic;
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
    public string Tags { get; set; } = string.Empty;

    /// <summary>Multiple choice only: wrong answers, one per line.</summary>
    public string WrongOptionsText { get; set; } = string.Empty;

    public List<string> GetWrongOptions() =>
        WrongOptionsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToList();
}
