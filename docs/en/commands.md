# Commands and config

[Manual](index.md) · [Mods](mods.md) · [Commands and config](commands.md) · [Packages](packages.md) · [Classic config](server.md)

## The `zamert` command

`zamert` (short `zm`) works in Remote Admin and in the server console. Anything that changes something needs the permission `zamert.<sub-command>` or `zamert.*`; the console may do everything.

| Command | Does |
|---|---|
| `zamert` or `zamert status` | Version, packages, schematics with logic and running scripts. |
| `zamert help` | Lists every sub-command. |
| `zamert mods` | Lists the [mods](mods.md). |
| `zamert mod info\|enable\|disable\|reload <id>` | One mod. |
| `zamert packages` | Lists the packages and whether they run. |
| `zamert reload [name]` | Loads a package or schematic logic again, or all of them. |
| `zamert errors [clear]` | The latest problems, with the block they happened in. |
| `zamert trace on\|off` | Writes every block that runs to the console. Turn it off again afterwards. |
| `zamert vars [project]` | The values of variables. |
| `zamert signal <name> [player]` | Sends a signal, like the block **Send a signal**. |
| `zamert give <player> <item>` | Gives an item or custom item. |
| `zamert role <player> <role>` | Turns players into a role or custom role. |
| `zamert items`, `zamert roles` | Lists custom items and roles. |
| `zamert where` | Your room and your position in it, for placing things in mods. |
| `zamert guide [room\|all]` | Writes the shape of rooms for the [room guides](mods.md#where-structures-appear) in Unity. |
| `zamert data delete <project> [user]` | Deletes saved variables. |
| `zamert catalog` | Where the block list for Unity is. |
| `zamert prefabs [filter]` | Names of the game's network prefabs. |
| `zamert audio` | Forgets loaded sounds, so changed files are read again. |

## Config

The `nextgen` section of ZAMERT's config file:

| Key | Default | Means |
|---|---|---|
| `enabled` | `true` | ZAMERT Nextgen on or off. The classic components work either way. |
| `language` | `en` | Language of messages: `en`, `tr`, `ru`, `zh`, `ko`, or `auto` to follow the computer. |
| `hot_reload` | `true` | Loads packages, schematic logic and mods again when their files change. |
| `mods_enabled` | `true` | Loads mods from `configs/ZAMERT/Mods`. |
| `disabled_mods` | | Ids of mods that stay off. |
| `disabled_packages` | | Packages that stay off. |
| `allow_server_commands` | `true` | Lets scripts run server commands. |
| `allow_moderation` | `true` | Lets scripts kick, ban and mute players. |
| `allow_web_requests` | `false` | Lets scripts send web requests, for example to Discord. |
| `max_blocks_per_frame` | `2000` | A script that runs more blocks than this gives the frame back, so the server never freezes. |
| `hud_refresh_seconds` | `0.5` | How often HUD texts are redrawn. |
| `show_details` | `false` | Adds technical details to error messages, for bug reports. |

## Folders

Everything is below `LabAPI/configs/ZAMERT/`.

| Folder | What is in it |
|---|---|
| `Mods/` | Installed mods: `.zmod` files or folders. |
| `Packages/` | Server-wide logic, one file each. |
| `Settings/` | Settings of projects, for server owners to change. |
| `Data/` | Saved variables. |
| `ModData/` | What mods installed; managed by ZAMERT. |
| `Guides/` | Room shapes written by `zamert guide`. |
| `zamert-catalog.json` | Every block this server knows. The Unity tools read it. |
