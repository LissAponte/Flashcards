# Pattern 1 (Creational): Factory Method

## In one sentence

The Factory Method pattern lets **subclasses decide which class to create**: the base
class defines *when* an object is made, and each subclass decides *what* gets made.

## Why Factory Method fits a flashcard app

The app has **three kinds of flashcard**, and each kind needs something different:

| Card type        | Extra data it needs                 | Validation rules                                        | How it's studied                      |
|------------------|-------------------------------------|---------------------------------------------------------|---------------------------------------|
| Basic            | none                                | answer required                                         | flip, then "Got it / Missed it"       |
| Multiple Choice  | a list of wrong options             | 1–5 wrong options, no duplicates, none equal the answer | pick from shuffled choices            |
| True / False     | none (answer is True or False)      | answer must be exactly True or False                    | pick True or False                    |

Creating a card is the step that varies, so this is a creation problem, which makes it a
**Creational** pattern. Factory Method gives each card type its own creator. That creator
knows how to build and validate that one type. The rest of the app just asks for "a card".

**Why not the others?**

| Pattern          | Why it was not chosen                                                                                       |
|------------------|-------------------------------------------------------------------------------------------------------------|
| Singleton        | Solves "only one instance", which isn't a real problem here; DI already shares the service.                 |
| Abstract Factory | Built for *families* of related objects (e.g. a card + its matching editor + its viewer). Too big for now.  |
| Builder          | Built for objects with many optional steps. A flashcard is small.                                           |
| Prototype        | Good for "duplicate a deck", but that is a minor feature. It is not the main problem in the app.            |

## Real-world analogy

A **bakery chain**. Every shop fills an order the same way: check the order, bake it, box
it, label it. But the *bake* step is different in the bread shop and the cake shop.

- `CardCreator.NewCard()` is the shared order process (validate → create → fill shared fields).
- `CreateCard()` is the *bake* step: each concrete creator does it its own way.
- The customer (the Study page) just gets "a baked good" (a `Flashcard`) and doesn't care which shop made it.

## The four essential elements, and where they are

| Element              | Required by the assignment                                     | In this project                                                                                   |
|----------------------|----------------------------------------------------------------|---------------------------------------------------------------------------------------------------|
| **Creator**          | Abstract class or interface that *defines* the factory method  | [`Factories/CardCreator.cs`](../src/Flashcards.Web/Factories/CardCreator.cs): `protected abstract Flashcard CreateCard(CardInput input)` |
| **Concrete Creator** | Implements the factory method and returns a product            | [`BasicCardCreator`](../src/Flashcards.Web/Factories/BasicCardCreator.cs), [`MultipleChoiceCardCreator`](../src/Flashcards.Web/Factories/MultipleChoiceCardCreator.cs), [`TrueFalseCardCreator`](../src/Flashcards.Web/Factories/TrueFalseCardCreator.cs) |
| **Product**          | Abstract class or interface defining the object type           | [`Models/Flashcard.cs`](../src/Flashcards.Web/Models/Flashcard.cs): abstract `Flashcard` with `GetChoices()`, `CheckAnswer()`, `TypeLabel` |
| **Concrete Product** | Implements the product                                          | [`BasicCard`](../src/Flashcards.Web/Models/BasicCard.cs), [`MultipleChoiceCard`](../src/Flashcards.Web/Models/MultipleChoiceCard.cs), [`TrueFalseCard`](../src/Flashcards.Web/Models/TrueFalseCard.cs) |
| *Client*             | (uses the creators)                                            | [`Services/FlashcardService.cs`](../src/Flashcards.Web/Services/FlashcardService.cs) (`AddCard`, `UpdateCard`, sample data) |

Every one of these files starts with a `FACTORY METHOD PATTERN — <role>` comment block.

```
            CardCreator  (Creator)                           Flashcard  (Product)
   ┌────────────────────────────────┐              ┌──────────────────────────────┐
   │ + NewCard(input): Flashcard    │──creates────▶│ + GetChoices()               │
   │ # CreateCard(input) «abstract» │              │ + CheckAnswer(response)      │
   │ # ValidateTypeSpecific(...)    │              │ + TypeLabel                  │
   └───────────────▲────────────────┘              └──────────────▲───────────────┘
                   │                                              │
     ┌─────────────┼──────────────────┐            ┌──────────────┼───────────────┐
 BasicCardCreator  MultipleChoice...  TrueFalse... BasicCard  MultipleChoiceCard  TrueFalseCard
 (Concrete Creators: override CreateCard)          (Concrete Products)
```

## How it works, step by step

1. On the Decks page, the user picks **Multiple Choice**, fills the form and clicks **Add card**.
2. The page calls `FlashcardService.AddCard(deckId, input)`. The page never builds a card itself.
3. The service looks up the creator for `input.Type` and calls `creator.NewCard(input)`.
4. `NewCard()` (in the abstract Creator) runs the **same steps for every type**:
   1. `Validate(input)`: the shared rules, then `ValidateTypeSpecific()` from the subclass
   2. **`CreateCard(input)`: the factory method.** `MultipleChoiceCardCreator` returns a `new MultipleChoiceCard { ... }`
   3. Fill in the shared fields (trimmed question, difficulty, cleaned tags, date)
