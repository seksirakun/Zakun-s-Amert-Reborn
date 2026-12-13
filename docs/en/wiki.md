# ZAMERT Nextgen: visual guide

English · [Türkçe](../tr/wiki.md) · [Русский](../ru/wiki.md) · [中文](../zh/wiki.md) · [한국어](../ko/wiki.md) · [Manual](index.md)

ZAMERT Nextgen lets you build what used to need a plugin, with blocks, inside Unity. This page shows where everything is. The red numbers in each picture match the numbered list under it.

> The studio pictures show the editor in Turkish. The layout is the same in every language, so match by number and position. Unity's own menus are always English.

## Contents

- [1. The idea](#1-the-idea)
- [2. The Unity screen](#2-the-unity-screen)
- [3. The ZAMERT Nextgen menu](#3-the-zamert-nextgen-menu)
- [4. The studio window](#4-the-studio-window)
- [5. The studio with a project](#5-the-studio-with-a-project)
- [6. Inside a block](#6-inside-a-block)
- [7. Your first mod: a healing button](#7-your-first-mod-a-healing-button)
- [8. Pack the mod and send it](#8-pack-the-mod-and-send-it)
- [9. What you can add](#9-what-you-can-add)
- [10. NPC](#10-npc)
- [11. Package settings](#11-package-settings)
- [12. Templates](#12-templates)
- [13. Settings and language](#13-settings-and-language)
- [14. On the server](#14-on-the-server)
- [15. Stuck?](#15-stuck)

## 1. The idea

You do not write a plugin. You put together blocks that say **when something happens, do this**, and the server runs them.

| EVENT: when? | CONDITION: in which case? (optional) | BLOCKS: what happens? |
|---|---|---|
| A player uses the button | they are hurt | give 25 health, show a text |

| Word | Meaning |
|---|---|
| Schematic | A group of objects you build with ProjectMER (a door, a button, a house). |
| Schematic logic | Blocks attached to one object of that group. |
| Package | Blocks that belong to no object and run on the **whole server** (commands, money, roles). |
| Mod | All of it in one `.zmod` file. Drop it on a server and it installs itself. |
| Studio | The window where you put blocks together. <kbd>F8</kbd> opens it. |
| Export and send | <kbd>F7</kbd> packs everything and sends it to your server. |

## 2. The Unity screen

ZAMERT adds one menu and one window to Unity. The scene below holds a package and a mod.

![unity](../assets/wiki/unity.jpg)

1. **ZAMERT Nextgen menu:** the studio, export, templates and settings.
2. **Hierarchy:** the objects of the scene. `Shop` is a package, the objects under it are its parts, `Mod` holds the mod settings.
3. **Scene:** where you build your map.
4. **Inspector:** settings of the selected object. Here: the mod.
5. **Project:** your project files. The ZAMERT tools are in `Assets/ZAMERT`.

## 3. The ZAMERT Nextgen menu

![menu](../assets/wiki/menu.jpg)

1. **Open the studio** (<kbd>F8</kbd>): the window with the blocks.
2. **Export and send to the server** (<kbd>F7</kbd>): packs the scene and sends it to your server.
3. **Templates:** ready made projects.
4. **Open a project file…:** turns a package or an example mod back into Unity objects.
5. **Add a room guide…:** puts the shape of a game room into the scene so you can build on it.
6. **Update blocks from my server:** reads the block list of your server again.
7. **Settings:** language and server folder.

## 4. The studio window

Open it with <kbd>F8</kbd>. This is how it looks before you have a project.

![studio-empty](../assets/wiki/studio-empty.jpg)

1. **Export and send** (<kbd>F7</kbd>).
2. **Templates.**
3. **Advanced:** also shows rarely needed blocks and events.
4. **Language:** English, Türkçe, Русский, 简体中文, 한국어.
5. **Settings.**
6. **Left: the project.** Everything that has logic is listed here.
7. **Middle: the work area.** Events and blocks of what you selected.
8. **Right: all blocks,** grouped and searchable. A click puts a block below the selected one.
9. **+ Add…:** new item, role, NPC, zone, package or mod.

## 5. The studio with a project

The template **Money and a shop** added. All parts of the studio are visible.

![studio-project](../assets/wiki/studio-project.jpg)

1. **Project tree:** ▣ is a package (`Shop`) with its scripts and commands, ⌂ is a schematic.
2. Name of the selected script and the object it is on.
3. **Status:** ready, or how many errors there are.
4. **Variables:** things to remember. `money` is separate for each player (**per player**) and kept between rounds (**saved**).
5. **Event card** (WHEN): **Player died**. The box switches it off, ⋮ duplicates and deletes.
6. **Conditions:** here, only when there is an attacker who is not the player who died.
7. **Blocks** (WHAT): they run from top to bottom. Click one to open it.
8. **+ add a block.**
9. **+ When something happens…:** another event in the same script.
10. **+ New function:** a list of blocks to use in several places.

## 6. Inside a block

Click the sentence of a block to open its fields.

![block](../assets/wiki/block.jpg)

1. **Sentence:** what the block does, in plain words. Blue words are your choices.
2. **Players:** who it happens to.
3. **Text:** can hold values such as `{player.Nickname}`.
4. **+ value:** writes those curly brackets for you.
5. **• button:** switches between a simple field and a formula.
6. **✕:** clears an optional value.
7. **⋮:** duplicate, copy, switch off or delete the block.

## 7. Your first mod: a healing button

Start here if you are new. At the end a button heals whoever presses it.

### Step 1: build the button

**GameObject > ⚒ MER Blocks > Empty (Schematic)**, name it `SifaDugmesi` (healing button). Then **MER Blocks > Primitives > Cube** inside it, named `Dugme` (button). Any names work.

![step1](../assets/wiki/step1.jpg)

1. The **schematic**, the group itself.
2. The **cube** players will press. Keep it selected.
3. The cube in the scene.

### Step 2: open the studio and add logic

With the cube selected press <kbd>F8</kbd>.

![step2](../assets/wiki/step2.jpg)

1. Click **Add logic to 'Dugme'**. It names the object you selected. If it is grey, select the cube first.
2. Use this one for something on the whole server that belongs to no object.

### Step 3: choose the event

Click **+ When something happens…** and type `use`.

![step3](../assets/wiki/step3.jpg)

1. **+ When something happens…**
2. **Search box.**
3. **★ When a player uses the object** (stars mark events about this object). Press <kbd>Enter</kbd> or click.
4. Help for the selected event.

### Step 4: the event card

![step4](../assets/wiki/step4.jpg)

1. The event is added: **When a player uses the object**.
2. **Gives you:** `player` (who pressed) and `item` (what they held). You can use them in fields.
3. Hold time, distance and keycard permission.
4. Add a **condition** or a **limit**.
5. **+ add a block** says what happens.

### Step 5: heal

**+ add a block**, type `heal`, press <kbd>Enter</kbd>.

![step5](../assets/wiki/step5.jpg)

1. Type what you are looking for.
2. **Players > Heal players.** The other result heals a Health Object, which is something else.

### Step 6: show a text

**+ add a block** again, type `hint`, press <kbd>Enter</kbd>. While the text is empty the studio tells you.

![step6](../assets/wiki/step6.jpg)

1. **1 error:** something is missing.
2. Under the field: **This must be filled in.**
3. The error list. Click a line to jump to it.

### Step 7: fill in the text and add a limit

Write `Feel better, {player.Nickname}!`. Then **+ limits…** and set **Wait between runs** to 10, so it cannot be spammed.

![step7](../assets/wiki/step7.jpg)

1. It can run **once every 10 seconds**. Tick **for each player separately** to count per player.
2. Block 1: heal 25.
3. Block 2: the text. `{player.Nickname}` becomes the name of the player.

## 8. Pack the mod and send it

In the studio: **+ Add… > Make this scene a mod** (or **GameObject > ZAMERT Nextgen > Mod**). Select the `Mod` object to see its settings.

![mod](../assets/wiki/mod.jpg)

1. **Name** of the mod.
2. **Id:** the file name. Do not change it after sharing.
3. **Version** and **author**.
4. **Description.**
5. **In rooms + add:** which room the structure appears in, and where.
6. **ProjectMER maps** to load every round.
7. **Sounds:** `.ogg` files that travel with the mod.

> **Important:** the mod has to know **where** to put your structure. Easiest is a **room guide**: type `zamert guide Outside` in the server console, open the file in Unity with **Add a room guide…** and drag your schematic **under** the guide. Or add an entry under **In rooms** (in game, `zamert where` tells you the numbers).

Then press <kbd>F7</kbd>. A `.zmod` file appears in `ZAMERT-Mods/` and goes to your server. Start a round, walk to the button and press <kbd>E</kbd>.

## 9. What you can add

Use **GameObject > ZAMERT Nextgen** or **+ Add…** in the studio. For grey entries select an object or a package first.

![gameobject-menu](../assets/wiki/gameobject-menu.jpg)

1. **Package (server-wide):** logic for the whole server.
2. **Mod:** packing settings.
3. **Logic:** blocks on the selected object.
4. **Custom Item:** your own item.
5. **Custom Role:** your own role.
6. **Command:** a `.command` players type.
7. **Settings Menu:** buttons and keys in the game settings.
8. **HUD Text:** text that stays on screen.
9. **Zone:** an area that reacts when players enter or leave.
10. **Point:** a place to spawn, teleport or patrol.
11. **NPC:** a character that lives on the map.

The studio's **+ Add…** menu lists the same things in your language:

![add-menu](../assets/wiki/add-menu.jpg)

1. Logic on a new object.
2. Item, role, command, keys, HUD, SCP-914 recipe, loot table.
3. Zone, point, NPC.
4. Settings the server owner can change.
5. A new package, or make this scene a mod.

## 10. NPC

It finds its own way, wanders, follows and can be talked to with <kbd>E</kbd>.

![npc](../assets/wiki/npc.jpg)

1. **Id:** the name blocks use.
2. **Name, role, custom role** and the text under the name.
3. **Size, cannot be hurt, health.**
4. **Items** it holds and carries.
5. **There from the start:** appears when the round starts.
6. From how far it **looks at** players and can be **used** with E.
7. **Patrol:** walks between points.
8. **Wanders around on its own.**
9. Which **doors** it opens and which room the position is measured from.
10. **Add logic:** events such as **When someone talks to an NPC**.

## 11. Package settings

Select the package object. Server owners can change the **settings** in a file on the server, without Unity.

![package](../assets/wiki/package.jpg)

1. What a package is.
2. **Author, version, description.**
3. **Settings for server owners:** here the kill reward (`killReward`) and the medkit price. Blocks read them like variables.
4. Add a setting.
5. **Open the studio.**

## 12. Templates

**Templates** in the studio. Do not start from nothing: add one and play with it.

![templates](../assets/wiki/templates.jpg)

1. **Search.**
2. **For one object:** button, secret passage, trap, party lamp, healing zone.
3. Yellow text: select an object in the scene first.
4. **For the whole server:** nothing to select, press **Add** and try it.

## 13. Settings and language

The gear in the studio, or **ZAMERT Nextgen > Settings**.

![settings](../assets/wiki/settings.jpg)

1. **Language.** English is the default.
2. **Server folder:** `LabAPI\configs` of your server. A check mark means it is right.
3. **Send to this server when exporting.**
4. **Update blocks from my server:** after a game or ZAMERT update.
5. Show rarely needed blocks.

## 14. On the server

| What | How |
|---|---|
| Install a mod | Put the `.zmod` file into `%AppData%\SCP Secret Laboratory\LabAPI\configs\ZAMERT\Mods`. |
| List mods | `zamert mods` |
| Turn a mod off or on | `zamert mod disable <id>` / `zamert mod enable <id>` |
| Find errors | `zamert errors` says which block and why. |
| Get the shape of a room | `zamert guide Outside` (or `all`) |
| Find where you are | `zamert where` |
| Ready mods | `Examples/Mods` in the repository: lobby, robot, surface garden, weapons. |

## 15. Stuck?

| Problem | Answer |
|---|---|
| The add logic button is grey | Select an object in the Hierarchy first. |
| A menu entry is grey | Select an object of a schematic, or a package. |
| The top says there is an error | Click the line at the bottom and fill the red field. |
| The button is not in the game | Did you tell the mod where to put it? Room guide or **In rooms**. |
| Pressing does nothing | Type `zamert errors` in the server console. |
| The studio is in the wrong language | Pick it in the top right corner. |
