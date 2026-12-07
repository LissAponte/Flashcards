# Pattern 3 (Structural): Composite

## In one sentence

The Composite pattern arranges objects in a **tree** and lets you treat a **single
object and a group of objects the same way**, through one shared interface.

## Why Composite fits a flashcard app

Students don't keep a flat pile of decks. They organize them the way courses are organized:

```
📁 CSC360
   📁 Week 1
      ▪ Design Patterns
      ▪ UML
   ▪ Final Exam Review
📁 Spanish
   ▪ Verbs
```

Two things then come up naturally:

1. **"Study everything for CSC360"**, not just one deck at a time.
2. **"How am I doing in CSC360?"**: total decks, total cards and accuracy for a whole folder,
   including folders inside it.

A folder can hold decks **and other folders** (a part-whole tree), and the user wants to
treat one deck and a whole folder the same way (study it, count it, check its accuracy).
That is exactly what Composite is for. It is a **Structural** pattern because it is about
**how objects are put together** into a larger structure (the library tree), not how they
are created or how they behave.

**Why not the others?**

| Pattern   | Why it was not chosen                                                                                                    |
|-----------|--------------------------------------------------------------------------------------------------------------------------|
| Decorator | Would wrap cards to add features (hints, timers). Cards are saved data objects, so wrappers would fight the JSON storage. |
| Adapter   | Needs an existing incompatible interface to adapt. The app doesn't have one; we'd have to invent it.                     |
| Facade    | `FlashcardService` already acts a bit like one, so it wouldn't show anything new.                                        |
| Proxy     | Lazy loading or access control isn't a real need for local JSON files.                                                   |
| Bridge / Flyweight | Solve problems (two changing dimensions / millions of objects) this app doesn't have.                           |

## Real-world analogy

**Folders and files on your computer.** Right-click a file and you see its size. Right-click a
folder and you also see a size: the folder adds up everything inside it, including sub-folders.
You don't need to know whether you clicked a file or a folder to ask "how big are you?"

- File = `Deck` (Leaf)
- Folder = `DeckFolder` (Composite)
- "How big are you?" = `TotalCards`, `DeckCount`, `Accuracy`, `GetAllCards()` (on `IStudyItem`)

## The four essential elements, and where they are

| Element                 | Required by the assignment                         | In this project                                                                                                     |
|-------------------------|----------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|
| **Component Interface** | Defines behavior for objects in the tree           | [`Models/IStudyItem.cs`](../src/Flashcards.Web/Models/IStudyItem.cs): `Name`, `Children`, `GetAllCards()`, `DeckCount`, `TotalCards`, `Accuracy` |
| **Leaf**                | An individual object                               | [`Models/Deck.cs`](../src/Flashcards.Web/Models/Deck.cs): holds cards, no children, answers with its own cards  |
| **Composite**           | Contains child components                          | [`Models/DeckFolder.cs`](../src/Flashcards.Web/Models/DeckFolder.cs): `Add()`/`Remove()` children, answers by asking its children |
| **Client**              | Uses the composite structure                       | [`Components/Shared/LibraryTree.razor`](../src/Flashcards.Web/Components/Shared/LibraryTree.razor) (draws the tree), [`Components/Pages/Study.razor`](../src/Flashcards.Web/Components/Pages/Study.razor) (studies any item), the folder view in [`Decks.razor`](../src/Flashcards.Web/Components/Pages/Decks.razor) |
| *(builds the tree)*     |                                                    | [`Services/FlashcardService.cs`](../src/Flashcards.Web/Services/FlashcardService.cs): `GetLibrary()`, `FindItem()`  |

Every one of these files has a `COMPOSITE PATTERN — <role>` comment.

