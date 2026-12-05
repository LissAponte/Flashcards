namespace Flashcards.Web.Models;

/// <summary>The kinds of flashcard the app can create. Each value has its own creator.</summary>
public enum CardType
{
    Basic,
    MultipleChoice,
    TrueFalse
}

/// <summary>How hard the user thinks a card is.</summary>
public enum DifficultyLevel
{
    Easy,
    Medium,
    Hard
}
