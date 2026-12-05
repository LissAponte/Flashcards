# Flashcards

CSC360 final project: a flashcard study app written in C# with ASP.NET Core Blazor (.NET 9).

## Description

Users can create decks of question/answer flashcards, study them one card at a time, mark
answers right or wrong, and see their progress over time. It builds on an earlier CSC160
flashcard app, rebuilt here with a cleaner structure, a test project, and room to grow.

## Project structure

```
Flashcards/
├── Flashcards.sln
├── src/
│   └── Flashcards.Web/            Blazor Web App (interactive server rendering)
│       ├── Components/            UI ("Views")
│       │   ├── Layout/            Shared layout and navigation
│       │   └── Pages/             Home, Decks, Study, Search, History, Login, Register
│       ├── Controllers/           (planned) Web API endpoints for decks and cards
│       ├── Data/                  (planned) Data access / storage
│       ├── Models/                Flashcard, Deck, StudySession, UserAccount
│       ├── Services/              FlashcardService, UserService (business logic)
│       ├── wwwroot/               Static files (CSS, images, local data)
│       └── Program.cs             App startup and dependency injection
└── tests/
    └── Flashcards.Tests/          xUnit tests
        ├── Models/
        └── Services/
```

Files under `Models/`, `Services/`, and `Components/Pages/` are currently placeholders.

## Planned features

- **Accounts:** register and log in; each user has their own decks.
- **Decks:** create, rename, delete; color theme and description.
- **Cards:** question, answer, difficulty (Easy/Medium/Hard), tags.
- **Study mode:** flip cards, mark right/wrong, shuffle, filter by difficulty.
- **Search:** find cards by text or tag.
- **History:** past study sessions with score and duration; accuracy per card and deck.

## Implementation notes / future plans

- Start with JSON file storage (System.IO + System.Text.Json), then consider moving to a
  database (SQLite with Entity Framework Core) in `Data/`.
- Hash passwords (never store plain text).
- Register services with dependency injection in `Program.cs`.
- Use LINQ for searching, filtering, and statistics.
- Add unit tests for models and services as features are built.
- Optional: expose a small REST API through `Controllers/`.

## Running

Requires the .NET 9 SDK.

```
dotnet build
dotnet run --project src/Flashcards.Web
dotnet test
```
