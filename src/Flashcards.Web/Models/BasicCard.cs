namespace Flashcards.Web.Models;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE PRODUCT
//  A classic front/back card: the user flips it and grades themselves.
//  Created by: BasicCardCreator
// ============================================================================
public class BasicCard : Flashcard
{
    public override CardType Type => CardType.Basic;
    public override string TypeLabel => "Basic";

    // No choices: the Study page shows "Show Answer", then "Got it / Missed it".
    public override IReadOnlyList<string> GetChoices() => Array.Empty<string>();

    // Used if the answer is typed: ignores case and extra spaces.
    public override bool CheckAnswer(string response) =>
        Normalize(response) == Normalize(Answer);
}
