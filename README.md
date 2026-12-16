# Slot Game Assignment

A three-reel, single-payline slot machine built in Unity 6000.3.7f1 with uGUI. Outcomes are generated deterministically before animation using weighted random selection, so the reels never influence the result. Built as a playable WebGL demo with simulated credits.

## Controls

| Control | Action |
|---------|--------|
| SPIN | Deducts the current bet, spins the three reels, and awards a payout when all three symbols match on the center payline |
| Bet - / Bet + | Cycles the bet through the configured steps (10, 50, 100) |
| Reset Demo | Restores starting credits (1000) and resets the game state (idle only) |
| SOUND ON/OFF | Toggles spin music and sound effects |

## Rules

- Three reels, one center payline
- Win when all three symbols match
- Payout = bet × symbol multiplier
- Starting credits: 1000
- Bet steps: 10, 50, 100

| Symbol | Multiplier |
|--------|------------|
| SEVEN | ×50 |
| CHERRY | ×6 |
| BELL | ×12 |
| BAR | ×20 |

## How to open the Unity project

1. Clone the repository:

   ```bash
   git clone https://github.com/vyasom1/Slot-Game-Assignment.git
   cd Slot-Game-Assignment
   ```

2. Open the project with **Unity 6000.3.7f1** via Unity Hub.
3. Open `Assets/Scenes/Main.unity`.
4. Press **Play** to run in the Editor.

## How to run the WebGL build

From the repository root, serve the committed WebGL build locally:

```bash
python -m http.server 8000 --directory Build/WebGL
```

Windows alternative:

```cmd
py -m http.server 8000 --directory Build/WebGL
```

Then open **http://localhost:8000** in your browser.

**Do not double-click `index.html`** — WebGL builds must be served over HTTP; opening the file directly will fail to load.

## Technical approach

- **SlotMachine** — handles weighted random selection (one `IRandomSource` instance shared across spins), bet validation, credit deduction, payout application, and win evaluation. All outcomes are generated before animation starts.
- **Wallet** — handles credit transactions atomically with checked arithmetic to prevent overflow.
- **SpinResult** — an immutable result object generated before animation, containing the resolved reel symbols, payout, and win flag.
- **GameController** — coordinates user input, spin-state protection (duplicate spins are rejected while reels move), UI updates, and presentation (lever animation, audio).
- **ReelView** — visualizes the predetermined result using coroutine-based reel animation; the visual stop positions always match the precomputed result.
- **SlotGameConfig** — ScriptableObject supplying symbols, reel weights, payout multipliers, bet steps, and timing parameters.

## Testing

The project includes **27 EditMode tests** under `Assets/Tests/EditMode` covering the rules layer:

- Weighted random selection and single-RNG-instance usage
- Three independent draws and three-matching-symbol win evaluation
- Bet validation, insufficient-credit rejection, and unchanged balance on rejected spins
- Bet deduction and payout applied exactly once
- Wallet/result consistency and integer overflow handling
- Immutable result data and configuration
- Assembly definition, serialization, and Unity compilation

These tests were verified against the committed rules-layer code. Final Play-mode and WebGL browser checks were not performed in this session due to the Unity Editor licensing gate preventing headless compilation and test execution.

## Project folder structure

```
Assets/
  Scenes/
    Main.unity                # Main playable scene
  Scripts/
    Game/
      SlotMachine.cs          # Game rules: RNG, bets, payouts, win evaluation
      Wallet.cs               # Credit ledger with atomic transactions
      SpinResult.cs           # Immutable spin result
      SlotSymbol.cs           # Symbol definition
      IRandomSource.cs        # Random source abstraction
    Config/
      SlotGameConfig.cs       # Configuration ScriptableObject
    UI/
      GameController.cs       # Input, spin state, UI coordination
      ReelView.cs             # Reel visualization
      PaytableView.cs         # Paytable display
      UiButtonLabel.cs        # Button label helper
    Audio/
      AudioController.cs      # Spin music and sound toggle
  Editor/
    MainSceneBuilder.cs       # Editor tool to construct Main.unity
  Config/
    SlotGameConfig.asset      # Serialized game configuration
  Art/
    SlotMachine/              # Supplied cabinet and lever artwork
  UI/                         # Supplied UI artwork
  Sounds/
    floraphonic-you-win-sequence-1-183948.mp3  # Spin music
    README.md                 # Audio source notes
  WebGLTemplates/
    SlotGame/                 # Custom dark-themed WebGL page template
Packages/                     # Unity package manifest
ProjectSettings/              # Unity project settings
Build/WebGL/                  # Committed WebGL build output
```

## Bonus/presentation features

Features actually present in the build:

- **Spin music** — plays once when a valid spin starts (respects the sound toggle)
- **Sound ON/OFF toggle** — top-right button, does not overlap other controls
- **Responsive WebGL presentation** — dark navy page background, centered 16:9 canvas that letterboxes to fit any window size, no white margins
- **Lever animation** — disabled; the cabinet remains static during spins (supplied lever frames available but frame swapping was disabled to prevent visual regressions)

Not present: bonus symbols, free spins, jackpot mechanics, real-money functionality, or persistent save.

## Known scope

- Single payline only
- Simulated demo credits (no real money)
- No backend, no real-money functionality, no persistent save system
- WebGL build is committed to the repository; rebuilds require Unity 6000.3.7f1 with an active license

## Asset and audio credits

- Cabinet, lever, symbol, and UI artwork supplied with the assignment
- Spin music: `floraphonic-you-win-sequence-1-183948.mp3` (see `Assets/Sounds/README.md`)
- No attribution or licensing claims are made beyond what is supplied with the project
