namespace Flashcards.Web.Models;

// ============================================================================
//  FACTORY METHOD PATTERN — CONCRETE PRODUCT
//  A question with one correct answer and several wrong options.
//  Created by: MultipleChoiceCardCreator
// ============================================================================
public class MultipleChoiceCard : Flashcard
{
    /// <summary>Wrong answers. The correct one is stored in <see cref="Flashcard.Answer"/>.</summary>
    public List<string> WrongOptions { get; set; } = new();

    public override CardType Type => CardType.MultipleChoice;
    public override string TypeLabel => "Multiple Choice";

    // Correct answer + wrong options, shuffled so the answer isn't always first.
    public override IReadOnlyList<string> GetChoices() =>
        WrongOptions.Append(Answer).OrderBy(_ => Random.Shared.Next()).ToList();

    public override bool CheckAnswer(string response) =>
        Normalize(response) == Normalize(Answer);

    public override string? ExtraDetails => "Wrong options: " + string.Join(" · ", WrongOptions);

    // Also copy the wrong options back into the edit form.
    public override CardInput ToInput()
    {
        var input = base.ToInput();
        input.WrongOptionsText = string.Join(Environment.NewLine, WrongOptions);
        return input;
    }
}
