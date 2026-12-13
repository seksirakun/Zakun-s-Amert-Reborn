# Packages and the server

[Manual](index.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [For developers](developers.md)

Logic lives in one of two places.

| | Schematic logic | Package |
|---|---|---|
| Sits on | objects of a schematic | an empty object with **Package (server-wide)** |
| Runs | while the schematic is in the map, once for every copy of it | all the time, from server start on |
| File | `{Name}-Nextgen.json` next to `{Name}.json` | `LabAPI/configs/ZAMERT/Packages/{Name}.json` |
| Good for | doors, buttons, traps, arenas | economy, commands, custom roles, game modes, welcome messages |

Both are made the same way. A package is what used to need a plugin.

## Sharing a package

When it needs a map, sounds or schematics, share a [mod](mods.md) instead. A package on its own is a single JSON file. Put it into the `Packages` folder of another server and it runs. `ZAMERT Nextgen > Open a project file…` turns the file back into objects in Unity.

A package can do a lot, so only install packages from people you trust, or switch off what it must not do:

```yaml
nextgen:
  # Lets scripts run server commands. Turn it off if you install packages you do not trust.
  allow_server_commands: true
  # Lets scripts kick, ban and mute players.
  allow_moderation: true
  # Lets scripts send web requests, for example to a Discord webhook.
  allow_web_requests: false
```

## Folders on the server

Everything is below `LabAPI/configs/ZAMERT/`.

| Folder | What is in it |
|---|---|
| `Packages/` | One file per package. |
| `Settings/` | One file per project that has settings. Change a value, save, done. |
| `Data/` | Saved variables. `{Project}.json`, and `_server.json` for variables shared by the whole server. The previous version of a file stays next to it as `.bak`. |
| `zamert-catalog.json` | Every block, event and value this server knows. The Unity tools read it. |

## Changes without a restart

The server notices when a package, a settings file or the logic of a schematic changes, and loads it again. Only that project starts over; variables that are not saved begin anew. F7 in Unity uses exactly this: export, and the running server has the new logic a second later.

Schematic **objects** are different. ProjectMER reads them when the schematic is spawned, so new objects appear the next time it is spawned.

## Saved variables

Tick **saved** on a variable and it survives rounds and restarts. Together with **per player** every player has their own value, kept under their user id. Numbers, texts, yes/no, positions, colours, game values and lists of them can be saved.

| Scope | Shared by |
|---|---|
| this script | nobody. Every copy of the schematic has its own. |
| whole schematic / whole package | all scripts of the schematic or package |
| whole server | every project that has a variable with the same name and this scope |

## When something does not work

The server console says where the problem is in the words of the studio: package, script, event, block number. The same problem is written once, not every second.

```
[ZAMERT] Shop › Buy › When the command buy is used › block 3 (Give an item): There is no item called 'Medkitt'. Did you mean Medkit?
```
