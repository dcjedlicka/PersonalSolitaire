# Personal Solitaire: Spider Plan

> **Status: complete.** All four phases are built. See [CLAUDE.md](../CLAUDE.md) for the current architecture. Phase 4 also fixed two things outside Spider: cards waiting their turn in any deal showed face up at the deal origin (now hidden until they move), and the menu now fits three tiles on a row and scrolls in short windows. In phase 3 the base class gained three hooks: `ActivationArrivalDelay` (staggers a stock deal), `ActivationRefusedMessage` (explains a refused deal), and `DoubleClickMovesRuns` with `TryDoubleClickMove(pile, cardCount)` (double-click on a run). Changes from the plan made while building phase 2:
> - The stock may deal with an empty column when there are fewer than 10 cards on the columns, since every column could never be filled.
> - A completed run is turned over onto its foundation, Ace at the bottom and King on top.
> - The double-click destination lives in the game (`FindBestColumn`, `TryMoveToBestColumn`), so the view model only calls it.
> - Hints never suggest a move that brings back an earlier position (checked against the undo history). An off-suit move or a split into an empty column is suggested only when the uncovered card then leads to a same-suit join. While empty columns block the deal, moves that empty a column are suggested only if they complete a run. A test follows hints through 45 deals and checks that no position repeats. See [CLAUDE.md](../CLAUDE.md) for the current architecture this plan builds on.

## Goals
- Add **Spider** as a third game on the menu, with the same feel as Klondike and FreeCell: click-to-move, drag and drop, double-click, undo, hints, animations, statistics and remembered options.
- Offer the usual difficulty choice: **1, 2 or 4 suits**.
- Solve the one structural problem Spider brings: it uses **two decks**, so a `Card` value is no longer unique on the board. Do it without changing Klondike or FreeCell deals or behavior.
- Reuse `CardGameViewModel`, `CardGameView` and `CardControl` as they are, adding small override hooks to the base only where Spider needs them.

## Spider rules

