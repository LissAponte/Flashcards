using System.Text.Json.Serialization;

namespace Flashcards.Web.Models;

// ============================================================================
//  FACTORY METHOD PATTERN — PRODUCT (abstract)
//
//  Defines what every flashcard looks like to the rest of the app.
//  Pages and services only ever talk to this type, never to BasicCard,
//  MultipleChoiceCard or TrueFalseCard directly. That is what lets us add a new
//  card type later without editing the Study page, Search page, or service.
//
//  Concrete products: BasicCard, MultipleChoiceCard, TrueFalseCard.
//  Who builds them:   the creators in the Factories folder.
// ============================================================================

// These two attributes only tell System.Text.Json how to save/load the right
// subclass in decks.json (it writes "$type": "basic" etc.). They are not part of the pattern.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(BasicCard), "basic")]
[JsonDerivedType(typeof(MultipleChoiceCard), "multipleChoice")]
[JsonDerivedType(typeof(TrueFalseCard), "trueFalse")]
public abstract class Flashcard
{
    // ---- Shared data every card has -------------------------------------
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
    public string Tags { get; set; } = string.Empty; // comma-separated

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastReviewedAt { get; set; }
    public int TimesReviewed { get; set; }
    public int TimesCorrect { get; set; }

    // ---- Behavior each concrete product must supply ---------------------

    /// <summary>Which kind of card this is.</summary>
    public abstract CardType Type { get; }

    /// <summary>Human-readable name shown in the UI ("Multiple Choice", ...).</summary>
    public abstract string TypeLabel { get; }

    /// <summary>
    /// The buttons to show while studying. An empty list means
    /// "flip the card and grade yourself" instead of picking a choice.
    /// </summary>
    public abstract IReadOnlyList<string> GetChoices();

    /// <summary>Is <paramref name="response"/> the right answer for this card?</summary>
    public abstract bool CheckAnswer(string response);

    /// <summary>Extra line shown in the card list (null = nothing extra).</summary>
    public virtual string? ExtraDetails => null;

    /// <summary>Copies this card back into form data so it can be edited.</summary>
    public virtual CardInput ToInput() => new()
    {
        Type = Type,
        Question = Question,
        Answer = Answer,
        Difficulty = Difficulty,
        Tags = Tags
    };

    // ---- Helpers shared by all products ---------------------------------

    public double AccuracyRate =>
        TimesReviewed == 0 ? 0 : Math.Round((double)TimesCorrect / TimesReviewed * 100, 1);

    public IReadOnlyList<string> GetTagList() =>
        Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Lowercases and collapses spaces so "  Paris " matches "paris".</summary>
    protected static string Normalize(string text) =>
        string.Join(' ', (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
              .ToLowerInvariant();
}
