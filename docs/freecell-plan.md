# Personal Solitaire: FreeCell Plan

> **Status: complete.** All four phases are built, with the defaults below. Some details changed during implementation: `CanPickUp`, `GetHint` and `IsStuck` became interface members; safe auto-play also runs right after the deal; a whole single-card column may be hinted into a cell; and "Can move N cards" is plain status-bar info (`InfoText`) rather than an alert. See [CLAUDE.md](../CLAUDE.md) for the current architecture.

## Goals
- Add **FreeCell** as a second game on the menu, with the same feel as Klondike: click-to-move, drag and drop, double-click, undo, hints, auto-finish, animations, statistics and remembered options.
- Pull the game-independent parts of the Klondike screen into shared code first, so FreeCell (and later games) reuse them instead of copying ~600 lines.
- Klondike must behave exactly as before. Its 175 existing tests are the safety net for the refactor.

## FreeCell rules

| Part | Rule |
|---|---|
| Deal | All 52 cards face up into **8 columns**, dealt left to right, row by row. Columns 1–4 get 7 cards, columns 5–8 get 6. No stock or waste. |
| Free cells (4) | Each holds any **one** card. |
| Foundations (4) | Build up by suit from Ace to King. Cards **cannot** come back off a foundation (standard FreeCell; Klondike allows it). |
| Tableau | Build down in alternating colors. **Any** card, or valid run, may go into an empty column (not only Kings). |
| Moving runs ("supermoves") | Officially one card moves at a time, but a run may move as a unit if there is enough free space to do it one card at a time: **max = (1 + empty free cells) × 2^(empty columns)**. When the destination is itself an empty column, it doesn't count: (1 + cells) × 2^(empty columns − 1). |
| Win | All 52 cards on the foundations. |
| Scoring | None. Track moves and time; bests are fastest time and fewest moves. |

**Safe auto-play** (an option, on by default) sends cards to the foundations automatically whenever no other card could ever need them. A card is safe when it can go to its foundation and either:
- its rank is 2 or lower, or
- both foundations of the opposite color have reached at least one rank below it (rank − 1).

Auto-play runs inside the same move, so one undo reverts the move and everything it auto-played, and all those cards slide together.

## Model (Core)

### Changes to shared types
- `PileKind.Cell` and `PileId.Cell(int index)`.
- `ISolitaireGame` gains one method: `bool CanPickUp(PileId pile, int index)`. It says whether the cards from `index` to the top may be picked up, for selection and dragging. Today that check is private to `KlondikeViewModel`; moving it into each game lets the shared screen code use it.
  - Klondike: same logic as today.
  - FreeCell: a valid run whose length is within the supermove limit for a non-empty destination.
