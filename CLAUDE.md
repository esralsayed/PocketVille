# PocketVille: notes for Claude

PocketVille is a Unity open-world life sim set in an Egyptian-style low-poly city.
The player picks a role (profession) and plays its jobs in one shared city.
Implemented role: tuk-tuk (rickshaw) Driver. In progress: Koshary Chef.
Design doc: PocketVille_GDD.docx at the project root.

Unity project root (esra's PC): D:/uni stuff/semester 9/vgd/pocketville
Claude reaches the editor through the MCP for Unity connection (unityMCP tools).
A copy of this file is kept in the claude.ai project files at pocketville-work/CLAUDE.md;
keep both copies the same when you change one.

## Working rules
- Explain where a change lives and the step-by-step plan first. Do not edit code,
  Unity assets or config until esra replies "go".
- esra is learning Unity: explain changes in plain language.
- Never modify third-party packs (POLYGON city pack, Hodaart, Starter Assets,
  ThirdParty/KenneyCarKit, TextMesh Pro). Copy into Assets/Prefabs or Assets/Arts instead.
- Prefer prefabs over big edits to scene files.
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
- Shifts (KosharyStandSystem.Shifts.cs + KosharyLevels.cs, level design part 1): after the tutorial a
  ShiftPicker shows 3 offers from KosharyLevels.GenerateOffers(kosharyLevelsCompleted): Standard,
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
- Two money displays: the gold coin box (GameplayHUD/MoneyPanel + MoneyHUD, top right, city
  scene) shows in the chef role but NOT while driving; the driver shows its own plainer
  "$ 367" in RideHUD (RideCanvas prefab, top left). Same MoneyManager value, different looks.
  Likely cause: RickshawRideSystem adds a second camera (RideCamera); the chef role had the
  same problem until it switched to reusing the Main Camera. Later: pick one look for both
  roles (e.g. show the gold box while driving and hide the RideHUD "$", or the reverse).
- Dirty plates pile on the koshary stand is on the floor, outside the counter camera view;
  move it up or add an on-screen wash button when building plate washing.
