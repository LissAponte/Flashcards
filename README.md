# Flashcards

CSC360 final project: a flashcard study app in C# (ASP.NET Core Blazor, .NET 9) that demonstrates three design patterns.

## Description

Users can create decks of question/answer flashcards, study them one card at a time, mark
answers right or wrong, and see their progress over time. It builds on an earlier CSC160
flashcard app, rebuilt here with a cleaner structure, a test project, and room to grow.

## Design patterns

The final project shows one design pattern from each category.

| Category    | Pattern            | Where it's used                                                   | Write-up |
|-------------|--------------------|-------------------------------------------------------------------|----------|
| Creational  | **Factory Method** | Creating Basic, Multiple Choice and True/False flashcards         | [docs/01-factory-method.md](docs/01-factory-method.md) |
| Structural  | **Composite**      | Folders of decks: a folder can hold decks and other folders, and you can study a whole folder | [docs/03-composite.md](docs/03-composite.md) |
| Behavioral  | **Strategy**       | Choosing the study order: Shuffle, In order, Hardest first, Needs review first | [docs/02-strategy.md](docs/02-strategy.md) |

## Features

- **Folders:** organize decks into folders and sub-folders; see totals and accuracy for a whole folder; study a whole folder at once.
- **Decks:** create, edit, delete and move between folders; name, description, color.
- **Three card types:** Basic (flip and self-grade), Multiple Choice, True/False, each with difficulty and tags.
- **Study mode:** pick the order (Shuffle, In order, Hardest first, Needs review first); choice cards check your answer, and you can review missed cards at the end.
- **Search:** by text, card type, difficulty or tag.
- **History and dashboard:** past sessions, scores, accuracy, and cards by type.
- **Sample data:** on first run, the app creates a "CSC360 (sample)" folder with two sample decks covering every card type.

Data is saved as JSON in `%LOCALAPPDATA%\FlashcardsFinal\` (`decks.json`, `folders.json`, `sessions.json`).
To start over, delete that folder. To use a different folder (for example, to keep demo data
separate), set the `DataDirectory` setting in `appsettings.json` or as an environment variable.

## Project structure

```
Flashcards/
├── Flashcards.sln
├── docs/                          Design pattern write-ups
├── src/
│   └── Flashcards.Web/            Blazor Web App (.NET 9, interactive server)
│       ├── Components/
│       │   ├── Layout/            Top navigation
│       │   ├── Pages/             Dashboard, Decks, Study, Search, History
│       │   └── Shared/            Reusable components (LibraryTree = Composite client)
│       ├── Factories/             Factory Method: CardCreator + one creator per card type
│       ├── Strategies/            Strategy: IStudyOrderStrategy, 4 study orders, StudyQueue (context)
│       ├── Models/                Flashcard + card types (Factory Method products); IStudyItem, Deck, DeckFolder (Composite)
│       ├── Services/              FlashcardService (business logic)
│       ├── Data/                  JsonDataStore (saving/loading)
│       ├── Controllers/           (reserved for a future API)
│       └── Program.cs             Startup + dependency injection
└── tests/
    └── Flashcards.Tests/          xUnit tests (Factories/, Strategies/, Composite/, Services/)
```

## Future plans

- Optional: user accounts (login/register), a SQLite database, and a REST API in `Controllers/`.

## Running

Requires the .NET 9 SDK.

```
dotnet build
dotnet run --project src/Flashcards.Web
dotnet test
```
