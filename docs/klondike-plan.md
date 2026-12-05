# Personal Solitaire: Menu and Klondike Plan

> **Status: complete.** All seven phases are built. This is the original design and is kept for history; some details changed during implementation (for example `Navigator` instead of `NavigationService`, catalog entries without factories). See [CLAUDE.md](../CLAUDE.md) for the current architecture.

## Goals
- A main menu that lists solitaire variants. Klondike is the first; others plug in later without changes to the shell.
- All game logic lives in `PersonalSolitaire.Core` (no WPF references) and is unit-tested.
- The WPF app is a thin MVVM layer over the Core model.

## Solution layout

```
src/PersonalSolitaire.Core/
  Cards/        Suit, Rank, CardColor, Card, Deck
  Piles/        PileKind, PileId, PileCard, Pile
  Games/        ISolitaireGame, GameDefinition, GameCatalog, Move, GameSnapshot
  Games/Klondike/  KlondikeGame, KlondikeOptions, KlondikeRules, KlondikeScoring
src/PersonalSolitaire/
  Navigation/   INavigationService, NavigationService
  ViewModels/   MainViewModel, MenuViewModel, GameTileViewModel,
                KlondikeViewModel, PileViewModel, CardViewModel
  Views/        MenuView, KlondikeView, WinOverlay
  Controls/     CardControl (vector-drawn card face and back), PileControl
  Services/     SettingsService (JSON in %AppData%)
tests/PersonalSolitaire.Tests/
  Cards/, Klondike/
```

## Model (Core)

### Cards
| Type | Shape | Notes |
|---|---|---|
| `Suit` | enum: Clubs, Diamonds, Hearts, Spades | |
| `Rank` | enum: Ace = 1 … King = 13 | Numeric values make "one higher/lower" checks simple. |
| `CardColor` | enum: Red, Black | Derived from the suit. Not called `Color`, to avoid clashing with WPF. |
| `Card` | `readonly record struct Card(Suit Suit, Rank Rank)` | Immutable. Has `Color` and `ToString()` like "Q♥". |
| `Deck` | static `CreateStandard()` → 52 cards; `Shuffle(IList<Card>, int seed)` | Fisher–Yates with a seeded `Random`, so deals are reproducible (for tests, "restart this deal", and sharing a deal number). |

Face-up/face-down belongs to where the card sits, not to the card itself.

