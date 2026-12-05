using Flashcards.Web.Models;

namespace Flashcards.Web.Factories;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE CREATOR
//  Overrides the factory method to produce a MultipleChoiceCard,
//  and enforces the rules only multiple-choice cards have.
// ============================================================================
public class MultipleChoiceCardCreator : CardCreator
{
    public const int MaxWrongOptions = 5;

    public override CardType Type => CardType.MultipleChoice;
    public override string DisplayName => "Multiple Choice";
    public override string Description => "One correct answer plus 1–5 wrong options. You pick from the list.";

    protected override Flashcard CreateCard(CardInput input) => new MultipleChoiceCard
    {
        Answer = input.Answer.Trim(),
        WrongOptions = input.GetWrongOptions()
    };

    protected override void ValidateTypeSpecific(CardInput input, List<string> errors)
    {
        var answer = input.Answer?.Trim() ?? string.Empty;
        var wrong = input.GetWrongOptions();

        if (answer.Length == 0)
            errors.Add("Correct answer is required.");

        if (wrong.Count == 0)
            errors.Add("Add at least one wrong option.");
        else if (wrong.Count > MaxWrongOptions)
            errors.Add($"Use at most {MaxWrongOptions} wrong options.");

        if (wrong.Any(w => w.Equals(answer, StringComparison.OrdinalIgnoreCase)))
            errors.Add("A wrong option can't be the same as the correct answer.");

        if (wrong.Distinct(StringComparer.OrdinalIgnoreCase).Count() != wrong.Count)
            errors.Add("Wrong options must all be different.");
    }
}
