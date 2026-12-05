# Personal Solitaire

A Windows desktop solitaire collection in C# / WPF on .NET 10. A menu lists the games: **Klondike** ([docs/klondike-plan.md](docs/klondike-plan.md)), **FreeCell** ([docs/freecell-plan.md](docs/freecell-plan.md)) and **Spider** ([docs/spider-plan.md](docs/spider-plan.md)), all complete. The plans are historical; this file is the current picture.

## Build, test, run

```powershell
dotnet build PersonalSolitaire.slnx
dotnet test PersonalSolitaire.slnx
dotnet run --project src/PersonalSolitaire
```

- `global.json` pins the .NET 10 SDK. An old .NET 8 SDK is also installed; don't target it.
- The solution builds with **0 warnings**. Keep it that way.
- `git` is not on PATH in Claude's PowerShell tool. Leave committing to the user (or ask).

## Solution layout

```
src/PersonalSolitaire.Core/      Game logic. No WPF references.
  Cards/      Suit, Rank (Ace=1..King=13), CardColor, Card (readonly record struct), Deck, DeckRandom
  Piles/      PileKind, PileId(Kind, Index), PileCard(Card, IsFaceUp), Pile
  Games/      ISolitaireGame, Move, Hint, GameDefinition, GameCatalog, StandardRules
  Games/Klondike/  KlondikeGame, KlondikeRules, KlondikeOptions (+ScoringMode), KlondikeScoring, KlondikeHints
  Games/FreeCell/  FreeCellGame, FreeCellRules, FreeCellOptions, FreeCellHints
  Games/Spider/    SpiderGame, SpiderRules, SpiderOptions, SpiderHints
src/PersonalSolitaire/           WPF app (MVVM with CommunityToolkit.Mvvm 8.4)
  App.xaml(.cs)   Composition root; DataTemplates map screen VM → view; ThemeMode="System" (Fluent)
  Navigation/     INavigator, Navigator (current screen VM; ShowMenu)
  ViewModels/     MainViewModel, MenuViewModel, GameTileViewModel (+Klondike/FreeCell/SpiderTileViewModel), GameTiles,
                  CardGameViewModel (shared base) + KlondikeViewModel/FreeCellViewModel/SpiderViewModel,
                  PileViewModel, CardViewModel, CardMetrics, IBoardLayout + KlondikeLayout/FreeCellLayout/SpiderLayout
  Views/          MenuView, CardGameView (shared by every game; code-behind for mouse/drag/animation only)
  Controls/       CardControl: draws faces and backs in OnRender, no image assets
  Converters/     InverseBooleanConverter
  Services/       JsonFileStore<T>, AppPaths, SettingsService/AppSettings, StatisticsService,
                  WindowPlacementHelper, AppServices
tests/PersonalSolitaire.Tests/   xUnit; targets net10.0-windows + UseWPF so it can test app view models
  Cards/, Klondike/, FreeCell/, Spider/, Services/, ViewModels/
docs/klondike-plan.md, docs/freecell-plan.md, docs/spider-plan.md   The original design plans (historical)
```

## Architecture

