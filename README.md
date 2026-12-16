# Wheel Of Vertigo

A wheel-of-fortune take on Critical Strike's card game, built for the Vertigo Games developer demo.
Unity 6000.3.23f1, uGUI with TextMeshPro, DOTween and Sprite Atlas V2. The target is Android, landscape.

## Gameplay

https://github.com/user-attachments/assets/455d6e12-823d-4210-b3d9-a4fe2ead4701

*Gameplay video (1 min 50 s), recorded on an Android phone at 20:9. The full-resolution recording is [on Google Drive](https://drive.google.com/file/d/1NfmNCPQKPHu4a5fRv0m6eqe5xrGrbiby/view?usp=sharing).*

<table>
  <tr>
    <td align="center"><img src="Docs/Screenshots/reward_fly.jpg" width="400" alt="Reward icons flying from the wheel into the reward list"><br>A win: the reward flies from the wheel into the list</td>
    <td align="center"><img src="Docs/Screenshots/safe_zone.jpg" width="400" alt="The silver wheel at zone 5"><br>Zone 5, a safe zone: the silver wheel has no bomb</td>
  </tr>
  <tr>
    <td align="center"><img src="Docs/Screenshots/super_zone_unlock.jpg" width="400" alt="The assault rifle unlock popup at zone 30"><br>Zone 30, a super zone: a guaranteed weapon unlocks</td>
    <td align="center"><img src="Docs/Screenshots/super_zone.jpg" width="400" alt="The golden wheel at zone 30"><br>The super zone's golden wheel and special rewards</td>
  </tr>
  <tr>
    <td align="center"><img src="Docs/Screenshots/cash_out.jpg" width="400" alt="The cash-out popup listing the collected rewards"><br>Leaving keeps everything collected; cash and gold go to the wallet</td>
    <td align="center"><img src="Docs/Screenshots/bomb.jpg" width="400" alt="The bomb popup with its Continue price, the wallet and the run's rewards"><br>A bomb: pay gold to keep the run's rewards, or restart and lose them</td>
  </tr>
</table>

### Aspect ratios

The same moment at 20:9, 16:9 and 4:3. The panels stay pinned to their edges and the wheel stays centred.

<table>
  <tr>
    <td align="center"><img src="Docs/Screenshots/aspect_20x9.jpg" height="150" alt="The game at 20:9"><br>20:9</td>
    <td align="center"><img src="Docs/Screenshots/aspect_16x9.jpg" height="150" alt="The game at 16:9"><br>16:9</td>
    <td align="center"><img src="Docs/Screenshots/aspect_4x3.jpg" height="150" alt="The game at 4:3"><br>4:3</td>
  </tr>
</table>

## How it plays

- Each zone has an 8-slice wheel. Spin it to win the reward the indicator stops on.
- Normal zones use the **bronze** wheel. One of its slices is a **bomb**, which puts everything collected in the run at stake.
- Every 5th zone is a **safe zone** with a **silver** wheel and no bomb.
- Every 30th zone is a **super zone** with a **golden** wheel, special rewards and no bomb.
- Each zone type is a `ZoneDefinition` asset, so a new type (a "Mega Zone", say) is new data rather than new code. See *Adding a zone type* below.
  - Reaching one also **unlocks a guaranteed weapon**. It is shown full screen, and **Claim** adds it to the run's rewards.
  - The SUPER ZONE card shows the weapon the next super zone unlocks.
- Reward amounts grow by 15% of their base value every zone.
- **Exit** is enabled only in safe and super zones, the zones without a bomb, and only while the wheel is idle. In normal zones it stays disabled, so leaving can't be used to dodge the bomb. It asks for confirmation first, then shows what you walked away with.
- Leaving adds the run's cash and gold to the **wallet**. The wallet is shown only with the bomb popup, where the player decides whether to pay for a continue. It is saved, so its balances carry over to the next run and the next launch. A new player starts with 25,000 cash and 5,000 gold. Other rewards are listed in the summary, but there is no item inventory to keep them in.
- Hitting the bomb shows the bomb popup over a dim with red edges. The wallet fades in as an overlay in the top-right corner, over the zone cards, and the run's rewards stay bright above the dim, since they are what's at stake. The popup offers two choices:
  - **Continue** costs gold and plays the same zone again with the run's rewards. A run's continues cost 100, 150, 250, 400, 600, 900 and then 1,400 gold each, and a run can buy at most 10. The button is disabled when the player can't afford the next one or has none left, and the popup says why.
  - **Restart** gives up the run's rewards and begins a new run at zone 1.

## Architecture

The code follows Model-View-Presenter with a plain C# domain:

```
GameInstaller (MonoBehaviour, composition root)
    builds the EventBus, the GameSession and the GamePresenter from GameConfig (SO), and hands over the views

Views (MonoBehaviours, no game logic)
    WheelView, ZoneBarView, ZoneInfoView, RewardPanelView, WalletView, RewardFlyAnimator, popups
        │                                     ▲
        │ input events, on the EventBus       │ calls, through view interfaces (IWheelView, ...)
        ▼                                     │
GamePresenter (plain C#, tested with fake views)
        │
        ▼
GameSession (plain C#, unit-tested)
    ├─ ZoneRules        each zone's type, its unlock, the next zone of a type, reward growth
    ├─ IWheelFactory    builds a zone's wheel from its zone type's wheel config
    ├─ ISlicePicker     picks the landing slice (seeded random)
    ├─ RewardInventory  rewards collected this run
    ├─ Wallet           saved currency balances (IWalletStorage: PlayerPrefs in the game)
    └─ ContinueRules    the continue currency, price list and limit per run
```

- **`GameSession`** is a small state machine: `Ready → Spinning → Collecting → Ready`, or `→ Busted` / `→ CashedOut`. A paid continue takes `Busted` back to `Ready`. Arriving at a zone with a guaranteed reward goes through `Unlocking` until it is claimed. It decides every outcome before any animation plays.
  - It depends only on interfaces, so tests drive it with a fixed picker and fake wheels.
  - It has no Unity or DOTween dependencies.
- **Slice kinds** decide what a slice does. Each slice of a wheel config points to a kind asset, a `SliceKind` ScriptableObject: `RewardSliceKind` or `BombSliceKind`. The kind checks the slice's data, builds the slice for a zone with its icon and label, and applies landing on it to the session through `ISpinLanding`, by winning a reward or busting the run. The factory, the session and the wheel view never check which kind a slice is, and the presenter shows whichever state the session ended up in.
- **`GamePresenter`** runs the flow. It turns input events into session calls and sequences the animations: spin, then reward fly-in, then zone bar slide, then wheel tier change. Each step is a named method that starts an animation and names the step that follows it.
  - Its `PresentationPhase` says what it is showing: `Idle`, `Spinning`, `FlyingReward`, `ChangingWheel`, a popup waiting for a choice, and so on. Each input is accepted only in the phase that waits for it, and only if the session's state allows it, so taps during an animation or from a popup that isn't up are ignored.
  - The views' tweens are linked to their GameObjects with DOTween's `SetLink`. A view that is turned off mid-animation pauses and plays on once it is back, so the presenter always gets its callback and input is never left blocked.
  - It is a plain C# class. It knows the views only through interfaces such as `IWheelView` and `IBombPopupView`, and its assembly can't see the view classes at all.
  - The tests drive it with a real session and fake views (`GamePresenterTests`).
- **`EventBus`** delivers events by type (`Subscribe<TEvent>` / `Publish<TEvent>`). The views publish what the player asked for, such as `SpinRequestedEvent` or `ContinueRequestedEvent`, without a reference to the presenter. Each subscription is disposable, and the presenter keeps its subscriptions in one list and disposes them together.
- **`GameInstaller`** is the composition root and the only place that knows every concrete class. It holds the views, builds the bus, the session and the presenter from `GameConfig`, gives each view what it needs, and hands the views to the presenter as interfaces.
- **Views** are passive. Each one finds its own references from child names in `OnValidate` (`TransformExtensions.AssignIfFound`). Buttons are wired in code with `AddListener`; the Inspector has no OnClick events.

### Assemblies

- **`WheelOfVertigo.Core`** holds the data ScriptableObjects, the domain and the utilities, including the `EventBus`. It doesn't reference DOTween or the UI.
- **`WheelOfVertigo.UI.Presenters`** holds `GamePresenter`, the view interfaces, the input events and the cheat menu. It references only Core, so the presenter can't depend on a concrete view.
- **`WheelOfVertigo.Tests.EditMode`** is the EditMode test assembly (137 tests). Run it from the Test Runner.
- The views and `GameInstaller` compile into `Assembly-CSharp`, because DOTween's modules compile into `firstpass`. They implement the presenter assembly's interfaces.

## Editing content

Everything is data, set in the Inspector:

| Asset | What it controls |
|---|---|
| `Data/game_config.asset` | The default zone type, the ordered list of special zone types, reward growth, seed (0 = random), the wallet's currencies with their starting balances, and the continue currency, price list and limit per run |
| `Data/Zones/zone_*.asset` | A zone type: its interval, wheel, guaranteed unlocks (in order, repeating) and zone bar colours |
| `Data/Wheels/wheel_*.asset` | Wheel art, title, subtitle, and each slice's kind, reward and base amount |
| `Data/SliceKinds/slice_kind_*.asset` | What a kind of slice does. `slice_kind_reward` gives the slice's reward; `slice_kind_bomb` busts the run and holds the bomb icon |
| `Data/Rewards/reward_*.asset` | A reward's name, icon and kind |
| `Data/wheel_spin_settings.asset` | Every number the wheel's animations use: the spin, the indicator tick, the slice punches, the bomb shake and the tier change |

Each popup also lists the HUD panels that stay bright above its dim while it shows. In the scene, the bomb and exit popups list the rewards panel.

The other views keep their animation tuning as Inspector fields on their own prefab: each popup's show and hide (the unlock popup dims more than the others), the wallet's fade, the bomb and unlock popups' icon flourishes, the reward entry's count, appear and punch, the zone bar's slide and the zone cards' pulse. The fly-in icons' burst and flight are on the `RewardFlyAnimator` in the scene. The code keeps only fixed numbers, as named constants such as a full turn of 360 degrees.

The game's own rules check this data when it starts, and throw an exception that names the asset to fix:
- `ZoneRules` rejects a missing default zone, an empty entry in the zone list or in an unlock list, the default zone listed again as a special zone, an interval below 2, and a zone type that can never appear because an earlier type in the list always claims its zones.
- `WheelFactory` checks every zone type's wheel. Each needs a wheel with 8 slices, and every slice needs a kind. Each kind checks its own slices: a reward slice needs a reward and an amount of at least 1. The default zone's wheel needs exactly one slice that busts the run (the bomb), and special zones' wheels need none.
- `Wallet` rejects an empty or repeated currency and a negative starting balance. `ContinueRules` needs a currency, at least one price, every price at least 1, and a limit of 0 or more (0 turns continues off). `GameSession` rejects a continue currency the wallet doesn't keep.

A misconfigured wheel therefore stops Play mode with that exception. `GameConfigBuildCheck` runs the same checks before every build and fails the build, and the `GameConfigTests.ShippedConfig_PassesEveryRule` test runs them on the shipped config.

### Adding a zone type

A zone takes the first type in `GameConfig`'s list whose interval divides its number, and falls back to the default zone. Super (30) is listed above safe (5), so zone 30 is super. To add a "Mega Zone" every 90th zone:

1. Create a `ZoneDefinition` (*Create > Wheel Of Vertigo > Zone Definition*). Set its interval to 90, a wheel, its unlocks and its zone bar colours.
2. Add it to the top of `GameConfig`'s zone list.
3. For an info card, make a variant of `ui_item_zone_info_card`, set its zone type and look, and put it under `ui_panel_zone_info`. The panel stacks its cards.

No code changes. `ZoneRulesTests.NewZoneType_NeedsOnlyANewDefinition` covers this case.

### Adding a slice kind

1. Subclass `SliceKind`. Say whether it busts the run, build its `WheelSlice` with an icon, label and amount, and decide in `Land` what landing on it does through `ISpinLanding`.
2. Create its asset and pick it on wheel slices.

The factory, the session and the views need no change. `GameSessionTests.ResolveSpin_DoesWhatTheSlicesKindDecides` uses a test-only kind that gives twice its reward. A kind whose landing does something new to the run, other than winning a reward or busting, also needs a new `ISpinLanding` method and its presentation.

## Cheat menu

In the Editor and in development builds, a **CHEATS** button sits in the bottom-right corner during play. It can:
- skip to any zone, or to the next zone of each special type, winning the zones in between and claiming their unlocks
- choose the slice the next spin lands on, including the bomb (tap it again to go back to random)
- add every reward on the current wheel, to fill the reward list
- add 1,000 of every wallet currency, or empty the wallet to try the bomb popup without enough gold
- run the game at 0.25x, 1x or 3x speed

Cheats go through the normal `GameSession` and `Wallet` API, so the rules still hold. The menu (`UI/Presenters/Cheats/`) and the cheat hooks (`GamePresenter.Cheats.cs`, `GameInstaller.Cheats.cs`) are compiled only when `UNITY_EDITOR` or `DEVELOPMENT_BUILD` is defined, so a release build contains none of it. The menu is drawn with IMGUI to keep it out of the game's canvas, prefabs and atlases.

## UI rules

| Rule | How it's met |
|---|---|
| Canvas scaler Expand | `ui_canvas_main` uses Scale With Screen Size at 1920x1080 with Expand. Panels are anchored to their edges. A `SafeAreaFitter` keeps the HUD clear of notches, and a second one does the same for the wallet's overlay. |
| TextMeshPro | All text uses Oswald Bold SDF with a static 2048x1024 atlas that holds every printable ASCII character. |
| `_value` suffix | Every image or text that changes at runtime ends in `_value`, e.g. `ui_text_wheel_title_value`. |
| General → specific names | `ui_<type>_<area>_<detail>`, e.g. `ui_image_wheel_indicator_value`. |
| No needless Raycast Target / Maskable | These are only on for button graphics, popup dims (marked with `RaycastBlocker`) and graphics under a `RectMask2D`. |
| Animations not on root transforms | Tweens run on `*_content` children. Popup roots never move; a hidden popup only has its Canvas turned off. |
| Buttons set in OnValidate, no editor OnClick | See each view's `OnValidate` and its `OnEnable`/`OnDisable`. |
| Sliced sprites, no stretched images | Frames, panels and buttons are 9-sliced. Icons use Preserve Aspect. |
| Sprite Atlas | `Art/Atlases/atlas_ui`, `atlas_icons` and `atlas_renders` (the full-size weapon renders), ASTC 6x6 on Android. |

**Tools > Wheel Of Vertigo > Validate UI** checks the open scene and every prefab against these rules, and against the canvas, raycaster and layout rules below. **Fix Raycast Target And Maskable** turns off both flags where they aren't needed.

## Performance notes

These follow Unity's *Optimize your game performance for mobile, XR, and the web* guide.

**Canvases are split by how often they change.** A change to one element rebuilds only its own canvas.

| Canvas | Changes when | GraphicRaycaster |
|---|---|---|
| `ui_canvas_main` | Never: background and glow only | None |
| `ui_panel_zone_bar` | The bar slides to the next zone | None |
| `ui_panel_zone_info` | A card pulses, or the next zones change | None |
| `ui_panel_wheel` | The indicator ticks during a spin, or the wheel changes tier | Yes, for the spin button |
| `ui_rect_wheel_spin_root` (inside the wheel) | The wheel turns | None |
| `ui_panel_rewards` | The exit button's state changes | Yes, for exit and scrolling |
| `ui_rect_rewards_list` (inside the rewards panel) | It scrolls, or an amount counts up | None |
| `ui_panel_wallet` | It fades in or out with the bomb popup, or a paid continue counts down | None |
| `ui_rect_reward_fly_layer` | Icons fly in | None |
| `ui_popup_*` | A popup animates | Yes, while shown |

- **Raycasting.** Only canvases with something to click have a GraphicRaycaster, and Raycast Target is off everywhere else.
  - Without a raycaster on the root canvas, Unity doesn't order hits by depth across canvases. The popup canvases therefore use Override Sorting with order 1, so their dim takes the click before anything behind it.
  - The wallet's canvas uses order 2, so it draws above the bomb popup's dim. While the bomb or exit popup shows, it lifts the rewards panel to order 2 as well. The panel can still be scrolled, and its Exit button stays disabled.
- **Hidden popups.** A hidden popup has its Canvas and GraphicRaycaster turned off instead of its GameObject. Nothing is drawn or hit, and its meshes are kept for the next time it shows. The wallet has its Canvas turned off the same way while the bomb popup isn't up.
- **Layout groups.** They are used only where the content changes: the reward list, the cash-out grid, and each zone card's row, whose number width and reward cell vary. None is nested in another.
  - The wheel slices and the zone info cards are placed with anchors. A slice with no amount (the bomb) moves its icon's bottom edge in code.
- **Textures.**
  - Every sprite the game uses is in an atlas, ASTC 6x6 on Android. Mipmaps and Read/Write are off throughout.
  - The atlased sprites' source textures are uncompressed, so each atlas is packed from the original pixels and compressed once. Only the atlas goes into the build.
  - There are two exceptions, both 128 px soft gradients that compression would band:
    - `star_glow_alpha` stays a separate RGBA32 texture.
    - `ui_popup_dim_vignette_red`, the bomb popup's dim, stays a separate RGB24 texture. It is 9-sliced, so its red edges keep the same width at every aspect ratio.
- **Code.**
  - Nothing runs every frame except the two `SafeAreaFitter`s, which check the safe area every 15 frames, and the cheat menu's `OnGUI` in development builds.
  - References are cached in `OnValidate`, data lives in ScriptableObjects, and everything animates with DOTween rather than Animators.
- **Pooling.** Fly-in icons and reward entries are pooled.
- **Project settings.**
  - `GameInstaller` sets `Application.targetFrameRate` (120 in the scene; mobile otherwise defaults to 30). Phones with a 60 Hz screen are capped at their refresh rate.
  - 3D and 2D physics are set to Script, so neither simulates.
  - There is one quality level, Mobile.
  - HDR is off in the URP asset, since all the UI is overlay.
- **Packages.** Only what the game or its tooling needs is installed. The 2D template's extra packages, the Unity AI Assistant, Sentis, Navigation, Timeline, Visual Scripting, Unity Version Control (the project uses git, with Visible Meta Files), the XR input helpers and the unused cloth, terrain-physics, tilemap, occlusion, vehicles and wind modules were removed.
- Zone bar cells are a fixed set that is reused as the bar scrolls, so it covers any number of zones.
- The zone bar has two strips that slide together: the plain numbers behind, and a strip masked to the current-zone frame with each zone's panel and current-zone number colour. The next zone's colours wipe in with the motion instead of switching when it stops.
- Reward icon textures are capped at 256 px, since they never draw larger than about 110 px.

## Code standard

Every script under `Assets/_Project`, tests included, follows the same rules:

- **Naming.** Constants are `SCREAMING_SNAKE_CASE`, and so are `static readonly` values that never change. Private fields are `_camelCase`. Everything else is PascalCase, enum values included, as in .NET.
- **Block bodies.** Every method, constructor and property accessor has a block body instead of `=>`. Every `if`, `else`, `for`, `foreach` and `while` has braces. Lambdas passed as arguments stay lambdas.
- **Comments.** They say why, not what. A type or member gets a `/// <summary>` only when its name doesn't tell the whole story, and Inspector fields explain themselves with `[Tooltip]`.
- **Regions.** Classes and structs group their members in this order, leaving out empty groups: Constants, Fields, Events, Properties, Constructors, Unity Methods, Public Methods, Internal Methods, Protected Methods, Private Methods, Nested Types.
  - Unity Methods holds the messages Unity calls, in lifecycle order (`Awake`, `OnEnable`, `Start`, `Update`, `OnGUI`, `OnDisable`, `OnDestroy`), with the Editor-only `OnValidate` last.
  - Interfaces, enums and the empty input-event structs have nothing to group, so they have no regions.

## Project layout

```
Assets/_Project/
  Art/        Sprites, Atlases
  Data/       game_config, wheel_spin_settings, Zones/, Wheels/, SliceKinds/, Rewards/
  Fonts/      Oswald Bold SDF (+ outline material)
  Prefabs/UI/ Items/, Panels/, Popups/
  Scenes/     scene_game
  Scripts/    Core/ (asmdef), UI/{Common,Presenters,Views}, Editor/
  Tests/      EditMode/
```

The README's images are in `Docs/Screenshots/`, outside `Assets`, so Unity doesn't import them.

The zone info cards share one prefab, `ui_item_zone_info_card`, with its `ZoneInfoCardView`. The safe and super cards are prefab variants of it that set their zone type and override only their colours, label, number size and reward cell, so the card is laid out and fixed in one place.

## Building

A ready-made APK is attached to the [latest release](https://github.com/kerema14/Wheel-Of-Vertigo/releases/latest).

To build it yourself, use **File > Build Profiles > Android > Build**. The scene list contains `scene_game`. The build uses IL2CPP for ARM64, and the package id is `com.keremadali.wheelofvertigo`.
