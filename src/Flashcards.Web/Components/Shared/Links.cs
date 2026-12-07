using Flashcards.Web.Models;
using Flashcards.Web.Services;

namespace Flashcards.Web.Components.Shared;

/// <summary>URLs for library items, so every page links decks and folders the same way.</summary>
public static class Links
{
    public static string Open(IStudyItem item) =>
        !item.IsFolder ? $"/decks/{item.Id}"
        : item.Id == FlashcardService.RootId ? "/decks"
        : $"/decks/folder/{item.Id}";

    public static string Study(IStudyItem item) => $"/study/{item.Id}";
}
