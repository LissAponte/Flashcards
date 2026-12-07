# Flashcards

**CSC360 Final Project.** A flashcard study app in C# (ASP.NET Core Blazor, .NET 9) that
demonstrates three design patterns, one from each category:

| Category       | Pattern            | What it does in the app                                                                 | Write-up |
|----------------|--------------------|-----------------------------------------------------------------------------------------|----------|
| **Creational** | **Factory Method** | Creates the three kinds of flashcard: Basic, Multiple Choice and True/False             | [docs/01-factory-method.md](docs/01-factory-method.md) |
| **Behavioral** | **Strategy**       | Chooses the study order: Shuffle, In order, Hardest first, Needs review first           | [docs/02-strategy.md](docs/02-strategy.md) |
| **Structural** | **Composite**      | Organizes decks into folders; a whole folder can be studied like a single deck          | [docs/03-composite.md](docs/03-composite.md) |

Each write-up explains why the pattern was chosen, where every essential element is in the
code, how the pattern improves the app, a demo script and answers to likely questions.
Every class that plays a role in a pattern starts with a comment such as
`FACTORY METHOD PATTERN — CONCRETE CREATOR`.

---

## What the app does

Users build decks of flashcards, organize them into folders, study them in different orders,
and track their progress.

- **Three card types:**
  - **Basic:** flip the card and grade yourself
  - **Multiple Choice:** pick the right answer from shuffled options
  - **True/False:** mark a statement true or false
- **Every card has** a difficulty (Easy, Medium, Hard) and tags.
- **Folders:** folders can hold decks and other folders, to any depth. Each folder shows its total decks, cards and accuracy.
- **Study mode:**
  - study one deck or a whole folder
  - choose the order, and switch it mid-session
  - choice cards check your answer
  - missed cards are listed at the end
- **Search:** by text, card type, difficulty or tag.
- **Dashboard and History:** totals, accuracy, cards by type, and every past session with its score and the order used.
- **Sample data:** the first time the app runs, it creates a **CSC360 (sample)** folder with two decks covering every card type, ready for a demo.

---

## The three design patterns

### 1. Factory Method (Creational): creating flashcards

**Why:** each card type needs different data, different validation and a different way of
checking an answer. The step that varies is how a card is *created*, so each type gets its own creator.

**Analogy:** a bakery chain. Every shop fills an order the same way, but the bread shop and the
cake shop each do the "bake" step differently.

| Element          | Code |
|------------------|------|
| Creator          | [`Factories/CardCreator.cs`](src/Flashcards.Web/Factories/CardCreator.cs): defines the factory method `CreateCard()`, used inside `NewCard()` |
| Concrete Creator | [`BasicCardCreator`](src/Flashcards.Web/Factories/BasicCardCreator.cs), [`MultipleChoiceCardCreator`](src/Flashcards.Web/Factories/MultipleChoiceCardCreator.cs), [`TrueFalseCardCreator`](src/Flashcards.Web/Factories/TrueFalseCardCreator.cs) |
| Product          | [`Models/Flashcard.cs`](src/Flashcards.Web/Models/Flashcard.cs): abstract, with `GetChoices()` and `CheckAnswer()` |
| Concrete Product | [`BasicCard`](src/Flashcards.Web/Models/BasicCard.cs), [`MultipleChoiceCard`](src/Flashcards.Web/Models/MultipleChoiceCard.cs), [`TrueFalseCard`](src/Flashcards.Web/Models/TrueFalseCard.cs) |

**Improvement:** a card-type `switch` that would otherwise be copied around the app becomes
`GetCreator(input.Type).NewCard(input)`. The Study, Search and Dashboard pages never check
which card type they have. Adding a new card type means adding two classes plus one line in `Program.cs`.

### 2. Strategy (Behavioral): choosing the study order

**Why:** putting cards in order for a session can be done several ways (random, by date, hardest first,
weakest first), and the user picks one while the app is running.

**Analogy:** a GPS app. You pick "fastest", "shortest" or "avoid tolls", and the trip and the screen stay the same.