### Core (game model)
- **Cards are immutable values.** Whether a card is face up belongs to the pile (`PileCard`), not the card.
- **Every card on the board is a distinct value, even with two decks.** `Card.Copy` (an init-only `byte`, default 0) numbers the copies of a suit and rank in Spider. It takes part in equality (the view keys animation positions on `Card`) but not in `ToString()`, and rules never read it. Single-deck games always have `Copy = 0`.
- **`Pile`** is publicly read-only. Only the owning game changes it, through `internal` methods (`Add`, `TakeTop`, `SetTopFaceUp`, `Reset`…).
- **`ISolitaireGame`** is the contract every variant implements: `CanPickUp(pile, index)`, `CanMove`/`TryMove(from, count, to)`, `CanActivate`/`TryActivate(pile)` (Klondike: clicking the stock), `TryAutoMoveToFoundation`, `GetLegalMoves`, `GetHint()` (a move or a pile to click), `IsStuck`, `AutoCompleteStep`, `Undo`, and the `StateChanged` and `Won` events.
- **Undo uses snapshots.** Before every change the game pushes a copy of all piles plus its counters (Klondike: Score, MoveCount, RecycleCount; FreeCell: MoveCount); Undo restores it. A move and what it causes automatically (Klondike's auto-flip, FreeCell's safe auto-play) are one undo step. Don't switch to inverse operations.
- **`Won` fires once per transition into the won state.** If a win is undone and won again it fires again, so the view model guards against double-recording.
- **Deals are reproducible.** `Deck.Shuffle` uses `DeckRandom` (SplitMix64), never `System.Random`, whose sequence isn't guaranteed across .NET versions. `DeckTests.Deal_numbers_are_stable_across_versions` pins deal #1, and `SpiderDeckTests.Spider_deal_numbers_are_stable_across_versions` pins Spider deal #1 for each suit count (`Deck.CreateSpider`/`CreateSpiderShuffled`). Never change the shuffle, the deck order or the deal order casually: saved or shared deal numbers would change.
- **`StandardRules`** holds placement checks several games share: foundations build up by suit from Ace, and columns build down in alternating colors (`BuildsDownAlternating`).
- **Klondike rules** live in `KlondikeRules`: pure static checks (`CanPlaceOnFoundation`, `CanPlaceOnTableau`, `IsMovableRun`). `KlondikeGame` applies them and handles scoring. Scoring never goes below 0. Draws and recycles count as moves.
- **`KlondikeHints`** has two jobs:
  - `FindBestMove` ranks moves: to a foundation (300), uncovering a face-down card (200 plus the number of face-down cards under it), waste to tableau (100), emptying a column (50). Pointless moves are filtered out.
  - `IsStuck` says no useful move exists now and no card that will reach the top of the waste (simulating up to two passes through the stock, honoring DrawCount and MaxPasses) can be played anywhere.
  - `KlondikeGame.GetHint()` returns the best move, or else the stock to click if drawing is possible (even when stuck).
- **FreeCell** (`FreeCellGame`, `FreeCellRules`): 4 cells, 4 foundations, 8 columns dealt face up (card `i` to column `i % 8`). No score.
  - **Moving runs:** a valid run moves as a unit if it is no longer than `(1 + empty cells) × 2^(empty columns)`. An empty destination column doesn't count toward that limit. `CanPickUp` uses the limit for a non-empty destination.
  - **Cards never leave a foundation.** Any card can start an empty column.
  - **Safe auto-play** (`FreeCellOptions.AutoPlaySafeCards`, on by default): after each move, and after the deal in the public constructor, the lowest safe card goes home repeatedly. A card is safe when its rank is 2 or lower, or both opposite-color foundations have reached rank − 1. It is part of the move's undo step and doesn't add to MoveCount. The internal test constructor doesn't auto-play until the first move, and `FreeCellBuilder` turns it off unless options say otherwise.
  - **Auto-complete:** possible when every column is in non-increasing rank order. `AutoCompleteStep` plays one card without auto-play, so the view can pace it.
  - **`FreeCellHints`:** to a foundation (300); a column move that uncovers a card (200 + 13 − uncovered rank); a whole column onto another card (180); a cell card onto a column (150); part of a column into an empty column (100); a column card into a cell, only when the card it uncovers can then go somewhere useful (30); a single-card column into a cell (20). Never suggested: cell to cell, a cell card into an empty column, a whole column into an empty column, or a run that already sits on its natural parent. `IsStuck` means only those pointless moves remain; parking a card in a cell always counts as useful there.
  - `TryMoveToFreeCell(column)` is the double-click fallback.
- **Spider** (`SpiderGame`, `SpiderRules`): 104 cards (`SpiderOptions.SuitCount` 1, 2 or 4), 10 columns dealt 6,6,6,6,5,5,5,5,5,5 (card `i` to column `i % 10`, only tops face up), 50 in the stock, 8 foundations.
  - **Moves:** any card onto one rank higher of any suit, or into an empty column. Only a face-up, same-suit descending run can be picked up. No supermove limit. Players never move cards to or from a foundation.
  - **Stock:** clicking it deals one card face up onto each column. Not allowed while a column is empty, unless there are fewer than 10 cards on the columns (the rule could never be met). `CanDeal`, `DealsLeft`.
  - **Completed runs:** a King-to-Ace run of one suit on top of a column that a move or deal touched goes to the next empty foundation, turned over so the King shows. Exposed cards turn over automatically. Both belong to the move's undo step.
  - **Scoring:** starts at 500, −1 per move or deal, +100 per completed run, never below 0.
  - **No auto-finish:** `CanAutoComplete` is always false. `FindBestColumn`/`TryMoveToBestColumn` (same suit, then any suit, then an empty column) back double-click.
  - **`SpiderHints`:** completes a run (400); uncovers a face-down card (300 + face-down cards under it); joins its own suit (200 + run length, +50 if it empties a column); empties a column onto another suit (150); into an empty column uncovering a face-down card (120 + …); onto another suit, or part of a column into an empty column, only when the face-up card it uncovers then leads to a same-suit join (100 / 50). Never: a run already on its same-suit parent, one off-suit parent to another, a whole column into an empty column, emptying a column while empty columns block the deal (unless it completes a run), or **any move that brings back a position already in the undo history** (`PositionKey`/`PositionKeyAfter`, copy-blind). Without that last rule the hints went round in circles. `GetHint()` falls back to the stock, then to a move that fills an empty column. `IsStuck` means the stock can't deal, no column can be filled to let it, and only pointless moves remain; it skips the history check because it runs on every redraw.

