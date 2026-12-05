using Flashcards.Web.Models;

namespace Flashcards.Web.Factories;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE CREATOR
//  Overrides the factory method to produce a BasicCard.
// ============================================================================
public class BasicCardCreator : CardCreator
{
    public override CardType Type => CardType.Basic;
    public override string DisplayName => "Basic";
    public override string Description => "Question on the front, answer on the back. You grade yourself.";

    protected override Flashcard CreateCard(CardInput input) => new BasicCard
    {
        Answer = input.Answer.Trim()
    };

    protected override void ValidateTypeSpecific(CardInput input, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(input.Answer))
            errors.Add("Answer is required.");
        else if (input.Answer.Trim().Length > 1000)
            errors.Add("Answer cannot be longer than 1000 characters.");
    }
}
