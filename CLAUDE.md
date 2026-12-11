# PocketVille: notes for Claude

PocketVille is a Unity open-world life sim set in an Egyptian-style low-poly city.
The player picks a role (profession) and plays its jobs in one shared city.
Implemented role: tuk-tuk (rickshaw) Driver. In progress: Koshary Chef.
Design doc: PocketVille_GDD.docx at the project root.

Unity project root (esra's PC): D:/uni stuff/semester 9/vgd/pocketville
Claude reaches the editor through the MCP for Unity connection (unityMCP tools).
A copy of this file is kept in the claude.ai project files at pocketville-work/CLAUDE.md;
keep both copies the same when you change one. Every thread reads this file first: put decisions
that all threads need here (short), so nobody has to re-read old chats.

## Key decisions (read first)
- Plan first: say where the change lives + numbered steps, then wait for esra's "go". Work one item per step,
  smallest change, check it in Play mode before the next.
- Reuse before creating: use the existing prefabs (nested instances + overrides) and only change wording per role.
  Both roles share the contract picker / receipt (Assets/Prefabs/UI/Ride/ContractBoard + ShiftReceipt).
- UI look ("newspaper / paper" style): Patrick Hand for body text, Alfa Slab One for headings/labels,
  SedgwickAve for big hand-written titles, buttons = PaperButton prefabs (Main Menu Assets/Prefabs/Buttons).
  UI is built as prefabs in the editor, never in code.
- Money: one display for all roles = the coin tin "7asala" (MoneyHasala + Coin prefabs, Assets/Prefabs/UI/Money)
  in GameplayHUD; MoneyManager is the only balance.
- Art: new sprites/textures go in Assets/Arts. Don't touch third-party packs.
- Don't commit or overwrite esra's uncommitted work; only commit when asked.

## Working rules
- Explain where a change lives and the step-by-step plan first. Do not edit code,
  Unity assets or config until esra replies "go".
- esra is learning Unity: explain changes in plain language.
- Never modify third-party packs (POLYGON city pack, Hodaart, Starter Assets,
  ThirdParty/KenneyCarKit, TextMesh Pro). Copy into Assets/Prefabs or Assets/Arts instead.
- Prefer prefabs over big edits to scene files.
- New art (sprites, textures) goes in Assets/Arts (esra's rule). Do not move existing art without asking.
- UI rule (esra): build every UI as real GameObjects / prefabs in the editor, never create UI
  in code at runtime. Scripts only hold references to the UI objects (View scripts) and fill
  in texts / handle buttons. (RickshawSkinShop and parts of RickshawRideSystem still build UI
  in code; that is older code, do not copy that pattern.)

## Environment
- Unity 6000.0.84f1 (Unity 6), Windows, build target StandaloneWindows64.
- Render pipeline: URP 17.0.4 (asset: Assets/Settings/PC_RPAsset).
- Input: new Input System 1.20 (Keyboard.current / Mouse.current). No old Input class.
- UI: uGUI + TextMesh Pro (some older runtime UI uses legacy Text).
- Key packages: Cinemachine 3.1, AI Navigation 2.0, glTFast, Test Framework,
  MCP for Unity (com.coplaydev.unity-mcp), used by Claude to talk to the editor.
- Git repo at the project root.

## Scenes (Build Settings order)
0. Assets/Scenes/MainMenu.unity: profile select / create, Play, role picker, item (skin) shop.
1. Assets/Scenes/PocketVille_MainCity.unity: the open city where all gameplay happens,
   for every role. Roles do not get their own scenes.
Other scenes are pack demos; ignore them.

## Folder layout
- Assets/Scripts/
  - SaveSystem/: SaveManager (JSON files), ProfileManager (5 slots, ActiveProfile),
    PlayerProfileData (money, skins, currentProfession, levelsCompleted,
    kosharyLevelsCompleted ...).
  - Economy/: MoneyManager (singleton, balance saved in the active profile).
  - Roles/: Roles (role ids, current role helpers).
  - RickshawRide/: the Driver role (see below), RickshawLevels, RickshawSkinShop.
  - KosharyStand/: the Koshary Chef role (in progress).
  - Vehicles/: TukTukController, TukTukFuelSystem, TukTukFuelUI.
  - World/: CityTraffic, StreetCrowd, TrafficLightSystem, DayNightSystem,
    SpeedRadar(Network), CityBoundary. Shared by every role.
  - UI/: MainMenuController, ProfileSelectionUI, MoneyHUD, RoleSelectMenu; UI/Ride/ has
    small "View" scripts that only hold references for prefabs.
- Assets/Prefabs/: Koshary Stand.prefab; UI/Ride/ (RideCanvas, RideHUD, ContractPanel,
  MiniMap, PauseMenu, RideResult, Directions, MenuButton).
- Assets/Arts/Models/: Toktok (rickshaw), Koshary stand (koshary stand2.fbx).
- Assets/UI/: menu artwork (MainMenu, ProfileSelection, Fuel).
- Assets/Hodaart/: low-poly character pack (customers, driver).
- Assets/POLYGON city pack/: city buildings, props, roads.

## Core systems and how they connect
- Singletons kept across scenes with DontDestroyOnLoad: SaveManager, ProfileManager,
  MoneyManager. Access with X.Instance and always null-check (the city scene can be
  played directly with no profile).
- Profiles: one JSON file per profile in Application.persistentDataPath/Profiles.
  Adding a new field to PlayerProfileData is safe: old saves load it as the default.
- Money: MoneyManager.AddMoney / SpendMoney / CanAfford. It saves to the active profile.
  Money is shared by all roles.
- Main menu flow: RickshawSkinShop.BuildProfileMenu adds invisible hit areas over the
  painted CREATE PROFILE / PLAY buttons at runtime. PlaySelectedProfile() opens the
  role picker (RoleSelectMenu on the RolePicker prefab, Assets/Prefabs/UI/Menu, placed hidden
  inside MainMenuCanvas), which saves the chosen role in currentProfession and loads the city.
- Roles: Roles.Current reads the active profile's currentProfession ("Driver" or
  "KosharyChef"; "Unemployed" / empty counts as Driver). Each role's root system checks
  it in Start() and switches itself off when it is not the active role.

## Driver role architecture (the pattern for new roles)
- RickshawRideSystem: one root object in the city scene, split into partial classes by
  topic: .cs (core: walk, board, pick up / drop off), .OnFoot, .Contracts (levels,
  contract panel, pause menu), .Ratings (stars), .Fuel, .Hud, .MiniMap, .UI.
  The same root object also carries the shared world systems (StreetCrowd,
  TrafficLightSystem, CityTraffic, DayNightSystem), so never disable the whole object.
- RideNavigator: road pathfinding and direction arrows.
- RickshawLevels: plain data class. Fixed levels + GenerateOffers(levelsCompleted)
  makes 3 contract offers (standard, precision, night) that scale with rank.
- Contract rules: serve N customers in a time limit, optional min average stars,
  no crashes / no violations. Failing restores the money held at contract start.
- UI lives in prefabs; View scripts (RideHudView etc.) only hold references, and the
  system fills in text. Everything the system spawns is parented under its root object.
- Controls: WASD move/drive, Enter board/leave, P pick up/drop off, Space handbrake,
  right mouse drag = orbit camera on foot, Esc = pause.

## Driver contract picker + shift receipt (controls redesign phase 1, branch claude/project-thread-j874rs)
- Replaces the old LevelMessagePanel (still in ContractPanel.prefab, kept switched off, unused). Both new
  screens are nested prefabs inside Assets/Prefabs/UI/Ride/ContractPanel.prefab; ContractPanelView.board / .receipt.
- ContractBoard.prefab ("today's fares"): shown at the start of every city visit over the LIVE city (time keeps
  running, Dim = 50% black, which looks like ~28% because the project is in Linear colour space). Header = title
  (SedgwickAve + material "SedgwickAve SDF - Ink Shadow" = TMP underlay hard shadow) + black RANK tag. Tickets/ holds
  3 instances of Parts/ContractTicket.prefab (Standard / Precision / Night, same order as GenerateOffers); band colour,
  type name, tag and the Arabic nickname sprite (Ar_FareStandard / Ar_FarePrecision / Ar_FareNight, Lalezar, made with
  arabic_reshaper + PIL, isolated forms Lalezar lacks fall back to the base letter) are per-instance overrides.
  BottomBar = Esc keycap, CONTINUE (PaperButton_Gold instance), SelectedName.
- Flow (RickshawRideSystem.Contracts.cs): ShowLevelIntro fills the tickets (FillTicket / ShortRules) and hides the
  driving HUD (SetDrivingUiVisible). Ticket click -> SelectOffer (ContractTicketView tweens: picked = straight, x1.14,
  on top, MY JOB stamp; others x0.94; mouse hover adds +0.06 size, +0.04 on the picked one, via
  IPointerEnter/Exit on ContractTicketView, same smooth tween). CONTINUE -> ContinueWithSelectedOffer -> StartLevel (board fades out, HUD back).
  Esc on the board -> CloseContractBoard: free drive, no shift (there is no way back to the board except reloading the
  city, e.g. pause > Main Menu). The Precision offer's title is now "Careful Driver" (RickshawLevels).
- ShiftReceipt.prefab: SHIFT DONE! / SHIFT FAILED, rows customers / clock / rating / crashes / fines (only the rules the
  contract has), tick/cross sprites, the failed rule highlighted red (FailLevel(ContractRule, reason) knows which rule),
  BONUS +N or WALLET BACK TO N, a note line (fail reason or new skin), PAID/VOID stamp, buttons NEXT SHIFT / ITEM SHOP /
  MAIN MENU or RETRY / MAIN MENU (hooked up in BindUi). Money restore, MarkLevelCompleted, skins are unchanged.
- Views (references only): ContractBoardView, ContractTicketView (+ the select tween), ShiftReceiptView (+ SetRow helper).
- Pop animations: Main Menu Assets/Animations/ContractBoardPop.anim (ContractBoard.controller) and ShiftReceiptPop.anim
  (ShiftReceipt.controller), copies of the RolePickerPop wobble, Animator Update Mode = UnscaledTime. The clips own Dim
  alpha, Tickets / Receipt scale+rotation and the RankTag / Stamp thump.
- Body font: Patrick Hand (Main Menu Assets/Fonts/PatrickHand-Regular.ttf, OFL, + PatrickHand SDF.asset, dynamic).
  New sprites in Main Menu Assets/Sprites: Check, Cross, Tape, DotLeader, DashLine, ZigzagEdge (white, tint with Image colour).
- Prefabs were built from the editor by one-off code, not RideUiPrefabBuilder; never run RideUiPrefabBuilder (it overwrites them).
- Phase 2 (driving HUD redesign): done one item per step, minimum change, minimap untouched. Step 1 = money 7asala
  (see "Money art" below). Next step: shorter start-of-shift controls panel, still hideable.
- Phase 2 remaining notes: The old top-right level HUD (ContractPanel/LevelPanel, legacy Text) still
  wraps "CAREFUL DRIVER  •  RANK N" onto two lines; fix that with the HUD redesign.

## Money art: coins + tin 7asala (HUD redesign phase 2 step 1)
- Sprites in Assets/Arts/UI/Money: Coin_Brass5 / Coin_Silver10 / Coin_Holed25 (donut coin, see-through hole) /
  Coin_BrassPyramids / Coin_SilverMinarets (256 px) and Hasala.png (the tin, 256x176, coin slot at x 50%, 18% from top).
  Coins say "جمهورية بوكيتفيل" / "قروش". Made by _generator/money_sprites.py (PIL + arabic_reshaper; Amiri Bold because
  Aref Ruqaa has no joined letter forms for PIL). Run it with OPENBLAS_NUM_THREADS=1 on esra's PC (low memory).
- Coin.prefab layout: root (CoinView + CanvasGroup; its old Image is switched off, a parent Image would draw over
  its children) / Shadow (soft blurred sprite CoinShadowSoft, or CoinShadowSoftRing for Holed25, black 35%, 10%
  bigger, offset 3,-5 so the coin floats) / Face (the coin). Fade a whole coin with its CanvasGroup alpha.
- Prefabs in Assets/Prefabs/UI/Money: Coin.prefab (CoinView: pick Type in the Inspector, sprite follows) and
  MoneyHasala.prefab (HasalaView: tin, slotCoin, amountText on the gold label (Alfa Slab One, ink colour, red during a
  fine), deductionText (red "-N"), animator). Children: Body (pivot bottom, animated) / Tin, Amount, SlotMask
  (RectMask2D whose bottom edge is the slot, so coins vanish into it) / SlotCoin, DropCoin; Body/PopCoin; Deduction.
- Animator Assets/Animations/Money/MoneyHasala.controller (UnscaledTime, write defaults off): triggers CoinDrop
  (CoinDrop.anim: a coin drops into the slot, tin squashes) and Rattle (Rattle.anim: tin shakes, holed coin pops out).
  Both clips key every animated property back to rest, so one can interrupt the other.
  Idle plays Rest.anim (one pose: pop coin hidden, tin straight) so a long frame never leaves a coin stuck on screen.
- The slot is only ~30 px below the top of the screen: coins must not fly high in the clips or they leave the screen.
- Earning: HasalaView.PlayEarn(amount) moves MoneyHasala/EarnPop (inactive holder with EarnCoin1..5 = Coin prefab
  copies + EarnText "+N") to just above the screen centre; 3-5 different coins (by amount) pop in, hold ~0.5 s,
  then fly in a curve into the slot one by one (CoinDrop bounce per coin, label counts up). Coded tween on
  unscaled time; OnDisable hides it. Test tip: Time.captureDeltaTime = 0.12 makes frames step 0.12 s.
- ONE money display for every role: the city scene's GameplayHUD (now Assets/Prefabs/UI/GameplayHUD.prefab,
  ScreenSpaceOverlay, order 10) has a MoneyHasala instance top-right (Body / Deduction re-anchored to the right,
  "-N" on the tin's left) with MoneyHUD on it. MoneyHUD (hasala set) watches MoneyManager.OnMoneyChanged:
  up -> PlayEarn(diff) (called before SetAmount so the label counts up from the old amount), down ->
  HasalaView.ShowDeduction(-diff) (rattle, red label, "-N" float). Any spend shows it (fines, fuel, failed-shift
  restore). MoneyHUD keeps retrying to subscribe in Update (city played directly enables it before MoneyManager).
  The old gold MoneyPanel is switched off, kept. MoneyHUD.ShowDeduction does nothing when a tin is set.
- Driver: RideHUD's own MoneyHasala and old CoinsPanel are switched off; RickshawRideSystem no longer draws money
  (ShowCoinDeduction is an empty stub kept for the radar / traffic-light callers). SetDrivingUiVisible also calls
  sharedMoney.SetHidden (CanvasGroup alpha), because the overlay tin would draw over the contract board / receipt.
  ContractPanel/LevelPanel (top-right shift box) moved down to y -130, under the tin.
- Screenshot note: manage_camera async capture with super size 1 misses ScreenSpaceOverlay canvases here; use 2.
- Testing note: with the editor unfocused Play mode can run at ~1 fps, so 1 s effects finish in a single frame;
  freeze the Animator (speed 0 + Animator.Update) to look at a frame.

## Koshary Chef role (plan agreed with esra)
- Lives in the city scene: one KosharyRole prefab (stand model scaled ~0.4, counter
  camera spot, queue spots, KosharyStandSystem, KosharyHUD) placed at the park edge by the
  start street. Clickable stand parts carry KosharyIngredient + a trigger BoxCollider.
  UI: Assets/Prefabs/UI/Koshary/KosharyHUD.prefab with KosharyHudView (references only).
- The chef stays behind the counter for the whole shift (fixed camera, no walking).
- Cooking: drag rice to the pot, drag macarona to the pot, click 3ads (optional),
  click 7omos (optional), click clean plates to present the plate, click the customer
  to serve. Out-of-order steps are refused; unwanted extras make the order wrong.
- Built so far (one customer at a time): KosharyOrder.cs (KosharyDish + KosharyOrder),
  KosharyCustomer.cs + Assets/Prefabs/Koshary/KosharyCustomer.prefab (click collider, mood
  bubble; a random Hodaart model is put inside at spawn), KosharyStandSystem.Cooking.cs (drag /
  click / step rules / plate) and KosharyStandSystem.Customer.cs (spawn, serve, pay 15 + 5 per
  extra, wrong order pays nothing). Inside KosharyRole: Cooking/PotContents, Cooking/ServingPlate
  (on the cutting board), Cooking/DragScoop, Cooking/ScoopHeight, CustomerEnter, CustomerExit.
  KosharyHUD has OrderTicket (top left, 7 lines), HintBox (top centre), ResultBox (centre).
- Camera (KosharyStandSystem.Camera.cs): reuses Main Camera on CounterCameraSpot; right-mouse drag
  or arrows/WASD to look (clamped), mouse wheel zoom, R resets.
- Tutorial (KosharyStandSystem.Tutorial.cs): runs once per profile (PlayerProfileData.kosharyTutorialDone),
  Skip button on HUD TutorialPanel, Tutorial button (bottom left) replays it. Tutorial customer orders
  everything; no money, no timer, off-step clicks show "Follow the arrow". Pointers: each
  KosharyIngredient.glow = a hidden copy under KosharyRole/TutorialGlows using
  Assets/Arts/Materials/Koshary/TutorialGlow.mat (pulsed with a MaterialPropertyBlock), and
  KosharyRole/TutorialArrow (mesh Assets/Arts/Models/Koshary stand/TutorialArrow.asset).
- Shift screens = the DRIVER's prefabs: KosharyHUD has nested instances of Ride/ContractBoard (KosharyHudView.shiftBoard)
  and Ride/ShiftReceipt (shiftReceipt). Chef wording is set as instance overrides (title "today's shifts", tickets
  STANDARD "day shift" / RUSH HOUR "busy" / PERFECT "no mistakes", rows mistakes + bonus, Arabic fare names off) and in
  KosharyStandSystem.Shifts.cs (FillTicket, ShowReceipt: rows served / clock / mistakes, failed rule red). Ticket ->
  SelectShiftOffer, CONTINUE -> StartShift; NEXT SHIFT / RETRY reopen the board in place; ITEM SHOP hidden for the chef.
  Esc over the board opens the pause menu (Resume = back to the board). The money tin is hidden while board/receipt
  are up. The old ShiftPicker / ShiftResult panels are switched off, kept, unused.
- Shifts (KosharyStandSystem.Shifts.cs + KosharyLevels.cs, level design part 1): after the tutorial the
  board shows 3 offers from KosharyLevels.GenerateOffers(kosharyLevelsCompleted): Standard,
  Rush Hour (more customers, more pay), Perfect Service (no wrong orders, big bonus). Customers only
  come while a shift runs. Serve N plates before the timer ends (every plate counts as served; a wrong
  one pays nothing and is a mistake), with at most maxMistakes mistakes (wrong plates + walk-outs): bonus + kosharyLevelsCompleted+1 (rank titles in KosharyLevels.RankTitle). Fail / leave /
  quit mid-shift restores the money held at shift start. Esc = pause menu. HUD panels: ShiftInfo
  (under the ticket), ShiftPicker, ShiftResult, PausePanel (all in KosharyHUD.prefab).
- Queue and patience (level design part 2, KosharyStandSystem.Customer.cs): a List of QueuedCustomer
  (person, order, patience). `customer` / `order` are read-only properties = the front of the line.
  A new customer joins every Shift.arrivalSeconds, max one per queue spot (3) and never more than the
  shift still needs. Only the front orders/is served; clicking someone behind shows a hint. Patience
  (Shift.patienceSeconds) drains once they reach their spot, half speed for people behind. At 0 they
  walk out ('Too slow!'): no pay, Mistakes +1, NOT served (esra's rule). Right plate pays price + tip
  (up to maxTipShare 50% of the price, scaled by patience left). Wrong plate: served +1, mistake +1.
  KosharyCustomer.prefab has PatienceBar (world-space canvas; Fill width = patience) placed above the
  head bone in LateUpdate; 'Hurry up!' bubble shows for 2 s at 25%. Tutorial customer has no patience.
- Cooking timers + toppings (KosharyStandSystem.Cooking.cs / .Toppings.cs): rice cooks 2 s, macarona 3 s
  (next step refused until done; PotTimer above the pot). Toppings go on the plate after it is presented:
  salsa = tomato crate -> blender (2 s) -> click salsa bowl to pour (one fill = 2 plates, label 'Salsa x2'
  / 'REFILL') -> click bowl to add; da2a = click its bowl; fried onions = onion crate -> pan (3 s) -> click
  pan to add. One item in hand at a time (HUD InHandTag, bottom right); click the crate again to put it back.
  New KosharyItem values: Tomatoes, Onions, Blender, SalsaBowl, Da2aBowl, Pan (SalsaBowl/Da2aBowl/Onions
  also mean salsa/da2a/fried onions on a dish or order). Toppings cost +extraPrice each; Shift.toppingChance.
  KosharyRole: crates were moved from the floor onto the front ledge (scaled 0.45) so the counter camera
  sees them; Cooking/Toppings holds PotTimer/BlenderTimer/PanTimer (world-space, KosharyCookTimerView),
  BlenderSalsa, BowlSalsa, BowlDa2a, PanOnions (colour lerps raw->brown), SalsaBowlLabel, Da2aBowlLabel;
  ServingPlate has SalsaLayer/Da2aLayer/OnionsLayer. Materials Salsa/Da2a/FriedOnions in
  Assets/Arts/Materials/Koshary. Salsa bowl = sauces/Cylinder.005, da2a bowl = sauces/Cylinder.004,
  pan = pan/Cylinder.001. Tutorial is 15 steps (adds tomato, blender, pour, salsa, da2a, onion, pan,
  add onions) and starts with an empty salsa bowl; TutorialPanel is bottom left so crates stay visible.
- Pot click box is fitted to the pot body (it used to cover the pan and salsa bowl). Clicking the pot does not
  empty it any more: hovering a pot with food shows the HUD EmptyPotButton just above it (stays 0.6 s after
  the mouse leaves); only that button empties the pot. Salsa/da2a bowl click boxes reach 0.2 m above the
  bowls so they can be clicked over the 7omos bowl in front.
- Washing up was dropped by esra (dirty plates click still says 'comes later').
- unityMCP note: manage_script / create_script refuse file names with a dot (partial files like
  KosharyStandSystem.Shifts.cs); create with an underscore name, then AssetDatabase.MoveAsset.
- Full plan: "PocketVille: CLAUDE.md draft and koshary chef role plan" (Claude Doc).

## Conventions
- One role = one root system object + partial-class files + a static Levels class.
- Look things up in the scene by name at runtime instead of editing pack prefabs.
- Comments explain the why in plain English; keep public API small.
- Test changes by entering Play mode from MainMenu (profile needed) or directly in
  PocketVille_MainCity (no-profile fallback).
- Testing from Claude: the editor is usually unfocused, so in Play mode first set
  Application.runInBackground = true (runtime only) or frames will not advance. To get the chef
  role without a profile: Roles.SetCurrent(Roles.KosharyChef) then load PocketVille_MainCity.

## Notes for later (esra's backlog)
- Dirty plates pile on the koshary stand is on the floor, outside the counter camera view;
  move it up or add an on-screen wash button when building plate washing.
- Chef rank / shift clarity: make level (rank) names clearer, show what it takes to reach the
  next rank (e.g. "2 more shifts to Line Cook"), and add rewards and incentives for ranking up
  (better pay, unlocks, etc.). Ranks live in KosharyLevels.RankTitle.
- Driver role: make the pavement / sidewalks not bumpy for the rickshaw (smooth out the ride
  when driving over curbs and pavement).

## Newspaper main menu (branch newspaper-main-menu)
- Replaces the painted menu in MainMenu.unity. Everything lives in Assets/Main Menu Assets/:
  Fonts/ (TTF + TMP font assets: AlfaSlabOne, Amiri (+Bold), BalooBhaijaan2 Bold/ExtraBold, SedgwickAve;
  Arabic TTFs in Fonts/Arabic are only sources for sprites), Sprites/ (paper, blurred city, 9-slice frames,
  Ar_* = Arabic text baked to white sprites, tint them with Image colour), Animations/ (PaperButton.controller:
  hover lift / press via Button Animation transition), Prefabs/Buttons (PaperButton base + variants Gold, Sky,
  Cream, Icon, Round), Prefabs/Parts (Masthead, Headline, LeadStory, SideStory, QuickNews, NewsBrief,
  CitizenIDCard, PlayerColumn, NewspaperPaper, ProfileSlotRow, SwitchProfilePopup), Prefabs/Screens/NewspaperMainMenu.
- TMP can't shape Arabic: Arabic words are sprites (generator scripts in claude.ai project files main-menu-build/generator).
  Arabic-Indic digits (national number) are plain TMP text in Baloo.
- Scripts (references only, buttons call them through Inspector OnClick lists): NewspaperMenuView (fills name,
  wallet, ranks, ID number; START A SHIFT = chef, JOIN THE FLEET = driver, ITEM/MUSIC SHOP, Switch),
  SwitchProfileView + ProfileSlotRowView (pick / new / delete with a second "SURE?" press). Quit = MainMenuController.QuitGame.
- RickshawSkinShop and TukTukMusicShop check NewspaperMenuView.InScene: when true they skip the old invisible
  profile hit areas and hide their floating OPEN buttons. Old MainMenuCanvas children are switched off, not deleted.
- Layout was built from the 1280x720 CalmTex design scaled x1.5 onto the 1920x1080 canvas; CSS rotate(r) = Unity z -r.
- Intro: NewspaperMainMenu has an Animator (Animations/NewspaperMainMenu.controller, one state playing MenuIntro.anim,
  ~2.15 s incl. a 0.5 s hold at the start, Animator Update Mode = Normal (UnscaledTime skipped the whole intro on the slow first frame), write defaults off, no exit transition so the last frame holds) and a CanvasGroup the clip keeps unclickable
  until 1.6 s. Folded paper = Parts/ClosedNewspaper (inactive by default; the clip switches it on/off). The clip owns
  card position/rotation, paper scale and side-button scales, so change those in the clip, not the Inspector.
- Fold/unfold: controller states Intro -> Open (PaperOpenPose) --Fold--> Folding (PaperFold) -> Closed (PaperClosedPose)
  --Unfold--> Unfolding (PaperUnfold) -> Open. The open paper's round X and the folded paper's READ THE PAPER / sheet click
  call Animator.SetTrigger from their OnClick lists. START A SHIFT (open or folded) opens the RolePicker; JOIN THE FLEET
  was removed. QUIT = PaperButton_Dark at the bottom of PlayerColumn, wired in the scene to MainMenuController.QuitGame.
- Role picker (newspaper style): Assets/Main Menu Assets/Prefabs/Screens/RolePicker.prefab replaces the old
  Assets/Prefabs/UI/Menu/RolePicker.prefab in MainMenu.unity (old prefab file kept, unused). Same RoleSelectMenu script;
  the sheet shows "PICK TODAY'S JOB" and two classified ads built from Parts/JobAd (driver = Sky PLAY, chef = PLAY with
  Fill overridden to gold). LastPlayedHighlight is a red marker loop around the last played role's PLAY button.
  Opening plays Animations/RolePickerPop.anim (RolePicker.controller, one "Pop" state, UnscaledTime): a 0.62 s wobbly
  scale/rotation pop on Sheet plus the dim fading in. The clip owns Sheet scale/rotation and Dim alpha.
- Role picker header: no subtitle line. Sheet/HiringStamp is a red rubber stamp ("NOW HIRING" + the profile name in
  SedgwickAve), filled through RoleSelectMenu.profileNameText (optional field, name in capitals). The pop clip (0.8 s) thumps
  the stamp in at 0.5 s. The last-played red loop is 325x92 around PLAY so the rank line above it stays readable.
- Item shop (newspaper "MARKETPLACE"): Prefabs/Screens/ItemShop (instance under MainMenuCanvas, inactive) + Parts/SkinAd
  (one classified ad per skin; SkinAdView = references only). ItemShopView.cs holds the screen's references and calls the
  shared rules in RickshawSkins (EquippedId, Owns, IsLockedFor, IsEquipped, BuyOrEquip) that the old dark RickshawSkinShop
  panel also uses, so prices / owned / equipped are the same everywhere. Ad OnClick -> ItemShopView.Select(index), action
  button -> OnAction, BACK -> Close, Esc closes. The photo is a RawImage of Assets/Arts/UI/SkinShopPreview.renderTexture; the
  scene instance points previewCam / previewModel at RickshawSkinShop/SkinShopPreview (ItemShopView spins the model and sets
  the camera background while open). Pop = Animations/ItemShopPop.anim (copy of the role-picker wobble + Wallet thump) on
  ItemShop.controller. NewspaperMenuView.itemShopView opens it; the old itemShop field stays for the music shop, and the
  pause-menu "ITEM SHOP" flag (RickshawSkins.OpenShopOnLoad) is handled by NewspaperMenuView when the newspaper is in the scene.
- Music shop (newspaper "THE TUK-TUK HIT LIST"): Prefabs/Screens/MusicShop (instance under MainMenuCanvas, inactive),
  Parts/TrackRow (TrackRowView = references only), Parts/WalletBadge (shared with ItemShop). MusicShopView.cs makes one
  TrackRow copy per clip in Resources/Audio/TukTukMusic (songs are auto-detected) and keeps FooterNote under the last row.
  Buying goes through TukTukMusicCatalog.Owns / BuyTrack, shared with the old TukTukMusicShop. TMP can't join Arabic, so
  MusicShopView.trackNames holds an English title + artist per clip (fallback = Latin part of the file name). The LISTEN
  button plays a 10 s preview from 30 s in through the root AudioSource. Pop = Animations/MusicShopPop.anim on
  MusicShop.controller. NewspaperMenuView.musicShopView opens it. Sprites Cassette, PlayIcon, StopIcon, MusicNote come from
  main-menu-build/generator/music_sprites.py.
