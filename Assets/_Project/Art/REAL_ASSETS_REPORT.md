# HUD and Act 2 polish report

## First-read findings and causes

| Item | Files and behavior read | Cause found | Planned change |
|---|---|---|---|
| 1. HUD bars | `Act1SceneBuilder.CreateUi`, `Act2SceneBuilder.CreateUi` / `AdoptUi`, `PlayerVitals.RefreshBars` | Both builders create 280 x 18 bars. Act 1 creates labels, but the Act 2 standalone UI path does not, and its backgrounds are translucent. `PlayerVitals` already uses one `RefreshBars` method from health/stamina setters and Update. | Set shared sizing constants to 320 x 32, near-black backgrounds, red/yellow fills, clear labels; preserve one refresh path and make every stamina mutation refresh it. |
| 2. Map | `MapUI` viewport creation, whole-map toggle, corner-map creation and player-symbol creation; both builders' `MapArea` sizes | Builders create a 760 x 760 map. MapUI has fixed blue dot/outline/shadow sizes (22/30/38 px) and large-map symbol (80 x 94 px). | Use shared MapUI constants to enlarge the viewport about 25%, increase both player symbols about 1.5x, keep the white outline and player symbol on top. |
| 3. Fall | `Act1FlowManager.HandleLanded`, `PlayerVitals.SetHealthAndStaminaPercent` and `RefreshBars` | The fall already sets health and stamina to 50%; the refresh method is called by the setter. Its visual confirmation is blocked by the undersized, low-contrast bars. | Keep the existing 50% fall values and ensure all bar changes refresh through `RefreshBars`; audit the resulting fill amounts in Act 2 Audit. |
| 4. Act 2 objective flow | `Act2IslandFlowManager` phases, proximity checks, `SetPhase`, `Act1FlowManager.HandleMap`, `Act2SceneBuilder` map markers/zones/wiring | Act 2 starts in `Road` with a tank beam/objective and waits for an 18 m tank reach before showing Range Post 2. Reaching the post transitions to `GetWeapon`, which puts a second beam on the crate. The builder also wires the `Blocked Road` map label to the tank zone. | Replace the phases with `GoToPost2 -> GetItems -> Done`; start at Range Post 2 and transition within 6 m, clear the beam/map objective on arrival, retain the visible post marker, and show only the requested crate hint. Keep tank as a prop and correct the blocked-road marker target. |
| 5. Act 2 Audit and hand-off | `Act2SceneBuilder` menu items and `Act1FlowManager` hand-off text | No Act 2 Audit menu exists. The Act 1 hand-off and fallback objective text still instruct the player to pass/reach the tank. | Add an Act 2 audit for phase, tank objective/beam absence, post objective and marker, crate objective/beam absence, and 50% bar values. Update hand-off text to direct the player to Range Post 2. |

## Decisions

- Use `Range Post 2` at the existing builder coordinate `(706, 780)` as the Act 2 objective and reveal its map marker when Act 2 begins.
- Keep the tank visible as decoration. Do not use it as an objective, zone activation center, beam target, or map marker.
- On reaching Range Post 2 within 6 m, clear the beam and map objective. The post remains a known point-of-interest marker; the crate gets no beam or map objective.
- Preserve the fall's existing 50% health and stamina values.

## Verification status

- Source inspection completed before edits. Unity Editor execution and visual confirmation require the Unity PC; results will be listed after implementation.
