# ZAMERT Studio

[Manual](index.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [For developers](developers.md)

The studio is where you say what happens and when, without writing code. It opens with **F8** (menu **ZAMERT Nextgen > Open the studio**). **F7** sends everything to your server.

## First steps

1. Copy the `Tools` folder of ZAMERT into your map project as `Assets/ZAMERT` (the classic tools and `Nextgen` together). Wait until Unity has finished compiling.
2. Install the plugin on the server and start it once. ZAMERT writes its list of blocks there.
3. Open **ZAMERT Nextgen > Settings** and check that the server folder is right: it is the `LabAPI/configs` folder of your server.
4. In the schematic, select the object something should happen to, for example a button, and press **Add logic** in the studio.
5. Choose **When something happens… > A player uses the object**, then add blocks below it: **Open doors**, **Show a hint**.
6. Press **F7**. The server loads the new logic by itself. Spawn the schematic and try it.

You can also start from a ready-made project with **Templates** on the toolbar.

## The window

| Part | What is in it |
|---|---|
| Left | Everything in the open scenes that has ZAMERT logic: schematics (⌂) and packages (▣), with their scripts, items, commands, zones and so on. **+ Add…** makes new ones. |
| Middle | The variables, events, blocks and functions of the selected script. |
| Right | All blocks, with a search box. Click one and it goes below the selected block. |
| Bottom | Everything that does not work yet. Click a line to jump to it. |

The toolbar has **Export and send**, **Templates**, the state of the project (ready, or how many mistakes), **Advanced** (shows rarely needed blocks and events), the language (English, Türkçe, Русский, 简体中文, 한국어) and the settings. In a narrow window the list of blocks hides behind **+ Blocks**.

## Events

An event is the moment something happens: a player presses the object, a round starts, someone is hurt, every ten seconds, a command is typed. The card shows what the event gives you (*Gives you: player, attacker, damage …*). Those names can be used in every field below it.

- **+ only if…** adds conditions. All of them must hold. Choose what to look at with ▾, then how to compare.
- **+ limits…** sets the time between two runs, how often per round, and what happens when it comes again while an earlier run is still waiting: run both, ignore the new one, or start over.
- The small checkbox switches the event off without deleting it. The ⋮ menu renames, duplicates, moves and deletes it.

## Blocks

Click a block to open its fields. Drag it by its first line to move it, also into an **If** or a loop. The ⋮ menu (or right-click) duplicates, copies, pastes, switches off and deletes it.

| Key | Does |
|---|---|
| Ctrl+D | duplicate the selected block |
| Ctrl+C, Ctrl+X, Ctrl+V | copy, cut, paste, also between scripts |
| Del | delete |

Blocks that wait (**Wait**, **Wait until**, a movement with *wait until done*) pause only that script; the server goes on.

## Fields

Most fields are simple: a number, a checkbox, a list, a colour, an object you drag in. The small button at the end of a field switches between:

- **•** the simple field,
- **▣** an object of the scene,
- **ƒ** a formula, when the value has to be worked out while the server runs. See [Values](values.md).

Text fields take values in curly brackets. **+ value** puts one in for you.

## Variables

A variable remembers something: a score, who is in the lead, whether a door was opened. Tick **per player** so every player has their own value (money), and **saved** to keep it across rounds and restarts. The last list says who shares it: this script, the whole schematic or package, or the whole server (every project with a variable of the same name).

Renaming a variable in the table also renames it in every formula that reads it. Words players read are never changed.

## Functions

A function is a list of blocks with a name and inputs, to use in several places. Add it below the events and call it with **Run a function**.

## Export

**F7** compiles the schematics with ProjectMER, writes the classic ZAMERT files and the logic, and copies everything to the server. The server notices the new files and loads them within a second.

- Mistakes are listed first. **Let me fix it** shows the first one. **Export anyway** sends it all; the events with a mistake stay off, everything else works.
- Two things with the same name, or a component whose data cannot be read, stop the export: nothing is changed on the server.
- A package you renamed or deleted is removed from the server too.

When the scene has a [Mod](mods.md) object, F7 packs everything into one `.zmod` file instead and sends that.

When the server is on another computer, turn off **Send to this server** in the settings and copy the files from the export folder.
