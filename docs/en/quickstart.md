# Quickstart: your first mod

[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md)

In about fifteen minutes you make a button that heals whoever presses it, standing on the surface, packed as a mod.

You need: an SCP:SL dedicated server with ProjectMER and ZAMERT, and your ProjectMER map project in Unity with ZAMERT's tools ([Install](install.md)).

## 1. Get the room

Start the server and type in its console:

```text
zamert guide Outside
```

In Unity choose **ZAMERT Nextgen > Add a room guide…** and pick `Outside.obj`. The surface appears in your scene.

## 2. Build something

1. Make a new schematic the ProjectMER way and call it `HealingButton`. Put a small red cube in it: the button. A second, bigger cube under it makes a stand.
2. In the Hierarchy, drag `HealingButton` **onto the guide**, so it becomes its child, and move it where you want it on the surface.

## 3. Say what happens

1. Select the button cube.
2. Press **F8** to open the studio, then **Add logic**.
3. **When something happens… > A player uses the object.**
4. In **All blocks** on the right, add **Heal players**. Keep `player`, set the amount to `25`.
5. Add **Show a hint**: `You feel better, {player.Nickname}!`
6. Under the event, open **+ limits…** and set 10 seconds between two runs, so the button cannot be spammed.

The top of the studio says **ready** when nothing is wrong.

## 4. Make it a mod

**GameObject > ZAMERT Nextgen > Mod.** Call it `Healing Button`; the id becomes `healing-button`.

## 5. Press F7

The mod file is written, sent to your server and loaded at once. Start a round, walk to your button and press **E**.

The file is in your export folder under `ZAMERT-Mods/healing-button.zmod`. Give it to any server owner: they drop it into `LabAPI/configs/ZAMERT/Mods/` and have your button too.

## Next

- Change the event, the blocks and the values: everything is in the [studio](studio.md).
- Read how [mods](mods.md) work, and take apart the examples in the [cookbook](cookbook.md).
