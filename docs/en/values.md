# Values and formulas

[Manual](index.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [For developers](developers.md)

Most fields need no typing: a number box, a list, a colour, an object from the scene. Press the small button at the end of a field and choose **Formula** when the value has to be worked out while the server runs. The **▾** button lists everything that can stand in that place, so you do not have to remember names.

Capital and small letters do not matter. Text stands in quotes: `"hello"`.

## Where values come from

| Written | Means |
|---|---|
| `player` | The player the event is about, or the one a *For each player* block is handling. |
| `attacker`, `damage`, `item`, `door`, … | What the event gives you. The event card lists them after *Gives you*. |
| `this` | The object the script sits on. Not in packages, they have no object. |
| `score` | A variable of this script, the project or the server. |
| `money[player]` | A variable that is kept per player. `money` alone is the value of `player`. |
| `everyone`, `alive`, `scps`, `roundTime` | Ready-made values. |
| `ClassD`, `Medkit`, `Lcz914` | Values of a game list. Write `RoleTypeId.ClassD` when the place does not say which list is meant. |
| `Round.IsStarted`, `Server.PlayerCount` | Things of LabAPI that exist once. |

A dot leads to what something has: `player.Nickname`, `player.Room.Name`, `player.CurrentItem.Type`. Everything public in LabAPI can be read this way, and *Set a value* changes whatever can be changed, for example `player.Health` or `door.IsLocked`.

Some values exist only for a certain kind of thing. `player.CurrentItem.Levels` works for a keycard and gives nothing for everything else.

Nothing breaks when something is missing. `attacker.Nickname` is empty when nobody attacked, a block that needs a player does nothing without one.

## Comparing

| Written | Means |
|---|---|
| `player.Role == ClassD` | is |
| `player.Role != ClassD` | is not |
| `score > 3`, `>=`, `<`, `<=` | bigger, at least, smaller, at most |
| `player.Role in [ClassD, Scientist]` | is one of |
| `player.Role not in [ClassD, Scientist]` | is none of |
| `names contains "Steve"` | a list has it, or a text contains it |
| `a and b`, `a or b`, `not a` | both, at least one, the opposite. `ve`, `veya`, `değil` work too. |

## Calculating

`+ - * / % ^` and brackets. `"Score: " + score` joins text. `player.Position + vec(0, 2, 0)` is two metres above the player.

`score > 10 ? "many" : "few"` picks one of two. `attacker.Nickname ?? "nobody"` uses the second when the first is empty.

## Text with values in it

Text fields take values in curly brackets:

```
{player.Nickname} has {money} coins. Round time: {roundTime:mm:ss}
```

After a colon stands the format: `{hp:0}` without decimals, `{speed:0.0}` with one, `{seconds:m:ss}` as a clock. Write `{{` for a real bracket. Game tags such as `<color=red>` and `<size=30>` work as usual.

## Functions

The **▾** button shows all of them with an explanation. The ones used most:

| Function | Gives |
|---|---|
| `random(1, 6)` | A whole number from 1 to 6. With decimals in, decimals out. |
| `chance(25)` | Yes in one of four cases. |
| `distance(player, this)` | Metres between two things. |
| `count(scps)` | How many are in a list. |
| `pick(alive)` | One of them at random. |
| `where(alive, x => x.Health < 50)` | Only those that fit. `x` stands for one of them. |
| `best(everyone, x => money[x])` | The one with the most. `least` gives the one with the fewest. |
| `without(everyone, [player])` | The list without some of it. |
| `map(alive, x => x.Nickname)` | One thing from each. |
| `join(names, ", ")` | One text out of a list. |
| `clamp(value, 0, 100)` | Keeps a number between two limits. |
| `clock(75)` | `1:15` |
| `bar(hp, 100, 10)` | `███░░░░░░░` for a HUD. |
| `hue(roundTime * 40)` | A colour that runs through the rainbow. |

## Mistakes

The studio checks while you type. A red line says what is wrong and, when it can, offers the right spelling on a button. An event with a mistake stays off on the server. All others keep running.