| Element            | Code |
|--------------------|------|
| Strategy Interface | [`Strategies/IStudyOrderStrategy.cs`](src/Flashcards.Web/Strategies/IStudyOrderStrategy.cs): `Order(cards)` |
| Concrete Strategy  | [`ShuffleStrategy`](src/Flashcards.Web/Strategies/ShuffleStrategy.cs), [`InOrderStrategy`](src/Flashcards.Web/Strategies/InOrderStrategy.cs), [`HardestFirstStrategy`](src/Flashcards.Web/Strategies/HardestFirstStrategy.cs), [`NeedsReviewFirstStrategy`](src/Flashcards.Web/Strategies/NeedsReviewFirstStrategy.cs) |
| Context            | [`Strategies/StudyQueue.cs`](src/Flashcards.Web/Strategies/StudyQueue.cs): stores the strategy, `SetStrategy()` swaps it at runtime |

**Improvement:** the order can be changed at runtime from a dropdown. Each algorithm is a small,
separate class that can be tested on its own. A new study order is one class plus one line in `Program.cs`.

### 3. Composite (Structural): folders of decks

**Why:** students organize decks as a tree (course → unit → deck) and want to study or check
progress for a whole folder. A folder holding decks *and* folders is a part-whole tree, and Composite
lets one deck and a whole folder be treated the same way.

**Analogy:** folders and files on a computer. A file knows its size; a folder adds up everything inside it.

| Element             | Code |
|---------------------|------|
| Component Interface | [`Models/IStudyItem.cs`](src/Flashcards.Web/Models/IStudyItem.cs): `Children`, `GetAllCards()`, `DeckCount`, `TotalCards`, `Accuracy` |
| Leaf                | [`Models/Deck.cs`](src/Flashcards.Web/Models/Deck.cs): no children, answers using its own cards |
| Composite           | [`Models/DeckFolder.cs`](src/Flashcards.Web/Models/DeckFolder.cs): `Add()`/`Remove()` children, answers by combining its children's answers |
| Client              | [`Components/Shared/LibraryTree.razor`](src/Flashcards.Web/Components/Shared/LibraryTree.razor) (draws the tree recursively), [`Components/Pages/Study.razor`](src/Flashcards.Web/Components/Pages/Study.razor) (studies any item) |

**Improvement:** studying a deck or a whole folder is the same call, `item.GetAllCards()`. Totals and
accuracy work at any depth with no extra code, and the tree component has no special cases for nesting.

### How the three patterns work together

A study session uses all three:

```
Composite                         Strategy                               Factory Method
folder.GetAllCards()   ──▶   StudyQueue orders them with the     ──▶   each card (Basic / MC / T-F)
(cards from every deck          chosen IStudyOrderStrategy               shows its own choices and
 in the folder tree)                                                     checks its own answer
```

None of the patterns depends on the others' concrete classes. For example, a new card type works with
every study order and inside every folder, without changing either pattern.

---

## Getting started

**Requirements:** the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).
Visual Studio 2022 (17.12 or later) is optional.

**Run the app** (from the repository folder):

```powershell
dotnet run --project src/Flashcards.Web
```

Then open <http://localhost:5108>. In Visual Studio, open `Flashcards.sln` and press **F5**.

**Run the tests:**

```powershell
dotnet test
```

**Build only:**

```powershell
dotnet build
```

> If a build fails with "file is locked by Flashcards.Web", a copy of the app is still running.
> Stop it first.

### Where data is saved