```
                    «interface» IStudyItem  (Component)
             ┌─────────────────────────────────────────────┐
             │ Name, Children, DeckCount, TotalCards,      │
             │ Accuracy, GetAllCards()                     │
             └───────────────▲────────────────▲────────────┘
                             │                │
               Deck (Leaf)   │                │  DeckFolder (Composite)
          ┌──────────────────┴───┐    ┌───────┴──────────────────────────────┐
          │ Cards                │    │ - _children : List<IStudyItem> ◆─────┼──┐
          │ Children → empty     │    │ + Add(item) / Remove(item)           │  │ holds any
          │ TotalCards → Cards.  │    │ TotalCards → Σ child.TotalCards      │  │ IStudyItem
          │              Count   │    │ GetAllCards → children's cards       │  │ (decks OR
          └──────────────────────┘    └──────────────────────────────────────┘  │  folders)
                                                ▲───────────────────────────────┘
```

## How it works, step by step

1. **Saving stays simple.** Folders are saved flat in `folders.json` (each has a `ParentId`).
   Each deck has a `FolderId`. Nothing nested is written to disk.
2. **Building the tree.** `FlashcardService.GetLibrary()` creates a root `DeckFolder` ("All decks"),
   then calls `parent.Add(child)` for every folder and deck. Missing parents or loops in bad data
   go to the top level, so the tree can never break.
3. **Drawing the tree.** `LibraryTree.razor` draws one item and then **calls itself for each child**.
   A deck has no children, so the recursion stops there. A few lines draw any depth.
4. **Studying a folder.** The Study page loads `FindItem(id)` (deck *or* folder) and calls
   `item.GetAllCards()`. A deck returns its cards; a folder asks each child, and sub-folders ask
   theirs. One session then covers everything inside.
5. **Folder stats.** `TotalCards` and `DeckCount` are sums over the children. `Accuracy` is
   calculated from all cards inside, so a 50-card deck counts more than a 2-card deck.
6. **Deleting a folder** moves its decks and sub-folders up one level. Cards are never deleted by
   deleting a folder.

## How it improves the code

**Without the pattern**, every feature has to check "is this a deck or a folder?" and loop
through nested folders itself:

```csharp
// ❌ Without Composite: type checks + hand-written recursion in every page that needs cards or totals
List<Flashcard> CollectCards(object item)
{
    if (item is Deck deck) return deck.Cards;
    var folder = (Folder)item;
    var cards = new List<Flashcard>();
    foreach (var d in folder.Decks) cards.AddRange(d.Cards);
    foreach (var sub in folder.SubFolders) cards.AddRange(CollectCards(sub));   // …repeated for counts, accuracy, drawing
    return cards;
}
```

**With the pattern:**

```csharp
// ✅ With Composite: one call, same for a deck or a folder of any depth
_queue.Load(item.GetAllCards());
```

| Quality             | What improves                                                                                                                                                                  |
|---------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Flexibility**     | The Study page, the tree and the folder table work with *any* `IStudyItem`. "Study one deck" and "study a whole folder" are the same code path; folders can nest to any depth. |
| **Maintainability** | The rule for "how many cards / what accuracy" lives in one place per role (Leaf or Composite). The tree component is about 20 lines of markup and has no special cases for depth. |
| **Scalability**     | A new kind of item (for example a "smart folder" of all cards tagged `exam`) only has to implement `IStudyItem`. The tree, Study page and stats work with it immediately.     |
| **Simpler clients** | Pages call `GetAllCards()`, `TotalCards`, `Accuracy` and don't care what they're talking to. The only `IsFolder` checks are for an icon and a link.                            |
| **Testability**     | The tree can be built in a test in a few lines and checked at any depth (`StudyItemCompositeTests`). Service behavior (moving, deleting, reloading) is tested separately (`FolderServiceTests`). |

## Changes made to existing code (and why)

