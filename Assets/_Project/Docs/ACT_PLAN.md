# Story Act Plan

This plan uses the existing island and its current markers. It adds no terrain work. The basketball court is an art asset and does not currently have a dedicated island marker; place its zone at the existing cannibal encounter marker without moving or regenerating terrain.

## Sequence

| Act | Location and beats | Items / state | Current marker and objective |
|---|---|---|---|
| 1 | University exterior: the main door is locked. The player learns it needs power. | Power Battery is a unique item, separate from Radio Battery. | `UniversityAnchor`; objective beam points to the entrance/PowerBox. |
| 2 | Battery Rawlins: search storage and take the Power Battery. | `Power Battery`; preserve its `Rawlins` → `Carried` state. | Use the existing `Valley_ArmyCamp` marker as the Rawlins storage zone. |
| 3 | Return trip ambush at the basketball court. Cannibals attack; the player drops the Power Battery and runs. A short scripted scene kills the captain. | Battery becomes `DroppedAtCourt`; `captainAlive=false`. | Place the court at the current `CannibalCamp_Cave` encounter marker; do not create or move a terrain marker. |
| 4 | Return to the court, sneak behind unaware cannibals for machete backstabs, use the crossbow, and eliminate the group. | Crossbow, 10 Crossbow Bolts, Machete; battery re-picked; `ambushCleared=true`. | Put the 10-bolt pickup at the existing `Swamp_GuardPost2` Range Post marker. Return objective targets the court. |
| 5 | Carry the Power Battery to the University PowerBox. The door unlocks and opens; search inside. | Power Battery is consumed and becomes `Delivered`. Find the distinct `Radio Battery` in a comms/server-room locker. | `UniversityAnchor`; after powering, objective moves inside to the comms/server room. |
| 6 | Use the comms terminal to send the rescue signal; unlock weapon storage at Rawlins. | `Radio Battery`, `signalSent=true`, `weaponStorageUnlocked=true`. | University comms target, then `Valley_ArmyCamp` / Rawlins storage. |
| 7 | Enter the weapon storage and face the Wendigo alone. | Existing combat inventory; Wendigo encounter state. | Use the existing `WeaponCenter` marker for the boss area unless the current scene already has a more specific local encounter point. |
| 8 | Rescue arrives after the boss encounter. | Complete/rescue state; preserve prior story flags. | Reuse the current endgame location; no new terrain marker. |

## Item names

Keep inventory strings exact and distinct: `Power Battery`, `Radio Battery`, `Lighter`, `Raw Meat`, `Cooked Meat`, `Crossbow`, `Crossbow Bolts`, and `Machete`. Lighter and meat remain survival/cave items; they must not be substituted for either battery. The new sequence requires exactly 10 bolts at the Range Post.

## State handoff

`GameStateManager` is a `DontDestroyOnLoad` singleton, so its story flags and battery location remain available across scene loads during one game session. Reset them only through `ResetProgress`. `BatteryCarry` reads/writes the Power Battery location and drop position, hides the world object while carried or delivered, and lets the player interact to pick up a dropped battery. The `PowerBox` consumes the Power Battery and records delivery/power. Radio battery pickup, terminal completion and weapon-storage access should call their matching `GameStateManager` methods when those scene interactions are connected.

## Implementation / test checklist

1. Build the existing island scene only; keep terrain and marker coordinates unchanged. Confirm every zone has one player and one inventory, and that act flows call the shared `ObjectiveBeam` helper for their current target.
2. Verify the University starts locked and shows the current objective beam only.
3. Verify Power Battery pickup at Rawlins updates state to `Carried`, survives a scene load, and appears in inventory as `Power Battery`.
4. Trigger the basketball-court event while carrying it. Confirm the battery drops at the court, the captain-death animation hook fires once, and the player can run away.
5. Return after the encounter. Confirm unaware cannibals can be killed with a rear machete strike; suspicious/alert enemies cannot be one-shot by that path. Check ordinary crossbow damage and exactly 10 bolts from the Range Post.
6. Pick up the dropped battery and deliver it to the University. Confirm the item is consumed once, power persists, and the door opens.
7. Confirm the comms locker gives `Radio Battery`, never `Power Battery`; transmit the signal and verify Rawlins weapon storage unlocks.
8. Confirm only one Wendigo is present, no other cannibals/bosses join that arena, and rescue only follows boss completion.
9. Check Lighter, Raw Meat and Cooked Meat remain distinct; check objective beams are yellow, unlit, translucent, about 4 m radius and 150 m high, fog-independent, and only the active target is shown.

## Scene setup still needed

No scenes are built by this code change. Assign `BatteryCarry` to the Power Battery world object and its court drop transform; add `CaptainDeathScene` to a court trigger, assign the captain, battery, cutscene, and animation hook; add `StealthDetection` to each cannibal using the one selected cannibal model; assign `Act3FlowManager`'s Range Post/cannibal-camp targets and `Act4FlowManager`'s University/boss/comms targets; assign the `PowerBox` and objective targets in the relevant act scenes. Connect the Radio Battery pickup, signal terminal, Rawlins storage gate and rescue trigger to their state APIs. Place only one cannibal model type in the encounter.
