# Things you can make

[Manual](index.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [For developers](developers.md)

Besides logic on objects, a schematic or package can bring its own items, roles, commands and more. Add them with **+ Add…** in the studio, or from **GameObject > ZAMERT Nextgen**. Each is an empty object with one component; fill it in the inspector. **Id** is the name blocks and commands use; empty takes the name of the object.

Give a thing its own behaviour with **Give it logic** in its inspector. The logic on an item, role, command, menu, zone or NPC gets events about that thing: *When this item is used*, *When the command is typed*, *When a player enters the zone*.

## Custom item

An item made of a game item with its own name, look and rules: what it looks like, its size, a glow on the ground, messages when picked up or held, whether using it does only what your blocks say, how often it can be used, damage multiplier, magazine size, infinite ammo, whether it can be dropped, whether SCP-914 changes it, how many per round, which roles may pick it up, and where it appears (a room, a zone, a point, a locker, or instead of another item).

## Custom role

A role with its own health, shields, size, name under the head, items, ammo and effects. It can be given by blocks and commands, or on its own at the start of the round or in respawn waves, with a chance, a limit and a minimum number of players. Rules: what it may touch, who it cannot hurt, whether it can escape.

## Command

A command players type in their console (`.name`), admins in Remote Admin, or the server console. It can ask for inputs (words, numbers, a player, an item, a role), need a permission and have a cooldown. Its logic reads the inputs by their names.

## Settings menu and keys

Buttons, sliders, lists, text boxes and keys that appear in the game settings under **Server-specific**. A key entry lets a player press something on their keyboard; they have to set it once in their settings.

## HUD text

A text that stays on the screen, at a height and side you choose, with values in it (`{player.Nickname}`, `{money}`). Show it to everyone, or show and hide it with blocks. **Only when** hides it from players a condition does not hold for.

**Look** decides what it is drawn as. *Plain text* is a hint. *Box with a title*, *Bar* and *Table* are [panels](game15.md) with a place, a width, a colour and a background: a box has a title and a text, a bar has a number from 0 to 100 in **How full**, a table has one row per line with a vertical line between its columns.

## Zone and point

A **zone** is a box, ball or cylinder that notices players coming, going and staying. Turn it, size it, drag its handles in the scene. A **point** is a named position and direction for spawns, teleports and NPC patrols. In a package they can be measured from a room.

## NPC

A character with a name, a role, items and a size. It can stand and look at players, walk between points or wander around on its own, follow a player, be talked to with **E**, be hurt or not, and come back after a while.

Characters find their own way around walls and up stairs, and open the doors on their way: by default only doors that need no keycard, or all doors, or none. NPCs do not count as players, so they never start a round or keep it going.

## Lobby

Before the round starts, a mod can have its own waiting room: **Show or hide the waiting screen**, **Bring players into my lobby** at a point, and the values `inLobby`, `lobbyTime` and `lobbyGuests`. At the start of the round the players are handed back to the game by themselves.

## SCP-914 recipe and loot table

A **recipe** says what SCP-914 makes out of an item, with weights for several outcomes. A **loot table** lists items with chances, used by *Give loot* and *Drop loot*.

## Project settings

Every schematic or package can carry settings for server owners (a number, a text, a yes/no). They are written to a file on the server, so they can be changed without Unity. The script reads them like variables.