| Change                                                                      | Why                                                                                                                              |
|-----------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------|
| `Deck` now implements `IStudyItem` and has `FolderId`                       | A deck is the **Leaf**. `FolderId` records which folder it's in.                                                                  |
| `Deck.Accuracy` moved into a shared `StudyStats.AverageAccuracy()` helper   | So the Leaf and the Composite calculate accuracy the same way.                                                                   |
| New `folders.json` file                                                     | Folders need to be saved. They are stored flat (with `ParentId`), and the tree is rebuilt in memory.                              |
| `FlashcardService`: `GetLibrary`, `FindItem`, `GetFolderOptions`, `AddFolder`, `RenameFolder`, `DeleteFolder`, `MoveDeck`; `AddDeck` takes an optional folder | To build the tree and manage folders. |
| `RecordAnswer(cardId, correct)` no longer takes a deck id                   | A folder session mixes cards from many decks, so the card is found by its own id.                                                |
| Study page route is `/study/{ItemId}` and loads an `IStudyItem`             | So the same page studies a deck or a folder. Old `/study/{deckId}` links still work, because a deck id is an item id.            |
| `StudySession.DeckId/DeckName` can now hold a folder                        | Names kept the same so history saved before folders existed still loads. History's column is now "Deck / folder".               |
| Decks page: library tree, folder view, "New folder", folder picker, "Move to folder" | The UI for the new structure.                                                                                            |
| Sample data: a "CSC360 (sample)" folder with two sample decks               | So the demo has a folder to study right away. Only created on a first run; existing data is never changed.                       |
| Existing tests updated (`RecordAnswer` signature, seed now has a folder)    | To match the changes above.                                                                                                      |

## How it works with Patterns 1 and 2

- **Factory Method:** folders contain decks, decks contain `Flashcard` products of any type. A folder
  session mixes Basic, Multiple Choice and True/False cards with no extra code.
- **Strategy:** `GetAllCards()` gives the `StudyQueue` (Context) a list of cards, and any strategy
  orders it. "Hardest first" on a whole folder works straight away.

## Live demo (about 1.5 minutes of the 5)

1. **Show the tree.** On *Decks*, point at the Library: **All decks → CSC360 (sample) → two decks**,
   with card counts that add up at each level.
2. **Build a level.** Open *CSC360 (sample)*, create a folder **Week 1** (it defaults to "inside CSC360").
   Open *Structural Patterns (sample)* and change its **Folder** to *CSC360 (sample) / Week 1*.
   The tree updates, and Week 1 shows 3 cards while CSC360 still shows 9.
3. **Study a folder.** Open *CSC360 (sample)* and click **▶ Study all**. The session has all 9 cards
   from both decks, including the one in Week 1. Switch the order to *Hardest first* to show all
   three patterns working together.
4. **Code walkthrough.** Show these in order:
   - `IStudyItem.cs`: the shared interface
   - `Deck.cs`: Leaf, `Children` is empty, `TotalCards => Cards.Count`
   - `DeckFolder.cs`: Composite, `Add()`, `TotalCards => _children.Sum(c => c.TotalCards)`
   - `LibraryTree.razor`: the component calls itself for each child
   - `Study.razor`: `_queue.Load(_item.GetAllCards())`
5. **Tests.** Run `dotnet test` (54 pass). Point at `Composite_WorksAtAnyDepth`.

> To demo with fresh sample data without touching your real decks, run the app with a separate
> data folder: set `DataDirectory` (see README).

## Likely questions

- **"Why does the Leaf have a `Children` property?"** This is the *transparent* style of Composite:
  every item can be asked for its children, so the tree can be walked without type checks. A
  deck simply returns an empty list. `Add`/`Remove` are only on `DeckFolder` (the *safe* style),
  so you can't add a child to a deck by mistake. It mixes both styles on purpose.
- **"Is the tree saved like that?"** No. Folders and decks are saved flat with parent ids, which is
  simpler and safer. The Composite tree is built in memory when it's needed.
- **"Composite vs Decorator?"** Both use recursive composition. A **Decorator** wraps *one* object
  to add behavior. A **Composite** holds *many* children and combines their results.