### App (MVVM)
- **Navigation:** `Navigator.CurrentViewModel` is bound into `MainWindow`'s ContentControl. App.xaml DataTemplates choose the view. The menu instance is cached, so its selection survives a game.
- **Menu:** one `GameTileViewModel` per game. A tile subclass holds that game's options (shown by an implicit DataTemplate in `MenuView`), a `StatisticsText` summary, and `CreateGame(navigator)`.
- **`CardGameViewModel` (abstract) holds every interaction rule**, written against `ISolitaireGame` and `IBoardLayout`. A game's subclass (`KlondikeViewModel`, `FreeCellViewModel`, `SpiderViewModel`) only supplies `CreateGame(seed)`, `Title`, `StatisticsKey`, `ShowScore`, `SlotLabelFor`, `IsActivatedByClick` (the stock in Klondike and Spider), `TryDoubleClickMove(pile, cardCount)` (FreeCell: foundation, else a free cell; Spider: best column), `DoubleClickMovesRuns` (Spider: double-clicking a card below the top acts on the run from it up), `DealOrigin`/`DealDelay`, `GetInfoText` (FreeCell: "Can move N cards at once"; Spider: deals left and runs complete), `ActivationArrivalDelay` (Spider staggers the ten cards of a stock deal) and `ActivationRefusedMessage` (Spider: "Fill every empty column before dealing."). Overrides used by `Refresh()` run during the base constructor, so they must work from `Game` alone. The code-behind in `CardGameView.xaml.cs` only works out what was clicked (by walking up the visual tree to the nearest `CardViewModel` or `PileViewModel` DataContext), turns presses into a click or a drag, and runs the slide animations.
  - **Click to move:** a `_selection` (pile, index); the gold outline is `CardViewModel.IsSelected`.
  - **Drag:** `BeginDrag`, `UpdateDrag(dx, dy)` and `EndDrag`/`CancelDrag`. The dragged cards are copied into `DragCards`, an overlay layer in board coordinates moved by `DragOffsetX/Y`. The originals are hidden (`IsHidden`). The drop target is the legal pile whose bounds overlap the dragged card most.
  - **Hint:** `_hint` highlights the source cards and the target pile (`IsDropTarget`). It clears after 2.5 s or on any interaction.
  - **Auto-finish:** a DispatcherTimer calls `AutoFinishStep()` every 180 ms. Tests call `AutoFinishStep()` directly because timers don't tick in tests.
  - **Statistics:** `RecordStart` on the first move, `RecordWin` once per game (`_winRecorded`).
- **`Refresh()` rebuilds every `CardViewModel` from the model** after any change. It's simple, and with 52 cards it's cheap. The same pass:
  - sets `SlotLabel` (empty-pile hints), `IsDropTarget`, `StatusMessage` (gold alerts: "No more moves", "No useful moves found") and `InfoText` (plain, cleared on a win);
  - compares each card's absolute position with `_lastPositions` to set `FromX/FromY`. The view's `OnCardLoaded` slides the card from there. A pile that receives moving cards gets a higher `ZIndex`, so they slide in above other piles.
  - **Deal animation:** `PrepareDealAnimation` puts every card's last position at `DealOrigin` (Klondike and Spider: the stock; FreeCell: the middle of the top row), and `DealDelay` gives each card its `AnimationDelay` in deal order. Cards in a deal have `IsBeingDealt`, so the view keeps them invisible (opacity 0) until their delay passes.
  - **Foundation stagger:** when several cards reach foundations in one change (FreeCell auto-play, a Spider run going home), they get increasing delays (90 ms apart, lowest rank first). They wait visibly where they were.
  - **Activation stagger:** while a pile click is being handled (`_activating`), other arriving cards get `ActivationArrivalDelay`.
