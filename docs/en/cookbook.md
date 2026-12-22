# Cookbook

[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [All blocks](blocks.md)

The mods in `Examples/Mods` of ZAMERT are complete: copy a folder into `LabAPI/configs/ZAMERT/Mods/` and it runs. Their files can be opened in Unity with **ZAMERT Nextgen > Open a project file…**. This page explains how they work, and adds a few more recipes.

## Lobby room

`Examples/Mods/Lobby`: players wait for the round in their own room high above the surface.

- The mod places the schematic `ZamertLobby` into the room `SzExterior`, 100 metres up. The schematic has a **Waypoint** so that players there are shown correctly.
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

## Freeze!

`Examples/Mods/Freeze`: a run for your life on a track high above the surface. A giant Warden stands at the end. While it looks away you run. When it turns around, anyone who moves explodes. Start the round, then type `freeze start` in Remote Admin or the server console; `freeze stop` ends it. It also works alone.

| Part | Where to look |
|---|---|
| The game | `packages/freeze.json`: the functions `Start`, `Run`, `Results` and `Stop` |
| Who moved | The script `Watch`: ten times a second, while red, it compares each runner with where they stood when The Warden looked |
| The field | One schematic. Its script makes The Warden (**Create an NPC**, **Change size**), turns it with **Make an NPC look somewhere** and colors the lights |
| Finish line | A **zone** of the schematic, which sends a signal to the package |
| Record | A **saved** variable `best` |

`GreenMin`, `GreenMax`, `Reaction` and `TimeLimit` are settings in `LabAPI/configs/ZAMERT/Settings/`.

## Courier

`Examples/Mods/Courier`: a side job during a normal round. A phone rings somewhere in the facility. Whoever answers has to carry a packet to another phone in the same zone before the bar on their screen is empty, while everybody sees them through the walls. It needs no map and no command.

| Part | Where to look |
|---|---|
| The call | The script `Calls`: **Make a phone ring**, a notification for the humans, then **Wait until** somebody answers |
| The job | The script `Delivery`: **When a phone rings, connects or hangs up** starts it, **When a player is about to use a phone** ends it at the goal |
| The time | **Fill a bar over time** from 100 to 0. Its signal `courier.late` means too late |
| The tracker | **Outline players** through walls |
| The end | **Show a ranking** of the variable `deliveries`, kept per player |

`firstCall`, `pause`, `answerTime` and `deliveryTime` are settings in `LabAPI/configs/ZAMERT/Settings/`.

## More recipes

### A door with a code

Two buttons and a door. The first button adds its digit to a text variable `entered`, the second too. A third checks `entered == "12"`: **Open doors** and clear the variable; otherwise hint "Wrong code".

### A blackout now and then

A package: **Every few seconds** (300) > **CASSIE** "warning . light system failure" > wait 4 > **Turn the lights off** in `allRooms` for 15 seconds.

### Money for kills

A package with a variable `money`, **per player** and **saved**. **Player died** > `money[attacker]` add 10 > hint. A **HUD text** "Money: {money}" everyone sees. A command `.shop` with a menu of items to buy.

Every block used here is in [All blocks](blocks.md), and the studio's **Templates** button has more ready-made projects.