Data is saved as JSON in `%LOCALAPPDATA%\FlashcardsFinal\`:

| File            | Contains |
|-----------------|----------|
| `decks.json`    | Decks and their cards (each card is saved with its type, e.g. `"$type": "multipleChoice"`) |
| `folders.json`  | Folders, each with its parent folder's id |
| `sessions.json` | Study history |

- **To start over** with the sample data, delete that folder.
- **To use a different folder**, set `DataDirectory` (see the next section).

### Running a clean demo

To present with fresh sample data without touching your real decks, run the app with its own data folder:

```powershell
$env:DataDirectory = "$env:TEMP\flashcards-demo"; dotnet run --project src/Flashcards.Web
```

Delete `%TEMP%\flashcards-demo` afterwards to reset it. You can also set `"DataDirectory"` in
`src/Flashcards.Web/appsettings.json`.

---

## Presentation outline (5 minutes)

| Time      | What to show |
|-----------|--------------|
| 0:00–0:30 | **Intro:** the app, and the three patterns (one per category) with a one-line reason each. |
| 0:30–1:45 | **Factory Method:** add a Multiple Choice card (show the validation error, then save it). Walk through `CardCreator` → `MultipleChoiceCardCreator` → `FlashcardService.AddCard` → `Program.cs`. |
| 1:45–3:00 | **Strategy:** in Study, switch *Order* to *Hardest first* (Hard cards come first). Walk through `IStudyOrderStrategy` → `HardestFirstStrategy` → `StudyQueue.SetStrategy` → `Program.cs`. |
| 3:00–4:15 | **Composite:** create a *Week 1* folder inside *CSC360 (sample)*, move a deck into it, then **Study all** on CSC360 (all 9 cards). Walk through `IStudyItem` → `Deck` → `DeckFolder` → `LibraryTree.razor`. |
| 4:15–5:00 | **Wrap-up:** run `dotnet test` (54 passing), and point out how the three patterns work together in one study session. |

Each write-up in `docs/` has a more detailed script and answers to likely questions.

---

## Tests

54 xUnit tests in `tests/Flashcards.Tests`:

| Folder        | Test file                         | What it checks |
|---------------|-----------------------------------|----------------|
| `Factories/`  | `CardCreatorTests.cs`             | Each creator builds the right card type, shared and type-specific validation, answer checking |
| `Strategies/` | `StudyOrderStrategyTests.cs`      | Each study order sorts the same cards correctly; shuffle is repeatable with a seed |
| `Strategies/` | `StudyQueueTests.cs`              | The context applies, and swaps, whatever strategy it holds |
| `Composite/`  | `StudyItemCompositeTests.cs`      | Decks and folders answer the same questions; totals and accuracy at any depth |
| `Services/`   | `FlashcardServiceTests.cs`        | Adding/editing cards through the creators, saving and reloading, search |
| `Services/`   | `FolderServiceTests.cs`           | Building the folder tree, moving decks, deleting folders without losing cards |

---

## Project structure

```
Flashcards/
├── Flashcards.sln
├── README.md
├── docs/                              Design pattern write-ups (01 Factory Method, 02 Strategy, 03 Composite)
├── src/
│   └── Flashcards.Web/                Blazor Web App (.NET 9, interactive server rendering)
│       ├── Program.cs                 Startup; registers card creators and study strategies
│       ├── Factories/                 FACTORY METHOD: CardCreator + one creator per card type
│       ├── Strategies/                STRATEGY: IStudyOrderStrategy, 4 study orders, StudyQueue (context)
│       ├── Models/                    Flashcard + card types (Factory Method products)
│       │                              IStudyItem, Deck, DeckFolder (Composite)
│       │                              CardInput, CardType, StudySession
│       ├── Services/                  FlashcardService: decks, cards, folders, study results, search, stats
│       ├── Data/                      JsonDataStore: saving and loading JSON files
│       ├── Components/
│       │   ├── Layout/                Top navigation bar
│       │   ├── Pages/                 Dashboard, Decks, Study, Search, History
│       │   └── Shared/                LibraryTree (Composite client), CardTypeBadge, Links
│       ├── Controllers/               (empty, reserved for a future REST API)
│       └── wwwroot/                   CSS
└── tests/
    └── Flashcards.Tests/              xUnit tests: Factories/, Strategies/, Composite/, Services/
```

---

## Future ideas

- User accounts (login and registration), so each user has their own library.
- A SQLite database (Entity Framework Core) instead of JSON files. Only `Data/JsonDataStore` would change.
- A REST API in `Controllers/`.
- More card types (e.g. Fill in the Blank) and study orders (e.g. "Tagged cards first"). The patterns
  make each of these a new class plus one line in `Program.cs`.