- **Layout:** each game has an `IBoardLayout` (board size, pile positions, card offsets). Card size and fan spacing are in `CardMetrics` (cards 100×140); `CardMetrics.FanDown` fans a column and squeezes long ones to fit. `KlondikeLayout` is an 860×640 board; its static members hold the geometry, and an instance (built with the draw count) is the `IBoardLayout`. In Draw 3 the waste fans its top three cards. `FreeCellLayout` is 980×700: cells over columns 1–4, foundations over 5–8. `SpiderLayout` is 1184×760: the stock over column 1 (each remaining deal's packet of ten offset 12 to the right), foundations over columns 3–10.
- **Persistence:** `JsonFileStore<T>` writes to `%AppData%\PersonalSolitaire\settings.json` and `statistics.json`. It writes a temp file and then moves it into place, and any read failure gives defaults. Settings hold LastGameId, KlondikeDrawThree, FreeCellAutoPlay (defaults to true when missing), SpiderSuitCount (1 when missing; the tile treats anything but 1, 2 or 4 as 1) and the window placement. Statistics are keyed per variant (`klondike-draw1`, `klondike-draw3`, `freecell`, `spider-1suit`, `spider-2suit`, `spider-4suit`). Abandoning a game, even by closing the app, ends the streak, using the `InProgress` flag.

## Adding a new game (e.g. Pyramid)

FreeCell and Spider are the worked examples: compare `Games/FreeCell/`, `Games/Spider/` and their `*.cs` files in ViewModels with the Klondike equivalents. Spider shows how to use a base-class hook rather than special-casing the view model.

1. **Core:** add `Games/<Name>/` with a game class implementing `ISolitaireGame`, a rules class, options, hints, and tests (with a builder like `FreeCellBuilder`). Add a `GameDefinition` to `GameCatalog` and include it in `All`. Add a `PileKind` if needed (FreeCell added `Cell`).
2. **App:** add a tile view model (options and `CreateGame`), a game view model deriving from `CardGameViewModel`, and an `IBoardLayout`. Register the tile in `GameTiles.Factories`, add an options DataTemplate in `MenuView.xaml`, and add a DataTemplate in `App.xaml` mapping the new view model to `CardGameView`.
3. **Reuse:** `CardControl`, `CardGameView` and `CardGameViewModel` are game-independent. Add an override hook to the base rather than copying logic into a subclass.
4. **Statistics:** use a key per variant, as Klondike does.

## Testing conventions

- **Builder notation:** `KlondikeBuilder`, `FreeCellBuilder` and `SpiderBuilder` set up positions in short card notation, bottom to top. `"QH"`, `"10S"`, `"AC"`; a leading `-` means face down (`"-5C"`, Klondike and Spider); stock cards are always face down. `SpiderBuilder` gives repeats of a card the next `Copy`, so they stay distinct; `SpiderBuilder.Run('S', 13, 2)` spells out K♠ down to 2♠, and `CompletedRun`/`Score` set foundations and score. They use the internal `(options, layout)` game constructors. Positions needn't be a real deck: duplicate filler cards (such as `"KH", "3H"` columns) are fine, but check that fillers can't make legal moves you didn't intend.
- **Internal access:** both `PersonalSolitaire.Core` and `PersonalSolitaire` grant `InternalsVisibleTo` to the test project. The internal `KlondikeViewModel`, `FreeCellViewModel` and `SpiderViewModel(navigator, game, statistics?)` constructors exist for tests.
- **Hint cycles:** `SpiderHintsTests` follows hints through 45 deals and fails if a position repeats. Keep a test like it for any game whose hints can move cards back and forth.
- **Files in tests:** `TempFolder` provides a throwaway folder for anything that writes files.
- **View models:** test them directly. Find piles with `vm.Piles.Single(p => p.Id == id)`, then call `ClickCard`, `ClickPile`, `DoubleClickCard`, `BeginDrag`, `UpdateDrag`, `EndDrag`, or the commands.
- **Not covered:** view code-behind and rendering. Check those by running the app (below).

## Checking UI changes visually

The approach used so far: throwaway scripts kept in Claude's scratchpad, never in the repo.
- **Driving the real app:** a PowerShell script launches the exe, invokes buttons by name through UI Automation (`AutomationElement` and `InvokePattern`), clicks and drags with `SetCursorPos`/`mouse_event`, sends keys with `keybd_event`, and captures the window with `Graphics.CopyFromScreen` (call `SetProcessDPIAware` first). Wait longer than the double-click time between separate clicks.
- **Offscreen renders:** a small net10.0-windows console project referencing the app renders a `CardControl` sheet or a `CardGameView` to PNG with `RenderTargetBitmap`. It reaches internal constructors by reflection. Create `new PersonalSolitaire.App()` first so app resources exist. The Fluent theme isn't applied in these renders, so buttons look plain.
- **Running that tool:** start its built exe directly. `dotnet run` silently produced nothing.
- **Board coordinates on screen:** UI Automation finds the board `ItemsControl` by AutomationId `Board`. Its `BoundingRectangle` divided by the logical board width gives the scale. In PowerShell, build a ControlType condition with `[PropertyCondition]::new(...)`, because `New-Object` wraps the argument and fails. Tiles are `ListItem`s; select them with `SelectionItemPattern`.
- **App data:** running the app writes to the user's real `%AppData%\PersonalSolitaire`. If a test run creates that folder, say so and delete it afterwards. Never delete it if it already held the user's data. When it already exists, copy its JSON files to the scratchpad first, copy them back after the run, and compare hashes. Make sure the app isn't running at either point.

## Gotchas learned

- **Name clashes with WPF:** don't name a class `NavigationService` (WPF has one; ours is `Navigator`) or a type `Color` (ours is `CardColor`).
- **Partial-property change hooks:** CommunityToolkit generates `OnXChanged(T oldValue, T newValue)` with a non-nullable `oldValue`, but it is null on the first assignment. Keep the signature as generated and null-check anyway, or you get CS8826.
- **C# 14 `Reverse()`:** `array.Reverse()` may bind to the in-place span `Reverse`, not LINQ. Use an explicit loop or `Enumerable.Reverse`.
- **Fluent theme:** `ThemeMode="System"` on `Application`. Keys that exist and are used: `AccentButtonStyle`, `TextFillColorSecondaryBrush`, `CardBackgroundFillColorDefaultBrush`, `CardStrokeColorDefaultBrush`. The board and win panel use explicit colors so they read the same in light and dark mode.
- **ClickCount:** WPF tracks ClickCount by time and position, so double-click still works even though `Refresh()` recreates the card element between the two clicks.
- **Failed moves still need a redraw:** after a failed `TryMove`, call `Refresh()` yourself because no `StateChanged` fires. A stale-selection bug came from exactly this.
- **`ToString()` through an interface is `string?`:** `vm.Game` is `ISolitaireGame`, so `vm.Game.ToString()` is nullable in tests.
- **Reflection skips optional parameters:** invoking an internal constructor by reflection needs every argument, including optional ones (pass `null`).
- **Delayed WPF animations show the base value until they start.** An animation with a `BeginTime` doesn't apply its `From` early, so to keep a dealt card hidden until its turn, set `Opacity = 0` first and animate to 1. (Before this fix, cards waiting in a deal sat face up on the stock.)
- **Menu height:** the menu sits in a `ScrollViewer` whose content has `MinHeight` bound to `ViewportHeight`, so it fills tall windows (buttons at the bottom) and scrolls in short ones. Tiles are 264 wide so three fit on one row.

## Ideas for future features

- **Statistics:** a screen to view and reset statistics. Today there's only the menu summary line.
- **Settings:** an animations on/off setting (and possibly speed); a scoring on/off option on the menu (`ScoringMode.None` already exists); Vegas scoring and pass limits in the UI (`KlondikeOptions.MaxPasses` already exists).
- **Games:** save and resume an in-progress game; enter a deal number to replay a specific deal. For FreeCell, optionally the classic numbered deals 1–32000 (the widely published deal algorithm) alongside our own seeds.
- **FreeCell options:** fewer free cells (1–3) for a harder game.
- **Timer:** undoing back to zero moves keeps the clock running (true for both games). Consider pausing it, or leave it.
- **Accessibility:** keyboard-only play (arrow keys to move focus between piles, Enter to pick up or drop) and screen-reader names for cards.
- **Polish:** a card flip animation, a win celebration (cascade), and a choice of card backs or felt colors.
- **More variants:** Pyramid, Golf, TriPeaks. Two-deck games can reuse `Card.Copy`.
- **Spider:** an option to allow dealing with empty columns. Hints are greedy and only look one move ahead; a short lookahead would suggest better moves.
- **Statistics schema:** if `StatisticsData` changes shape, keep it backward compatible or add a version field. Users' files persist.