- `ISolitaireGame` gains hint support: `Hint? GetHint()` and `bool IsStuck`. A `Hint` is either a `Move` or "activate this pile" (Klondike's stock).
  - `KlondikeGame` delegates to the existing `KlondikeHints`.
  - The view model stops calling `KlondikeHints` directly.

### New: `Games/FreeCell/`
| Type | Purpose |
|---|---|
| `FreeCellOptions(bool AutoPlaySafeCards = true)` | Option record, validated like `KlondikeOptions`. |
| `FreeCellRules` | Pure checks: foundation and tableau placement (reusing the same logic as `KlondikeRules`, or moving it to a shared `StandardRules`), `IsMovableRun`, `MaxMovableCards(emptyCells, emptyColumns, targetIsEmpty)`, `IsSafeToAutoPlay`. |
| `FreeCellGame : ISolitaireGame` | 4 cells, 4 foundations, 8 columns, deal from `Deck.CreateShuffled(seed)`. Snapshot undo as in Klondike. `TryAutoMoveToFoundation`, plus `TryMoveToFreeCell` for double-click. Safe auto-play after each move when the option is on. `CanActivate`/`TryActivate` always return false. `CanAutoComplete` is true when every column is in descending rank order. Internal test constructor taking a layout. |
| `FreeCellHints` | `FindBestMove` and `IsStuck`; details below. |

**Hint ranking:**
1. Card to a foundation.
2. Free cell to a column (frees a cell).
3. Column to column, when it uncovers a card that isn't already sitting on its natural next-higher card. Bonus the lower the uncovered card's rank.
4. Part of a column into an empty column.
5. Column to free cell (last resort).

Never suggested:
- moves between free cells;
- moving an entire column into an empty column;
- moving a run whose base already sits on a matching higher card.

**Stuck** means no legal move remains except those pointless ones.

**Deal numbers:** use the existing seed and `DeckRandom` system, so "Deal #12345" and Restart work as in Klondike. (Optional later: classic numbered deals 1–32000 using the widely published deal algorithm, so specific numbered deals can be looked up and replayed. Not part of this plan.)

### Core tests (`tests/.../FreeCell/`, with a `FreeCellBuilder` using the same card notation)
- **Deal:** 8 columns of 7,7,7,7,6,6,6,6; all face up; 52 unique cards; same seed gives the same deal.
- **Cells:** one card each; any card fits an empty cell; nothing goes onto an occupied cell.
- **Foundations:** an Ace first, then the same suit in order; nothing comes back off.
- **Tableau:** alternating colors, descending; any card goes into an empty column.
- **Supermove limits** at each combination of free cells and empty columns, including an empty destination column.
- **Safe auto-play:** it fires when it should, doesn't fire when an opposite-color card could still need it, chains, and is one undo step together with the triggering move. It is off when the option is off.
- **Other:** undo, win detection and the `Won` event, auto-complete, hint ranking and exclusions, stuck detection, and that every hint is a legal move.

## App

### Phase-2 refactor: shared screen code
Today `KlondikeViewModel` (~650 lines) and `KlondikeView` hold the selection, drag, hint display, timer, statistics, auto-finish and animation logic. Almost none of it is Klondike-specific, and Klondike references are confined to `KlondikeViewModel`, `PileViewModel` (card size) and `KlondikeView.xaml` (card size).

| New shared type | Taken from |
|---|---|
| `CardMetrics` (CardWidth 100, CardHeight 140, FaceUpOffset…) | Constants now in `KlondikeLayout` and used by `PileViewModel` and the XAML |
| `IBoardLayout`: `BoardWidth`, `BoardHeight`, `AllPiles`, `PilePosition(PileId)`, `CardOffsets(Pile)`, plus shared helpers for fanned columns (including squeezing long ones) | `KlondikeLayout`, which becomes one implementation |
| `CardGameViewModel` (abstract), working against `ISolitaireGame` and `IBoardLayout` | Everything generic in `KlondikeViewModel`: `Piles`, `Refresh` with animation offsets and ZIndex, selection, drag, hints, Undo/Restart/New game, timer, auto-finish, win and statistics recording, status message |
| `CardGameView` (UserControl) | `KlondikeView.xaml` and its code-behind, unchanged in behavior: toolbar, board, drag layer, status bar, win overlay. Both game view models map to it in App.xaml. |

Each game's view model supplies only:
- creating a new game from a seed;
- the screen title and statistics key;
- empty-slot labels;
- what double-click does and what a pile click does;
- the deal animation's starting point and order.

`KlondikeViewModel` shrinks to these overrides. `KlondikeTileViewModel` and the menu don't change.

**Done when:** all existing tests pass unchanged (only type names in test helpers may change), and a screenshot pass of Klondike (deal, click, drag, hint, win screen) looks the same as now.

### FreeCell screen
- **`FreeCellLayout`:** 8 columns, so the board is 980 units wide.
  - Top row: free cells above columns 1–4 and foundations above columns 5–8.
  - All cards are face up, so columns fan at the face-up step and squeeze when long. A column can reach 19 cards.
  - Board height about 700.
- **`FreeCellViewModel : CardGameViewModel`:**
  - Double-click sends a card to a foundation, or failing that to an empty free cell.
  - Clicking an empty free cell with a selection moves the card there.
  - Slot labels: "A" on foundations; cells and columns blank.
  - The deal animation starts from a point above the board, centered, in deal order.
  - The status line shows how many cards can move at once, for example "Can move 4 cards". This helps players understand supermoves.
- **`FreeCellTileViewModel`:** an "Auto-play safe cards to foundations" checkbox, remembered in settings (`FreeCellAutoPlay`). The statistics line has no score; it shows best time and fewest moves.
- **Registration:**
  - `GameCatalog.FreeCell` (id `freecell`, with a one-sentence description) added to `All`;
  - `GameTiles.Factories`;
  - an options DataTemplate in `MenuView.xaml`;
  - a screen DataTemplate in `App.xaml`.
- **Statistics key:** `freecell`. Auto-play doesn't change difficulty enough to split statistics.

### App tests
- Generic screen behavior keeps its current tests, which now run through `KlondikeViewModel` on the shared base.
- New FreeCell view-model tests:
  - click and drag into a cell, a foundation and an empty column;
  - a drag beyond the supermove limit is refused;
  - double-click goes to a foundation, then to a cell;
  - auto-play cards slide together and undo in one step;
  - hint highlighting;
  - stats key and win recording;
  - the remembered auto-play setting.

## Build phases
1. **FreeCell engine (Core):** `PileKind.Cell`, rules, game, safe auto-play, hints and stuck detection, plus `CanPickUp`, `GetHint` and `IsStuck` on `ISolitaireGame` (Klondike implements them by moving existing code). Tests.
2. **Shared screen refactor:** `CardMetrics`, `IBoardLayout`, `CardGameViewModel` and `CardGameView`, with Klondike moved onto them. No behavior change; all tests pass; Klondike screenshot check.
3. **FreeCell screen:** layout, view model, tile and options, registration, view-model tests. Playable from the menu.
4. **Polish and check:** the deal animation, auto-play and auto-finish pacing, statistics on the menu and win screen, the "can move N cards" status. A screenshot pass of both games. Update CLAUDE.md (new game, shared base, how to add the next game).

Each phase ends with a clean build and passing tests, so it can be committed on its own.

## Defaults to confirm
- **Safe auto-play** on by default, with a menu checkbox to turn it off.
- **Always 4 free cells.** A harder 1–3 cell option could come later.
- **No scoring;** time and fewest moves only.
- **Cards can't leave the foundations** (standard FreeCell).
- **Our own deal numbers** (same system as Klondike) instead of classic numbered deals.
- **Supermoves allowed** (runs move as a unit within the limit), not strict one-card-at-a-time.
