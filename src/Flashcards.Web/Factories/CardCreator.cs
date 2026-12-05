using System.Text.RegularExpressions;
using Flashcards.Web.Models;

namespace Flashcards.Web.Factories;

// ============================================================================
//  FACTORY METHOD PATTERN — CREATOR (abstract)
//
//  Real-world analogy: a bakery. Every shop follows the same steps to fill
//  an order (check the order, bake, box it, label it), but the "bake" step
//  is different in the bread shop and the cake shop. Here, NewCard() is the
//  shared order process and CreateCard() is the "bake" step that each
//  concrete creator does its own way.
//
//  Parts:
//    • CreateCard(...)  → THE FACTORY METHOD. Abstract, so each subclass
//                         decides which concrete Flashcard to build.
//    • NewCard(...)     → The creator's main operation. It runs the same steps
//                         for every card type and calls CreateCard() for the
//                         step that changes.
// ============================================================================
public abstract class CardCreator
{
    /// <summary>Which card type this creator produces.</summary>
    public abstract CardType Type { get; }

    /// <summary>Name shown in the "Card type" dropdown.</summary>
    public abstract string DisplayName { get; }

    /// <summary>Short help text shown under the dropdown.</summary>
    public abstract string Description { get; }

    /// <summary>
    /// THE FACTORY METHOD.
    /// Subclasses return their own concrete product (BasicCard, ...),
    /// filled in with the type-specific fields (answer, options, ...).
    /// </summary>
    protected abstract Flashcard CreateCard(CardInput input);

    /// <summary>
    /// Builds a finished, valid card from form input.
    /// Callers get back the abstract <see cref="Flashcard"/>, so they never
    /// depend on a concrete card class.
    /// </summary>
    public Flashcard NewCard(CardInput input)
    {
        // 1. Validate (shared rules + this card type's rules)
        var errors = Validate(input);
        if (errors.Count > 0)
            throw new CardValidationException(errors);

        // 2. Let the subclass decide WHICH product to create  ← factory method call
        Flashcard card = CreateCard(input);

        // 3. Fill in the fields every card type shares
        card.Question = input.Question.Trim();
        card.Difficulty = input.Difficulty;
        card.Tags = CleanTags(input.Tags);
        card.CreatedAt = DateTime.Now;
        return card;
    }

    /// <summary>Returns every problem with the input (empty list = valid).</summary>
    public List<string> Validate(CardInput input)
    {
        var errors = new List<string>();

        // Rules that apply to every card type
        var question = input.Question?.Trim() ?? string.Empty;
        if (question.Length < 3)
            errors.Add("Question must be at least 3 characters.");
        else if (question.Length > 500)
            errors.Add("Question cannot be longer than 500 characters.");

        if (!string.IsNullOrWhiteSpace(input.Tags) && !TagPattern.IsMatch(input.Tags))
            errors.Add("Tags may only contain letters, numbers, spaces, commas, hyphens and underscores.");

        // Rules specific to this card type (each concrete creator adds its own)
        ValidateTypeSpecific(input, errors);
        return errors;
    }

    /// <summary>Override to add rules for one card type.</summary>
    protected virtual void ValidateTypeSpecific(CardInput input, List<string> errors) { }

    private static readonly Regex TagPattern = new(@"^[a-zA-Z0-9\s,\-_]+$", RegexOptions.Compiled);

    private static string CleanTags(string tags) =>
        string.Join(", ", (tags ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase));
}

/// <summary>Thrown when card input fails validation. Holds every error message.</summary>
public class CardValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public CardValidationException(IReadOnlyList<string> errors)
        : base(string.Join(" ", errors)) => Errors = errors;
}
