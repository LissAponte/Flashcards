using Flashcards.Web.Models;

namespace Flashcards.Web.Factories;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE CREATOR
//  Overrides the factory method to produce a TrueFalseCard.
//  Guarantees the answer is stored exactly as "True" or "False".
// ============================================================================
public class TrueFalseCardCreator : CardCreator
{
    public override CardType Type => CardType.TrueFalse;
    public override string DisplayName => "True / False";
    public override string Description => "A statement you mark as True or False.";

    protected override Flashcard CreateCard(CardInput input) => new TrueFalseCard
    {
        Answer = bool.Parse(input.Answer.Trim()) ? "True" : "False"
    };

    protected override void ValidateTypeSpecific(CardInput input, List<string> errors)
    {
        if (!bool.TryParse(input.Answer?.Trim(), out _))
            errors.Add("Answer must be True or False.");
    }
}