### Piles
- `PileKind`: Stock, Waste, Foundation, Tableau (more kinds, such as FreeCell's cells, can be added later).
- `PileId(PileKind Kind, int Index)`: identifies a pile, for example Tableau 3.
- `PileCard(Card Card, bool IsFaceUp)`.
- `Pile`: id plus an ordered list of `PileCard` (index 0 = bottom). Exposes read-only views (`Cards`, `Top`, `Count`, `IsEmpty`) publicly. Only the game can change it, through internal methods.

### Game abstraction (shared by all variants)
```csharp
public interface ISolitaireGame
{
    GameDefinition Definition { get; }
    int Seed { get; }
    IReadOnlyList<Pile> Piles { get; }
    int Score { get; }
    int MoveCount { get; }
    bool IsWon { get; }
    bool CanUndo { get; }

    bool CanMove(PileId from, int cardCount, PileId to);
    bool TryMove(PileId from, int cardCount, PileId to);
    bool TryActivate(PileId pile);           // click on a pile: Klondike stock = draw / recycle
    bool TryAutoMoveToFoundation(PileId from); // double-click
    IEnumerable<Move> GetLegalMoves();       // hints, "no moves left", auto-complete
    void Undo();

    event EventHandler? StateChanged;
    event EventHandler? Won;
}
```
- `Move(PileId From, int CardCount, PileId To)`.
- `GameDefinition`: Id, Name, Description, and a factory `Func<int seed, object options, ISolitaireGame>`.
- `GameCatalog`: the list of registered definitions. The menu binds to this.
- **Undo** uses snapshots: before each change the game pushes a `GameSnapshot` (all pile contents plus score and counters) onto a stack. Undo pops one and restores it. With only 52 cards this is cheap, and much harder to get wrong than writing an inverse for every kind of move. Undo is unlimited.

### Klondike rules (`KlondikeGame`)
- **Deal:** 7 tableau piles. Pile *i* gets *i*+1 cards, and only the top one is face up. The other 24 cards go to the stock face down.
- **Stock:** clicking it moves 1 card (Draw 1) or 3 cards (Draw 3) face up onto the waste. When the stock is empty, clicking it turns the waste back over into the stock. Recycling is unlimited by default; `KlondikeOptions.MaxPasses` leaves room for Vegas rules.
- **Waste:** only the top card can be played.
- **Foundations (4):** a single card at a time, same suit, building up from Ace to King. Any empty foundation accepts an Ace. A foundation's top card may move back to the tableau.
- **Tableau (7):** build down in alternating colors. Any face-up run that is itself a valid sequence moves as a unit. An empty column accepts only a King, or a run starting with a King.
- **Flipping:** when a tableau's top card is face down after a move, it turns face up automatically. This is part of the same move, so one undo reverts both.
- **Win:** all 52 cards are on the foundations.
- **Auto-complete:** when the stock and waste are empty and every tableau card is face up, the game can play everything to the foundations.
- **Options:** `KlondikeOptions(int DrawCount = 1, int? MaxPasses = null, ScoringMode Scoring = Standard)`.

### Scoring (`KlondikeScoring`, standard Windows-style)
| Event | Points |
|---|---|
| Waste → Tableau | +5 |
| Waste → Foundation | +10 |
| Tableau → Foundation | +10 |
| Tableau card turned face up | +5 |
| Foundation → Tableau | −15 |
| Recycle waste (Draw 1 only) | −100 |

The score never goes below 0. Move count and elapsed time are tracked alongside it. The timer lives in the view model, not the model.

## View (WPF, MVVM)

### Shell and navigation
- `MainWindow` contains only a `ContentControl` bound to `MainViewModel.CurrentViewModel`.
- `DataTemplate`s in `App.xaml` map each view model type to its view (`MenuViewModel` → `MenuView`, `KlondikeViewModel` → `KlondikeView`).
- `NavigationService` swaps `CurrentViewModel`. No DI container to start with; view models are created in a small composition root in `App.xaml.cs`.

### Menu (`MenuView`)
- Title "Personal Solitaire", then a wrap panel of game tiles, one per `GameCatalog` entry: name, short description and a card-fan icon.
- Selecting a tile shows that game's options (Klondike: Draw 1 / Draw 3) and a **Play** button.
- A footer has **Exit**, with room later for Statistics and Settings.
- The last-used game and options are remembered by `SettingsService`.

### Klondike board (`KlondikeView`)
```
[ New ] [ Restart ] [ Undo ] [ Hint ]                [ Menu ]
┌────┐ ┌────┐          ┌────┐ ┌────┐ ┌────┐ ┌────┐
│Stk │ │Wst │          │ F1 │ │ F2 │ │ F3 │ │ F4 │
└────┘ └────┘          └────┘ └────┘ └────┘ └────┘
┌────┐ ┌────┐ ┌────┐ ┌────┐ ┌────┐ ┌────┐ ┌────┐
│ T1 │ │ T2 │ │ T3 │ │ T4 │ │ T5 │ │ T6 │ │ T7 │   (cards fanned down)
└────┘ └────┘ └────┘ └────┘ └────┘ └────┘ └────┘
Score: 0     Moves: 0     Time: 0:00
```
- The board is laid out at a fixed logical size inside a `Viewbox`, so it scales cleanly with the window.
- Each pile is an `ItemsControl` with a `Canvas` panel. Each card's vertical offset is computed: a tight fan for face-down cards, a wider one for face-up cards, and the last 3 cards fanned sideways for the Draw 3 waste.
- `CardControl` draws cards in XAML: a rounded rectangle with rank and suit glyphs (♠♥♦♣) in the corners and a large center pip, plus a patterned back. This needs no image assets, so there are no licensing questions. An image-based card set can replace it later.
- `PileViewModel` holds an `ObservableCollection<CardViewModel>`. After every model `StateChanged`, the view model updates its collections from the model, so the view never decides the rules itself.

### Interaction
1. **Click to move** (built first): click a face-up card to select it and the run above it (highlighted), then click a destination pile. An illegal target clears the selection.
2. **Double-click**: send the card to a foundation if that's legal.
3. **Drag and drop**: drag a card or run on an adorner layer, highlight valid drop targets while hovering, and snap back if the drop is illegal.
4. **Stock**: click to draw, or to recycle when empty.
5. **Keys**: Ctrl+Z undo, F2 new game, H hint, Esc back to menu (with a confirmation if a game is in progress).

### Win and end of game
- A win overlay shows the score, time and moves, with **Play again** and **Menu** buttons.
- When auto-complete is possible, an **Auto-finish** button appears.
- A "No more moves" notice appears when `GetLegalMoves()` is empty and the stock can't help.

## Persistence (`SettingsService`)
JSON saved in `%AppData%\PersonalSolitaire\settings.json`: last game, Klondike options, and window size. Statistics (games played and won, best score, best time) come in a later phase.

## Tests (xUnit, Core only)
- Deck: 52 unique cards; the same seed gives the same order; different seeds give different orders.
- Deal: tableau counts are 1 to 7, only top cards are face up, the stock has 24 cards, and no card appears twice anywhere.
- Each rule: foundation (Ace first, same suit, in order), tableau (alternating colors, descending, King only on an empty column, run moves), waste/stock in Draw 1 and Draw 3, recycling, and the pass limit.
- Auto-flip, and that undo reverts the move and the flip together.
- Scoring for each event, including the zero floor.
- Win detection and auto-complete. Tests can build a nearly finished game through an internal test-only constructor.

## Build phases
1. **Cards:** `Suit`, `Rank`, `Card`, `Deck`, with tests.
2. **Klondike engine:** piles, deal, every rule, undo, scoring, win and auto-complete, with tests.
3. **Shell and menu:** navigation, `MenuView` with a Klondike tile and options, and a placeholder game view.
4. **Board rendering:** `CardControl` and a static board drawn from a dealt game.
5. **Play:** click to move, double-click, stock, toolbar (New, Restart, Undo), and the status bar with a timer.
6. **Drag and drop**, the win overlay and auto-finish.
7. **Polish:** hints, settings persistence, statistics, card-move animations.

Each phase ends with a building app and passing tests, so it can be committed on its own.

## Defaults to confirm
- Draw 1 and Draw 3 are both offered, with Draw 1 as the default.
- Unlimited recycles; Vegas rules come later.
- Standard scoring is on.
- Cards are drawn in XAML, with no image assets.
- Click to move comes before drag and drop.
