# Pattern 2 (Behavioral): Strategy

## In one sentence

The Strategy pattern puts **each version of an algorithm in its own class** behind a
shared interface, so the object that uses it can **swap algorithms at runtime**
without changing its own code.

## Why Strategy fits a flashcard app

The order you study cards in changes how well you learn:

| Study order            | When it's useful                                              | Algorithm                                                                    |
|------------------------|---------------------------------------------------------------|------------------------------------------------------------------------------|
| **Shuffle**            | Everyday review, so you can't memorize the sequence           | Fisher–Yates random shuffle                                                  |
| **In order**           | First time through a new deck                                 | Sort by date added                                                           |
| **Hardest first**      | Short on time before a test                                   | Sort Hard → Medium → Easy, then lowest accuracy                              |
| **Needs review first** | Fixing weak spots                                             | Never-studied cards first, then lowest accuracy, then longest since reviewed |

That is **one task (put the cards in order) with several interchangeable algorithms**,
chosen by the user while the app is running. That is the problem Strategy solves.
It is a **Behavioral** pattern because it is about *how an object behaves* (how the study
session picks the next card) and how that behavior is assigned. It is not about how
objects are created or structured.

**Why not the others?**

| Pattern         | Why it was not chosen                                                                                              |
|-----------------|--------------------------------------------------------------------------------------------------------------------|
| State           | For behavior that changes as an object moves between states on its own. Here the *user* picks the behavior.       |
| Template Method | Uses inheritance to vary steps; you can't switch at runtime without creating a different object.                  |
| Observer        | For notifying listeners of changes. Useful, but it doesn't change what the user experiences in a visible way.     |
| Command         | Good for undo/redo of edits. A bigger change for less demo value.                                                 |
| Iterator        | `StudyQueue` does walk through cards, but the part that varies is the *order*, not how you step through it.        |

## Real-world analogy

A **GPS app**. You choose *fastest route*, *shortest route* or *avoid tolls*. The trip,
the map and the screen stay the same; only the route-picking algorithm changes, and you can
switch it mid-trip.

- The GPS app = `StudyQueue` (Context)
- "Route-picking algorithm" = `IStudyOrderStrategy` (Strategy interface)
- Fastest / shortest / no tolls = `Shuffle`, `InOrder`, `HardestFirst`, `NeedsReviewFirst` (Concrete Strategies)

## The three essential elements, and where they are

| Element               | Required by the assignment                 | In this project                                                                                                    |
|-----------------------|--------------------------------------------|--------------------------------------------------------------------------------------------------------------------|
| **Strategy Interface**| Defines the different algorithms           | [`Strategies/IStudyOrderStrategy.cs`](../src/Flashcards.Web/Strategies/IStudyOrderStrategy.cs): `IReadOnlyList<Flashcard> Order(IEnumerable<Flashcard> cards)` |
| **Concrete Strategy** | Implements a specific algorithm            | [`ShuffleStrategy`](../src/Flashcards.Web/Strategies/ShuffleStrategy.cs), [`InOrderStrategy`](../src/Flashcards.Web/Strategies/InOrderStrategy.cs), [`HardestFirstStrategy`](../src/Flashcards.Web/Strategies/HardestFirstStrategy.cs), [`NeedsReviewFirstStrategy`](../src/Flashcards.Web/Strategies/NeedsReviewFirstStrategy.cs) |
| **Context**           | Stores and applies strategies              | [`Strategies/StudyQueue.cs`](../src/Flashcards.Web/Strategies/StudyQueue.cs): holds `_strategy`, `SetStrategy()` swaps it, `Restart()` applies it |
| *Client*              | (chooses a strategy for the context)       | [`Components/Pages/Study.razor`](../src/Flashcards.Web/Components/Pages/Study.razor): the "Order" dropdown calls `_queue.SetStrategy(...)` |

Every one of these files starts with a `STRATEGY PATTERN — <role>` comment block.

```
   Study.razor (Client)
        │ picks a strategy from the "Order" dropdown
        ▼
   StudyQueue (Context)                         «interface» IStudyOrderStrategy
   ┌─────────────────────────────┐  has-a      ┌──────────────────────────────────┐
   │ - _strategy                 │────────────▶│ + Name, Description              │
   │ + SetStrategy(strategy)     │             │ + Order(cards): IReadOnlyList    │
   │ + Load(cards) / Restart()   │             └────────────────▲─────────────────┘
   │ + Current, MoveNext()       │                              │ implements
   └─────────────────────────────┘     ┌──────────────┬─────────┴───────┬──────────────────────┐
                                ShuffleStrategy  InOrderStrategy  HardestFirstStrategy  NeedsReviewFirstStrategy
```

## How it works, step by step

1. When the Study page opens, it creates `new StudyQueue(Strategies.First())`. Shuffle is the default.
2. `_queue.Load(deck.Cards)` → `Restart()` → **`_strategy.Order(cards)`**. The queue *delegates*
   the ordering to whatever strategy it holds.
