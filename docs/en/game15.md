# Panels, phones and the rest of SCP:SL 15.0

[Manual](index.md) · [Studio](studio.md) · [Definitions](definitions.md) · [Cookbook](cookbook.md) · [All blocks](blocks.md)

ZAMERT 4.1 has blocks for what SCP:SL 15.0 and MapEditorReborn 2026.12.20.1 added. Each block with all its fields is in [All blocks](blocks.md).

## Panels on the screen

A panel is a real box on the player's screen, drawn by the game. It has a background and a colour, it does not flicker, and hints do not push it away. Players can turn these panels off in their game settings, so tell them important things in a hint or broadcast as well.

| Block | What appears |
|---|---|
| **Show a panel** | A box with a title and a text |
| **Show a table** | Rows and columns. One line per row, a vertical line between the columns |
| **Show a ranking** | Players sorted by a variable that is kept per player. It updates itself |
| **Show a bar** | A bar from 0 to 100 percent |
| **Fill a bar over time** | A bar that moves by itself and sends a signal when it is done |
| **Show a notification** | A small box that goes away by itself. Up to five stand under each other |
| **Show a big title** | Big letters in the upper middle, with a smaller line below |
| **Fade the screen** | The whole screen turns into one colour and back |
| **Cinema bars** | Black bars at the top and bottom |

**Place** is one of nine: the corners, the edges and the middle. Panels at the same place are stacked, so they do not cover each other. **Width** is measured on a screen of 1920 by 1080 and grows with the player's screen.

Give a panel a **Name** if you want to change it later. **Change a panel**, **Set a bar** and **Remove a panel** find it by that name, and a new panel with the same name replaces the old one. 0 seconds keeps it until you remove it. When a project stops, its panels go away.

### Capture something in ten seconds

1. **When a player enters a zone** > **Fill a bar over time**: Players `player`, Title "Capturing [time]", Seconds 10, Signal `captured`, Name `capture`.
2. **When a player leaves a zone** > **Remove a panel**: Name `capture`, Players `player`. The signal is then never sent.
3. **When a signal arrives** (`captured`) > what the player gets. `player` is the one whose bar was filled.

`[time]` in the title becomes the time that is left. The template **Capture point** is this recipe, ready to use.

### Panels that are always there

Use a **HUD text** and set its **Look** to *Box with a title*, *Bar* or *Table*. It follows its values by itself: a bar with **How full** `player.Health / player.MaxHealth * 100` is a health bar. See [Definitions](definitions.md).

## A hint with the player's own key

**Show a hint with the player's own key** puts the key the player has chosen into the text. Write `[key]` where it should stand: "Press [key] to open the shop". Pick the key entry of your [settings menu](definitions.md).

## Phones and recordings

The facility has landline phones and audio logs. A phone is a value like a door or a room.

- `allPhones`, `nearestPhone(player.Position)` and `findPhone("name")` find them. `phone.Name`, `phone.State`, `phone.Position` and `phone.Room` tell about them. **Set a value** can give a phone a new name.
- **Make a phone ring**, **Pick up a phone** and **Hang up a phone** work on one phone. The whole facility shares one call: everybody close to a connected phone hears the others.
- **When a player is about to use a phone** can be stopped with **Cancel the event**, for example for players without a keycard. **When a phone rings, connects or hangs up** tells the new state and, when it was somebody's key press, the player.
- **Play a recording** starts the audio log closest to a place.

## SCP-953

- **Disguise SCP-953** gives it the look of a role. With **Pay with essence** it follows the rules of the game, without it is free.
- `player.Essence` can be read and changed. `player.LooksLike` is the role other players see.
- Events: about to change its look, about to bewitch players (both can be stopped), look changed, pounce, player grabbed, decision about the grabbed player, fox hunt.

## Outlines

**Outline players** and **Outline an item on the ground** draw a coloured line, if you like also through walls. **Who sees it** limits it to some players: a tracker for one team, or a mark on the item a player is looking for. Nobody sees the outline around themselves.

## Teleports of the map editor

These blocks work on the teleports placed with MapEditorReborn, in a map or in a schematic. Use the id you gave the teleport.

- **When a map teleport is about to move a player** can be stopped, so a teleport can cost money or need a key. **When a map teleport has moved a player** runs afterwards.
- **Turn a map teleport on or off** and **Change where a map teleport leads** change it while the round runs. Both go back to how the map was when the project stops.
- **Send players to a map teleport** puts players at the place where they would come out.

## When the game is updated

A few of these events need the inside of the game, because LabAPI has no event for them. If a game update changes that part, ZAMERT says so in the server console when it starts, and only that event stays silent. Everything else keeps working.
