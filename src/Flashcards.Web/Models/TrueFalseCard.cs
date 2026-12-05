namespace Flashcards.Web.Models;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE PRODUCT
//  A statement the user marks as True or False.
//  Created by: TrueFalseCardCreator (which guarantees Answer is "True" or "False")
// ============================================================================
public class TrueFalseCard : Flashcard
{
    public override CardType Type => CardType.TrueFalse;
    public override string TypeLabel => "True / False";

    public override IReadOnlyList<string> GetChoices() => new[] { "True", "False" };

    public override bool CheckAnswer(string response) =>
        string.Equals(response?.Trim(), Answer, StringComparison.OrdinalIgnoreCase);
}
