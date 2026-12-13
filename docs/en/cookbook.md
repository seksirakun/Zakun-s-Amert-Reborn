# Cookbook

[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [All blocks](blocks.md)

The mods in `Examples/Mods` of ZAMERT are complete: copy a folder into `LabAPI/configs/ZAMERT/Mods/` and it runs. Their files can be opened in Unity with **ZAMERT Nextgen > Open a project file…**. This page explains how they work, and adds a few more recipes.

## Lobby room

`Examples/Mods/Lobby`: players wait for the round in their own room high above the surface.

- The mod places the schematic `ZamertLobby` into the room `Outside`, 100 metres up. The schematic has a **Waypoint** so that players there are shown correctly.
- When it appears: **Show or hide the waiting screen** hides the game's own screen, and **Bring players into my lobby** brings everyone to the point `spawn` as Tutorial. They cannot be hurt.
- **Player joined the server** > wait 0.5 seconds > bring `player` in too.
- **Every few seconds** (1 second, also before the round) > if `inLobby`: if `lobbyTime < 0` show "Waiting for players… {playerCount} connected", else "The round starts in {lobbyTime} seconds" to `lobbyGuests`.

Nothing has to happen at the start of the round: the players are handed back to the game by themselves and get a role like everyone else.

## Friendly robot

`Examples/Mods/Robot`: a robot walks around Light Containment. Press **E** on it: it greets you and follows you. Press **E** again and it goes back to walking.

- A package with one NPC: role Tutorial, size 0.9, **Wanders around on its own**, usable within 3 metres, standing first at a point measured from the room `LczClassDSpawn`.
- A variable `friend` (a player) that remembers who it follows.
- **When someone talks to an NPC** > if `friend == player`: set `friend` to `nothing`, **Stop an NPC**, **Let an NPC wander around**, and say goodbye. Otherwise: set `friend` to `player`, **Make an NPC follow a player**, and say hello.

The robot finds its way around walls, up stairs and through doors that need no keycard.

## Surface garden

`Examples/Mods/SurfaceGarden`: a garden with a fountain near the NTF spawn. Resting inside heals.

- A zone covering the deck.
- **When a player enters a zone** > show a hint.
- **While a player is inside a zone**, every second > if `player.Health < player.MaxHealth` > heal 2.

## Arsenal

`Examples/Mods/Arsenal`: two custom items.

- **Healing Pistol**, made from a COM-18 with **Only the blocks decide**: shooting it fires nothing, so it also works on teammates. **Weapon shot** > if `target != nothing` > heal the target 25 and tell both players.
- **Lucky Coin** with 3 uses. **Item used** > **Pick one at random**: a medkit, speed for a while, a random room of Light Containment, or a flash.
- **Round started** > give every Class-D a coin, and one scientist (`scientists.Random`) the pistol.

## Scrap Shift

`Examples/Mods/ScrapShift`: a small co-op game. The crew waits on a ship high above the surface, goes down into Light Containment, collects scrap and sells it before the ship leaves. Something else walks down there. Start the round, then type `shift start` in Remote Admin or the server console; `shift stop` ends it. Players type `.scrap` to see the quota and the time.

A day goes like this:

1. Hold **E** on the red lever. The crew is sent to a beacon in the facility and the clock runs.
2. Pick up scrap and hold **E** on the beacon to go back to the ship.
3. Hold a piece of scrap in your hand and use the sell hatch.
4. Once the quota is sold, pull the lever again or wait for the clock. The next day asks for more. If the clock ends under quota, the crew is fired. Whoever is still down when the ship leaves is left behind.

How it is built:

| Part | Where to look |
|---|---|
| The rules | `packages/scrapshift.json`: the functions `StartShift`, `StartDay`, `EndDay` and `GameOver` |
| The state of the game | Server variables `shiftState` (`off`, `starting`, `ship`, `departing`, `day`, `ending`), `shiftDay`, `shiftQuota`, `shiftSold`, `shiftTime` |
| Ship and beacon | Two schematics placed by `mod.json`. Their scripts only report what a player did, with **Send a signal**; the package decides what happens |
| Scrap | Four custom items with different prices, and the function `TakeScrap` |
| Where scrap lies | **Points** of the package (`scrap1` and on), each measured from a room. Move them or add more in the Studio. Raise the variable `spotCount` when you add one |
| The Hollow | **Create an NPC**, and the script `The Hollow`, which picks between chasing and wandering twice a second |
| What players see | **Change the text of an object** on the ship screen, two **HUD texts**, and a **saved** variable `bestDay` for the server record |

The numbers are settings of the package: `DayLength`, `QuotaPerPlayer`, `QuotaGrowth`, `ScrapRichness`, `HollowDamage` and `ChaseRange`. Change them in the file the server writes to `LabAPI/configs/ZAMERT/Settings/`.

While a shift runs, respawn waves, the round end and decontamination are held back, and Overwatch players are left out. Anyone with Remote Admin can start it; give the `shift` command a permission in the Studio to limit that.

## More recipes

### A door with a code

Two buttons and a door. The first button adds its digit to a text variable `entered`, the second too. A third checks `entered == "12"`: **Open doors** and clear the variable; otherwise hint "Wrong code".

### A blackout now and then

A package: **Every few seconds** (300) > **CASSIE** "warning . light system failure" > wait 4 > **Turn the lights off** in `allRooms` for 15 seconds.

### Money for kills

A package with a variable `money`, **per player** and **saved**. **Player died** > `money[attacker]` add 10 > hint. A **HUD text** "Money: {money}" everyone sees. A command `.shop` with a menu of items to buy.

Every block used here is in [All blocks](blocks.md), and the studio's **Templates** button has more ready-made projects.