5. The service gets back a `Flashcard` (the abstract type), saves it, and the page refreshes.
6. On the Study page, the app calls `card.GetChoices()` and `card.CheckAnswer(choice)`.
   Each card type answers in its own way, and the page never asks which type it has.

## How it improves the code

**Without the pattern** (roughly what a beginner would write), every place that makes or uses
a card needs a `switch` on the card type:

```csharp
// ❌ Without Factory Method: this switch gets copied into the service, the seed data, the edit form...
Flashcard card;
switch (input.Type)
{
    case CardType.Basic:          if (input.Answer == "") throw ...; card = new BasicCard { ... }; break;
    case CardType.MultipleChoice: if (wrong.Count == 0) throw ...;  card = new MultipleChoiceCard { ... }; break;
    case CardType.TrueFalse:      if (!bool.TryParse(...)) throw ...; card = new TrueFalseCard { ... }; break;
}
card.Question = input.Question.Trim();   // shared steps copied in every place too
```

**With the pattern:**

```csharp
// ✅ With Factory Method: one line, and it works for every card type, including future ones
Flashcard card = GetCreator(input.Type).NewCard(input);
```

| Quality             | What improves                                                                                                                                                         |
|---------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Flexibility**     | The Study, Search and Dashboard pages and `FlashcardService` only know the abstract `Flashcard`, so they work with any card type.                                     |
| **Maintainability** | Each card type's rules live in **one** class. To change the multiple-choice rules, you open `MultipleChoiceCardCreator.cs` and nothing else. The shared steps (trim, tags, dates) are written once in `NewCard()`. |
| **Scalability**     | Adding a card type is *additive* (Open/Closed Principle): new classes plus one line in `Program.cs`. No existing class has to change its logic. See below. |
| **Testability**     | Each creator can be tested on its own (`tests/.../Factories/CardCreatorTests.cs`). The service can be tested with only some creators registered.                     |
| **Safety**          | A card can only be added through a creator, so an invalid card (such as a True/False card whose answer is "maybe") never reaches the deck.                             |

### Adding a new card type (e.g. "Fill in the Blank")

1. `Models/FillInBlankCard.cs`: `class FillInBlankCard : Flashcard` (Concrete Product)
2. `Factories/FillInBlankCardCreator.cs`: `class FillInBlankCardCreator : CardCreator` (Concrete Creator)
3. `Program.cs`: `builder.Services.AddSingleton<CardCreator, FillInBlankCardCreator>();`
4. Add a value to the `CardType` enum and a `[JsonDerivedType]` line so it can be saved.

The **card-type dropdown, Dashboard "Cards by type" table, and Search filter update
automatically** because they're built from the registered creators. The Study page needs
**no changes**.

> Honest note: the Add/Edit card *form* still has a small `switch` to show the right input
> fields (a True/False dropdown vs. a wrong-options box). Each type really does need different
> inputs, so that one switch remains.

## Live demo (about 1.5 minutes of the 5)

1. **Show it working.** Run the app, open the sample deck, and switch the *Card type* dropdown.
   The form changes. Add a Multiple Choice card with **no** wrong options to show the creator's
   validation error, then add one or two wrong options and save it.
2. **Study.** Click **▶ Study** and go through a Basic card (flip), a Multiple Choice card and a
   True/False card. The same page handles all three.
3. **Code walkthrough.** Show these in order:
   - `CardCreator.cs`: point to `CreateCard` (the factory method) and the 3 steps in `NewCard`
   - `MultipleChoiceCardCreator.cs`: the override returns `new MultipleChoiceCard`, plus its own rules
   - `Flashcard.cs` → `MultipleChoiceCard.cs`: Product vs Concrete Product
   - `FlashcardService.AddCard`: the one line `GetCreator(input.Type).NewCard(input)`
   - `Program.cs`: the three `AddSingleton<CardCreator, ...>` lines ("to add a type, add a line here")
4. **Tests.** Run `dotnet test` (24 tests pass).

## Likely questions

- **"Isn't `GetCreator(type)` just a switch?"** It is a dictionary lookup that DI fills from the
  registered creators, so it never changes when a type is added. The *decision about which
  class to instantiate* is in the subclasses, which is the point of Factory Method.
- **"Is FlashcardService a Singleton?"** No. `AddSingleton` is a dependency-injection *lifetime*
  (one shared instance), not the Singleton pattern: its constructor is public and nothing
  stops another instance being made.
- **"Factory Method vs Simple Factory?"** A simple factory is one class with a `switch`.
  Factory Method uses **inheritance**: an abstract creator with a factory method that
  subclasses override.