3. The page shows `_queue.Current`, and **Next** calls `_queue.MoveNext()`.
4. The user picks **Hardest first** in the *Order* dropdown → `ChangeOrder()` →
   **`_queue.SetStrategy(new strategy)`**. The queue re-runs `Order()` with the new algorithm
   and starts again from the first card.
5. At the end, the session is saved with `OrderName`, so **History** shows which order was used.

## How it improves the code

**Without the pattern**, the Study page would contain every algorithm in one `switch`:

```csharp
// ❌ Without Strategy: every new order means editing this page, and it keeps growing
List<Flashcard> cards;
switch (selectedOrder)
{
    case "Shuffle":       cards = deck.Cards.OrderBy(_ => Random.Shared.Next()).ToList(); break;
    case "In order":      cards = deck.Cards.OrderBy(c => c.CreatedAt).ToList(); break;
    case "Hardest first": cards = deck.Cards.OrderByDescending(c => c.Difficulty)
                                            .ThenBy(c => c.AccuracyRate).ToList(); break;
    case "Needs review":  cards = deck.Cards.OrderBy(c => c.TimesReviewed > 0)
                                            .ThenBy(c => c.AccuracyRate)
                                            .ThenBy(c => c.LastReviewedAt ?? DateTime.MinValue).ToList(); break;
}
```

**With the pattern:**

```csharp
// ✅ With Strategy: the page just hands the queue a strategy
_queue.SetStrategy(strategy);
```

| Quality             | What improves                                                                                                                                                                  |
|---------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Flexibility**     | The order can be changed **at runtime**, mid-session, from a dropdown. The same `StudyQueue` works with any strategy.                                                         |
| **Maintainability** | Each algorithm is a small class of a few lines. To change how "Hardest first" works, you open `HardestFirstStrategy.cs` and nothing else. The Study page is shorter: its card-list and index code moved into `StudyQueue`. |
| **Scalability**     | A new order (e.g. "Tagged cards first") is **one new class plus one line in `Program.cs`** (Open/Closed Principle). The dropdown picks it up automatically, and the Study page and `StudyQueue` don't change. |
| **Testability**     | Each algorithm is tested alone with the same 4 cards (`StudyOrderStrategyTests`). The queue is tested with a fake strategy, which proves it has no ordering logic of its own (`StudyQueueTests`). Shuffle takes a seeded `Random`, so its test is repeatable. |
| **Single Responsibility** | The page handles the screen, `StudyQueue` handles position and progress, and each strategy handles only ordering.                                                     |

### Adding a new study order (e.g. "Tagged cards first")

1. `Strategies/TaggedFirstStrategy.cs`: `class TaggedFirstStrategy : IStudyOrderStrategy` with its `Order()` logic
2. `Program.cs`: `builder.Services.AddSingleton<IStudyOrderStrategy, TaggedFirstStrategy>();`

That's all. The "Order" dropdown lists it automatically.

## How it works with Pattern 1 (Factory Method)

The strategies receive a list of the abstract `Flashcard` *Product*. They sort Basic,
Multiple Choice and True/False cards the same way, because they only use shared fields
(difficulty, accuracy, dates). New card types from Pattern 1 work with every strategy,
and new strategies work with every card type. The two patterns don't depend on each other.

## Live demo (about 1.5 minutes of the 5)

1. **Show it working.** Open the sample deck and click **▶ Study**. Point at the *Order* dropdown
   (default **Shuffle**).
2. Switch to **Hardest first**. The first card is now a **Hard** card (see the badge), then Medium,
   then Easy. Switch to **In order**: the cards come in the order they were added.
3. Finish a session and open **History**. The *Order* column shows which strategy was used.
4. **Code walkthrough.** Show these in order:
   - `IStudyOrderStrategy.cs`: one method, `Order()`
   - `HardestFirstStrategy.cs`: a whole algorithm in 4 lines
   - `StudyQueue.cs`: `_strategy` field, `SetStrategy()`, and `Restart()` calling `_strategy.Order(...)`
   - `Study.razor` → `ChangeOrder()`: the client swaps the strategy
   - `Program.cs`: the four `AddSingleton<IStudyOrderStrategy, ...>` lines
5. **Tests.** Run `dotnet test` (38 pass). Point at `Queue_CallsWhateverStrategyItHolds`.

## Likely questions

- **"Strategy vs State?"** Both swap an object's behavior. In **State**, the object changes its
  own state as things happen. In **Strategy**, the *client* chooses the algorithm, as the user does with the dropdown.
- **"Strategy vs Template Method?"** Template Method varies steps through **inheritance** and is fixed
  when the object is created. Strategy uses **composition** (the queue *has a* strategy), so it can change at runtime.
- **"Why an interface and not an abstract class?"** The strategies share no code, only a contract.
  An interface is the lightest way to express that.