| Part | Rule |
|---|---|
| Cards | 104 cards (two decks' worth). **1 suit:** eight sets of Spades. **2 suits:** four sets each of Spades and Hearts. **4 suits:** two full decks. |
| Deal | **10 columns.** Columns 1–4 get 6 cards, columns 5–10 get 5 (54 cards). Only the top card of each column is face up. The other 50 cards form the stock. |
| Stock | Clicking it deals **one card face up onto every column** (10 cards), so there are 5 deals. A deal isn't allowed while any column is empty. |
| Building | Any card may go onto a card **one rank higher, of any suit**. Any card or run may go into an empty column. |
| Moving runs | A group of cards may be picked up only if it is a descending run **of one suit**. There is no supermove limit. |
| Face-down cards | When a face-down card is left on top of a column, it turns face up automatically (as in Klondike). |
| Completed suits | A full **King-to-Ace run of one suit** on top of a column is removed to the next empty foundation automatically. There are 8 foundations. |
| Win | All 8 runs completed (all 104 cards on the foundations). |
| Scoring | Start at 500. −1 per move (each stock deal counts as a move). +100 per completed run. Never below 0, as in Klondike. Bests: score, time and moves. |

Auto-flip and run completion happen inside the move that causes them, so one undo reverts all of it. Stock deals are undoable too.

## Model (Core)

### Changes to shared types
- **Card identity across decks.** Add an init-only property `Card.Copy` (`byte`, default 0) that tells apart cards with the same suit and rank. It is not a positional parameter, so `new Card(suit, rank)` and every existing call keep working. Klondike and FreeCell cards all have `Copy = 0`, so their deals, equality and tests are unchanged. `ToString()` stays as it is (copies look the same).
  - Why here and not in the view: `CardGameViewModel._lastPositions` and the foundation stagger are keyed on `Card`. Making cards distinct fixes both with no view-model change. The alternative, an id on `PileCard`, would have to be carried through every `Pile` operation and snapshot.
  - Rule checks never compare whole cards, only suit, rank and color, so `Copy` can't affect legality.
- **`Deck.CreateSpider(int suitCount)`** and **`Deck.CreateSpiderShuffled(int suitCount, int seed)`**: the 104 cards in a fixed order (Copy 0..n assigned per suit and rank), shuffled with the existing `Shuffle` and `DeckRandom`. `CreateStandard`, `CreateShuffled` and the shuffle itself don't change, so `Deal_numbers_are_stable_across_versions` still pins Klondike/FreeCell deal #1. Add a matching pinned test for Spider deal #1 (each suit count).
- No new `PileKind`: Spider uses `Stock`, `Foundation` and `Tableau`.
- Possibly a shared `StandardRules.BuildsDown(card, onto)` (rank − 1, any suit) if it reads better than a Spider-only check.

### New: `Games/Spider/`
| Type | Purpose |
|---|---|
| `SpiderOptions(int SuitCount = 1)` | Option record; validates 1, 2 or 4. |
| `SpiderRules` | Pure checks: `CanPlaceOnTableau` (empty, or one rank higher any suit), `IsMovableRun` (face up, descending, one suit), `IsCompleteRun` (top 13 cards are K..A of one suit, all face up). Constants: `TableauCount = 10`, `FoundationCount = 8`, `DealSize = 10`. |
| `SpiderGame : ISolitaireGame` | Deal as above. Snapshot undo (piles + Score + MoveCount). `CanPickUp` uses `IsMovableRun`. `CanMove`/`TryMove` to tableau only (players never move cards to a foundation themselves). After a move: auto-flip, then remove a completed run if one is on top of the source or destination column (then auto-flip again). `CanActivate`/`TryActivate(Stock)` deal 10 cards when the stock isn't empty and no column is empty; each dealt card can complete a run, so check every column after a deal. `TryAutoMoveToFoundation` returns false (completed runs leave on their own). `CanAutoComplete` is false and `AutoCompleteStep` returns false, so the Auto-finish button never appears. Extra read-only properties for the view: `DealsLeft`, `HasEmptyColumn`. Internal test constructor taking options and a layout, as the other games have. |
| `SpiderHints` | `FindBestMove` and `IsStuck`; details below. |

**Hint ranking** (higher first):
1. A move that completes a King-to-Ace run (400).
2. A move that uncovers a face-down card (300 + the number of face-down cards under it, like Klondike: dig into the deepest column first).
3. A move that joins a run to a card of the **same suit**, when it isn't already on one (200 + run length).
4. A move that empties a column (150).
5. A move onto a different-suit card that uncovers a face-up card which can then go somewhere useful, or helps build same suit (100).
6. Part of a column into an empty column (50), preferring the move that leaves a same-suit pair on top.

Never suggested:
- moving a run that already sits on a card one rank higher **of the same suit**;
- moving a run from one off-suit parent to another off-suit parent when nothing is uncovered;
- moving a whole column into an empty column.

If no move scores, the hint is the stock (when a deal is allowed). If the stock has cards but a column is empty, the hint is a move that fills the empty column, if any.

**Stuck** means no useful move remains **and** the stock is empty. (While the stock has cards there is always something to do: deal, or fill an empty column so a deal becomes legal.)

**Deal numbers:** the existing seed system, so "Deal #12345" and Restart work as in the other games. A deal number means a different deal for each suit count, which is fine because statistics are kept per suit count.

### Core tests (`tests/.../Spider/`, with a `SpiderBuilder`)
The builder uses the same card notation (leading `-` is face down) and assigns `Copy` automatically by order of appearance, so `"KS"` can appear in several columns without clashing.
- **Deck:** 104 cards; the right suits for 1, 2 and 4 suits; each (suit, rank, copy) unique; same seed gives the same order; pinned deal #1 for each suit count.
- **Deal:** columns of 6,6,6,6,5,5,5,5,5,5; only top cards face up; 50 in the stock.
- **Building:** any suit onto one rank higher; nothing onto an Ace; any card or run into an empty column.
- **Picking up:** same-suit descending runs only; a mixed-suit run can't be lifted from below the break; face-down cards can't be picked up.
- **Auto-flip** after a move, as part of the move's undo step.
- **Stock:** deals one card to each column face up; refused when a column is empty or the stock is empty; counts as a move; undoable.
- **Completed runs:** removed after a move and after a stock deal; go to the next foundation; +100; the card below flips; all one undo step; two runs completed by one deal both leave.
- **Scoring:** starts at 500, −1 per move and deal, never below 0.
- **Win** and the `Won` event (fires once per transition, as in the other games).
- **Hints:** ranking and exclusions; every hinted move is legal; stock hint when no move scores; `IsStuck` only with an empty stock.
- **Klondike/FreeCell unchanged:** all existing tests pass; a test that `new Card(s, r)` equals a card from `Deck.CreateStandard()`.

## App

### Small base-class hooks
- **Stagger for stock deals.** Today all 10 dealt cards would slide at once. Generalize the foundation stagger so a subclass can stagger cards arriving from a given pile: a virtual hook such as `ArrivalStagger(PileId from)` or a simpler `bool StaggerStockDeals`. Spider staggers dealt cards left to right (about 40 ms apart). A completed run going home already gets the foundation stagger (Ace first, peeling off the top of the column), which looks right.
- **Refused stock click feedback.** When the stock is clicked while a column is empty, nothing happens today (`Activate` just refreshes). Spider should say why: put "Fill every empty column before dealing." in `StatusMessage` until the next change. A virtual `ActivationRefusedMessage(PileId)` hook on the base keeps this generic.

Both hooks default to today's behavior, so Klondike and FreeCell don't change.

### Spider screen
- **`SpiderLayout`:** 10 columns, about **1,200 units wide** (margin 20, gap 20) and about **780 tall**.
  - Top row: the stock above column 1, and the 8 foundations above columns 3–10.
  - Columns fan with `CardMetrics.FanDown` and squeeze when long. Spider columns get long (5 face-down plus a run of 13 or more), so the fan height matters most here.
  - The **stock** shows one card back per remaining deal, each offset a little to the right, so you can see how many deals are left.
  - Foundations stack with no offset; each shows the King of its completed run.
  - The window opens at 1100×720 and the board scales in its `Viewbox`, so no window change is needed. Check it at the minimum size (720×480).
- **`SpiderViewModel : CardGameViewModel`:**
  - `IsActivatedByClick(Stock)` is true.
  - Double-click: Spider has no foundation moves, so double-click moves the card (and its run) to the **best tableau destination**: a same-suit card one rank higher, else any card one rank higher, else an empty column. This is what most Spider versions do and it makes the game much faster to play.
  - Slot labels: blank columns; foundations blank (or a faint "K"); the stock blank when empty.
  - `ShowScore` is true. `Title` is "Spider · 1 Suit" / "2 Suits" / "4 Suits".
  - `DealOrigin` is the stock; `DealDelay` follows the deal order (row by row across the columns).
  - `GetInfoText`: "4 deals left" (and "Runs completed: 3 of 8").
- **`SpiderTileViewModel`:** radio buttons for 1 suit (beginner), 2 suits (intermediate) and 4 suits (expert), remembered in settings (`SpiderSuitCount`, default 1). Its statistics line shows the record for the selected suit count, including best score.
- **Registration:**
  - `GameCatalog.Spider` (id `spider`, with a one-sentence description) added to `All`;
  - `GameTiles.Factories`;
  - an options DataTemplate in `MenuView.xaml`;
  - a screen DataTemplate in `App.xaml`.
- **Statistics keys:** `spider-1suit`, `spider-2suit`, `spider-4suit`. The difficulty differs too much to share one record. `StatisticsData` doesn't change shape.
- **Settings:** add `SpiderSuitCount` to `AppSettings` (default 1, and an out-of-range value from an old or edited file falls back to 1).

### App tests
- Click and drag a run onto a card one rank higher; a mixed-suit run can't be dragged from below the break.
- Clicking the stock deals 10 cards; refused with the status message when a column is empty.
- Double-click picks the same-suit destination over an off-suit one, then an empty column.
- A completed run slides to a foundation and undoes in one step.
- Hint highlighting, including the stock hint.
- Statistics key per suit count, win recording and best score.
- The remembered suit-count setting, including a bad value in the file.
- Two copies of the same card (1-suit game) animate independently: `_lastPositions` doesn't confuse them.

## Build phases
1. **Card copies and the Spider deck (Core):** `Card.Copy`, `Deck.CreateSpider…`, pinned Spider deal test. All existing tests pass unchanged.
2. **Spider engine (Core):** options, rules, game (deal, moves, auto-flip, stock, run completion, scoring, undo), hints and stuck detection, `SpiderBuilder`, tests.
3. **Spider screen:** `SpiderLayout`, `SpiderViewModel`, the two base hooks, tile and options, settings, registration, view-model tests. Playable from the menu.
4. **Polish and check:** deal and stock-deal animation pacing, the run-completion animation, the stock's "deals left" look, long-column squeezing at small window sizes, menu statistics and the win screen. A screenshot pass of all three games (Klondike and FreeCell must look as before). Update CLAUDE.md (the third game, `Card.Copy`, new hooks) and mark this plan complete.

Each phase ends with a clean build (0 warnings) and passing tests, so it can be committed on its own.

## Defaults to confirm
- **Suit choice 1 / 2 / 4,** defaulting to **1 suit** for a new user.
- **No dealing while a column is empty** (the classic rule). A relaxed option could come later.
- **Scoring on:** 500 start, −1 per move, +100 per completed run, floor 0.
- **Undo is unlimited,** including stock deals and completed runs.
- **Double-click moves a card to its best column** (Spider has no foundation double-click).
- **No Auto-finish** in Spider. Completed runs leave on their own.
- **Statistics kept separately** for each suit count.
