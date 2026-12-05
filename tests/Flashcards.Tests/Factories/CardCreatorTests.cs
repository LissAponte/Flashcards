using Flashcards.Web.Factories;
using Flashcards.Web.Models;

namespace Flashcards.Tests.Factories;

/// <summary>
/// Shows the Factory Method pattern working: each concrete creator returns
/// its own concrete product, and applies its own validation rules.
/// </summary>
public class CardCreatorTests
{
    // ───────── Each creator builds the right product ─────────

    [Fact]
    public void BasicCreator_CreatesBasicCard()
    {
        CardCreator creator = new BasicCardCreator();

        Flashcard card = creator.NewCard(new CardInput { Question = "Capital of France?", Answer = "Paris" });

        Assert.IsType<BasicCard>(card);
        Assert.Equal(CardType.Basic, card.Type);
        Assert.Empty(card.GetChoices());
    }

    [Fact]
    public void MultipleChoiceCreator_CreatesMultipleChoiceCard()
    {
        CardCreator creator = new MultipleChoiceCardCreator();

        Flashcard card = creator.NewCard(new CardInput
        {
            Type = CardType.MultipleChoice,
            Question = "2 + 2 = ?",
            Answer = "4",
            WrongOptionsText = "3\n5\n22"
        });

        var mc = Assert.IsType<MultipleChoiceCard>(card);
        Assert.Equal(new[] { "3", "5", "22" }, mc.WrongOptions);
        Assert.Equal(4, card.GetChoices().Count);
        Assert.Contains("4", card.GetChoices());
    }

    [Fact]
    public void TrueFalseCreator_CreatesTrueFalseCard_WithNormalizedAnswer()
    {
        CardCreator creator = new TrueFalseCardCreator();

        Flashcard card = creator.NewCard(new CardInput
        {
            Type = CardType.TrueFalse, Question = "The sky is green.", Answer = "false"
        });

        Assert.IsType<TrueFalseCard>(card);
        Assert.Equal("False", card.Answer);
        Assert.Equal(new[] { "True", "False" }, card.GetChoices());
    }

    // ───────── Shared steps in NewCard() run for every type ─────────

    [Theory]
    [InlineData(typeof(BasicCardCreator), "answer")]
    [InlineData(typeof(MultipleChoiceCardCreator), "answer")]
    [InlineData(typeof(TrueFalseCardCreator), "True")]
    public void EveryCreator_TrimsQuestion_AndCleansTags(Type creatorType, string answer)
    {
        var creator = (CardCreator)Activator.CreateInstance(creatorType)!;

        var card = creator.NewCard(new CardInput
        {
            Question = "   A question?  ",
            Answer = answer,
            WrongOptionsText = "wrong",
            Tags = "math,  Math , algebra",
            Difficulty = DifficultyLevel.Hard
        });

        Assert.Equal("A question?", card.Question);
        Assert.Equal("math, algebra", card.Tags);
        Assert.Equal(DifficultyLevel.Hard, card.Difficulty);
    }

    [Theory]
    [InlineData(typeof(BasicCardCreator))]
    [InlineData(typeof(MultipleChoiceCardCreator))]
    [InlineData(typeof(TrueFalseCardCreator))]
    public void EveryCreator_RejectsShortQuestion(Type creatorType)
    {
        var creator = (CardCreator)Activator.CreateInstance(creatorType)!;

        var ex = Assert.Throws<CardValidationException>(() =>
            creator.NewCard(new CardInput { Question = "Hi", Answer = "True", WrongOptionsText = "x" }));

        Assert.Contains(ex.Errors, e => e.Contains("at least 3 characters"));
    }

    // ───────── Type-specific rules live in each concrete creator ─────────

    [Fact]
    public void BasicCreator_RequiresAnswer()
    {
        var errors = new BasicCardCreator().Validate(new CardInput { Question = "What is C#?" });
        Assert.Contains("Answer is required.", errors);
    }

    [Fact]
    public void MultipleChoiceCreator_RequiresWrongOption()
    {
        var errors = new MultipleChoiceCardCreator().Validate(
            new CardInput { Question = "Pick one", Answer = "A" });
        Assert.Contains("Add at least one wrong option.", errors);
    }

    [Fact]
    public void MultipleChoiceCreator_RejectsWrongOptionEqualToAnswer()
    {
        var errors = new MultipleChoiceCardCreator().Validate(
            new CardInput { Question = "Pick one", Answer = "A", WrongOptionsText = "a\nB" });
        Assert.Contains(errors, e => e.Contains("same as the correct answer"));
    }

    [Fact]
    public void MultipleChoiceCreator_RejectsDuplicateWrongOptions()
    {
        var errors = new MultipleChoiceCardCreator().Validate(
            new CardInput { Question = "Pick one", Answer = "A", WrongOptionsText = "B\nb" });
        Assert.Contains("Wrong options must all be different.", errors);
    }

    [Fact]
    public void TrueFalseCreator_RejectsAnswerThatIsNotTrueOrFalse()
    {
        var errors = new TrueFalseCardCreator().Validate(
            new CardInput { Question = "Water is wet.", Answer = "maybe" });
        Assert.Contains("Answer must be True or False.", errors);
    }

    // ───────── Each product checks answers its own way ─────────

    [Fact]
    public void BasicCard_CheckAnswer_IgnoresCaseAndSpacing()
    {
        var card = new BasicCard { Answer = "New  York" };
        Assert.True(card.CheckAnswer("  new york "));
        Assert.False(card.CheckAnswer("Boston"));
    }

    [Fact]
    public void TrueFalseCard_CheckAnswer()
    {
        var card = new TrueFalseCard { Answer = "False" };
        Assert.True(card.CheckAnswer("false"));
        Assert.False(card.CheckAnswer("True"));
    }

    [Fact]
    public void Card_ToInput_RoundTripsThroughItsCreator()
    {
        var creator = new MultipleChoiceCardCreator();
        var original = creator.NewCard(new CardInput
        {
            Type = CardType.MultipleChoice, Question = "Largest planet?", Answer = "Jupiter",
            WrongOptionsText = "Mars\nEarth"
        });

        var copy = (MultipleChoiceCard)creator.NewCard(original.ToInput());

        Assert.Equal(original.Question, copy.Question);
        Assert.Equal(original.Answer, copy.Answer);
        Assert.Equal(new[] { "Mars", "Earth" }, copy.WrongOptions);
    }
}
