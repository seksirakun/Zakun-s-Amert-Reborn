# All blocks

[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [Panels and SCP:SL 15.0](game15.md) · [All blocks](blocks.md) · [Commands and config](commands.md) · [For developers](developers.md)

Everything the studio offers. Titles are shown as the studio shows them. Generated from the block list of the server.

## Blocks

### Variables

| Block | Fields | What it does |
|---|---|---|
| **Add to a list** | List variable, What, Only once | Turn on 'only once' to keep the same thing from being in the list twice. |
| **Add to a number** | Number, Amount | A negative amount subtracts. |
| **Empty a list** | List variable | Removes everything from it. |
| **Remove from a list** | List variable, What | Removes every element equal to the value. |
| **Set a value** | What, New value | Changes a variable or a property, for example score or player.Health. A new name creates a temporary variable. |

### This event

| Block | Fields | What it does |
|---|---|---|
| **Allow the event** |  | Takes back a cancel made by an earlier script. *(advanced)* |
| **Cancel the event** |  | Stops the game from doing what it was about to do. Must come before any Wait. |

### Map objects

| Block | Fields | What it does |
|---|---|---|
| **Attach to a player or object** | Object, To, Offset, Turn with it | The object follows the player or object around, at this distance. 'Turn with it' also turns the offset and the object when the leader turns. It lets go when the player dies or leaves. |
| **Change a light** | Object, Brightness, Colour, Reach (metres), Seconds, Wait until done | Changes the brightness, colour and reach of a light, or of every light inside the object. Leave a field empty to keep it as it is. Brightness 0 turns the light off. *(may wait)* |
| **Change the text of an object** | Object, Text | Changes what a Text object shows. It also works on everything inside the object. |
| **Copy an object** | Object, Position, Rotation | Makes a copy of the object with everything inside it and gives it back, so you can store it. Shapes, lights and texts are copied, hidden ones stay hidden; doors, items and interactions are not. Empty position and rotation keep the original's. |
| **Detach from what it follows** | Object | Stops the object following a player or object. It stays where it is. |
| **Hide an object** | Object | Makes the object and everything inside it invisible and not solid. A hidden object cannot be used or looked at. Show brings it back. |
| **Make a light flicker** | Object, Seconds, Wait until done | The light flickers like a broken lamp and then returns to how it was. 0 seconds goes on until you stop it. *(may wait)* |
| **Make an object blink** | Object, Times, Seconds each, Wait until done | The object disappears and appears again, each for this many seconds. 0 times goes on until you stop it. It is visible again afterwards. *(may wait)* |
| **Make an object look at a player** | Object, Player, Only sideways | The front of the object (its blue arrow) keeps turning towards the player until you stop it. 'Only sideways' keeps it upright. |
| **Make an object solid or not** | Object, Solid | Solid objects stop players and bullets; others can be walked through. Works on everything inside the object too. |
| **Move along points** | Object, Points, Speed (metres per second), When it reaches the end, Face the way it goes, Wait until done | Goes to the first point, then the next, and so on. Points can be positions, objects or players: [point("a"), point("b")]. 'Loop' starts again, 'back and forth' turns around at the end. Waiting only makes sense for 'once'. *(may wait)* |
| **Move an object by** | Object, Offset, Seconds, Movement, Wait until done, Measured in | Slides the object by this many metres. 'Own direction' measures along where the object faces. A new move replaces the one that is running; what is inside the object moves along. *(may wait)* |
| **Move an object to** | Object, Position, Seconds, Movement, Wait until done, Measured in | Moves the object to a position, or to where another object, a player or a room is. 'Inside its parent' measures from the object it sits in. *(may wait)* |
| **Paint an object** | Object, Colour, Seconds, Wait until done | Fades the colour of the object, or of everything inside it, to this colour. Lights change colour too. *(may wait)* |
| **Play an animation** | Object, Animation, Speed | Plays the animation state with this name from its beginning. The animator is found on the object or inside it. The name must be written exactly as in Unity. |
| **Remove an object** | Object | Removes the object and everything inside it. Players, rooms and doors of the facility cannot be removed this way. |
| **Repair an object** | Object, Health to give back | Gives health back to an object that can be hit, up to its full health. 0 repairs it completely, also when it was broken. An object that is not hit by anything has no health to repair. |
| **Resize an object** | Object, Size, Seconds, Movement, Wait until done, Multiply the current size | Changes the size of the object and of everything inside it. With 'Multiply', the numbers are used as factors of the current size: 2 makes it twice as big. *(may wait)* |
| **Set a value of an animator** | Object, Name, Value | Changes a parameter of the animator on the object or inside it. A trigger needs no value; for a yes or no value, empty means yes. |
| **Show an object** | Object | Makes the object and everything inside it visible again, and solid again if it was before it was hidden. |
| **Spawn a light** | Position, Colour, Brightness, Reach (metres), Seconds to stay | Makes a lamp that shines in all directions and gives it back. 0 seconds keeps it until the project ends. |
| **Spawn a shape** | Shape, Position, Rotation, Size, Colour, Solid, Seconds to stay | Makes a simple shape and gives it back, so you can store it. The size is the real width, height and depth in metres. A plane lies flat, a quad faces forward. 0 seconds keeps it until the project ends. |
| **Spawn a text** | Text, Position, Rotation, Size, Seconds to stay | Makes a text that hangs in the air and gives it back, so you can change it later with 'Change the text of an object'. 0 seconds keeps it until the project ends. |
| **Spin an object** | Object, Degrees per second, Around, Axis measured in | Keeps turning until you stop it. A speed of 0 stops it. The axis 0, 1, 0 turns around the upright axis; use a negative speed to turn the other way. |
| **Stop all movement of an object** | Object | Stops moving, turning, resizing, spinning, travelling, following, looking, blinking, painting and flickering. The object stays as it is at that moment. |
| **Turn an object by** | Object, Degrees, Seconds, Movement, Wait until done, Measured in | Turns the object by these degrees: first is tilting up and down, second is turning left and right, third is rolling. 360 is a full turn. *(may wait)* |
| **Turn an object to** | Object, Rotation, Seconds, Movement, Wait until done, Measured in | Turns the object to this rotation in degrees, or to the way another object, a player or a room is turned. 'Inside its parent' measures from the object it sits in. *(may wait)* |

### Players

| Block | Fields | What it does |
|---|---|---|
| **Change gravity** | Players, Strength | 1 is normal, 0.3 floats, 0 does not pull at all and a negative number pulls upwards. It stays until you change it again, also after respawning. |
| **Change role** | Players, Role, Go to the spawn point, Get the starting items | For a role you made yourself use 'Give a custom role'. |
| **Change size** | Players, Size, Width | 1 is normal, 2 is twice as big. Width 0 keeps the width in step with the size. It stays until you change it again, also after respawning. |
| **Change the badge** | Players, Text, Colour | The badge is the coloured text next to the name in the player list. The game does not allow < > [ ] in it; they become round brackets. Leave the text empty to give them their own badge back. |
| **Change the shown name** | Players, Name | Everyone sees this name above the player. Leave it empty to show the real name again. |
| **Change walking speed** | Players, Percent, Seconds | 100 is normal, 150 is one and a half times as fast, 50 is half as fast, 0 stops them. 0 seconds keeps it until they die. It replaces earlier speed changes of this block. |
| **Disguise as another role** | Players, Looks like, Seconds | The others see the model of that role. The player keeps the real role and sees themselves normally. 0 seconds keeps it until you undo it, they die or get a new role, the round ends or this project stops. |
| **End a disguise** | Players |  |
| **Free handcuffed players** | Players |  |
| **Freeze players** | Players, Seconds | They cannot walk, but can still look around. 0 seconds keeps them frozen until you unfreeze them. |
| **Give a custom role** | Players, Role | Pick one of your own roles. A normal role such as ClassD works too. |
| **Give a shield** | Players, Shield, Loss per second, Damage it absorbs (%) | The shield takes damage before health does. With 0 loss per second it stays until it is used up. |
| **Handcuff players** | Players, Cuffed by, Drop their items | A handcuffed player cannot use items; SCPs cannot be handcuffed. With an enemy as 'Cuffed by' it is a real handcuffing: the items drop, escaping counts for that side, and the cuffs fall off when they are over 90 metres apart. |
| **Heal players** | Players, Health | Never goes above the player's maximum health. |
| **Hurt players** | Players, Damage, Reason, Attacker | Without an attacker the reason is shown on the death screen. With an attacker the kill counts for them, and the server's friendly fire rules apply. |
| **Kill players** | Players, Reason | The reason is shown on the death screen. |
| **Make players invisible** | Players, Seconds | Other players cannot see them. 0 seconds keeps it until you make them visible again. |
| **Make players jump** | Players, Strength | 0 as strength is a normal jump. Higher values jump higher. |
| **Make players visible again** | Players |  |
| **Push players** | Players, Direction, Strength | The strength is in metres per second; 8 is a clear shove. Walls stop the push. |
| **Send to the spawn point** | Players | Starts their role again, so health is full. Dead players are not brought back. |
| **Set health** | Players, Health, Maximum health | To make someone tougher, give a new maximum as well. 0 as maximum keeps the current one. The health is at least 1, use Kill to kill. |
| **Set hume shield** | Players, Hume shield | The hume shield protects SCPs. The maximum grows along when the amount is higher. |
| **Set stamina** | Players, Percent | 100 is full, 0 is empty and the player cannot sprint. |
| **Show a text under the name** | Players, Text | Everyone who looks at the player sees it. Leave it empty to remove it. Some formatting tags are not allowed by the game. |
| **Swap two players** | First player, Second player |  |
| **Teleport to a place** | Players, Place, Stand on the floor | A place can also be a player, an object or a room. Nothing happens when the place does not exist, such as a dead player. |
| **Teleport to a point** | Players, Point, Turn the way it faces | The points are the ones you placed in Unity. They can also turn the player the way the point faces. |
| **Teleport to a random room of a zone** | Players, Zone | Every player gets a room of their own, picked by chance. |
| **Teleport to a room** | Players, Room | If the room exists more than once, one of them is picked. Nothing happens when the map has no such room. |
| **Turn bypass on or off** | Players, On | In bypass mode every door opens for the player. |
| **Turn god mode on or off** | Players, On | In god mode nothing can hurt the player. |
| **Turn noclip on or off** | Players, On | While it is on the player flies and goes through walls, from that moment until you turn it off or their role changes. |
| **Turn to look at a place** | Players, Place | The place can also be a player or an object. |
| **Unfreeze players** | Players |  |

### Inventory

| Block | Fields | What it does |
|---|---|---|
| **Add ammo** | Players, Ammo, Bullets | Adds to what the player already has. A negative number takes bullets away. |
| **Drop everything** | Players | Items and ammo fall to the floor where the player stands. |
| **Drop the item in the hand** | Players |  |
| **Give a candy** | Players, Candy | The candy goes into the candy bag of SCP-330. The player gets a bag when there is room for it. |
| **Give a custom keycard** | Players, Name, Containment level, Armory level, Admin level, Card colour, Level colour, Text colour, Holder, Label | Levels go from 0 (none) to 3. Colours can be written like #FF8800. An empty holder shows the name of the player. Nothing happens when the inventory is full. |
| **Give an item** | Players, Item, Count, Inventory full | Ammo is added to the ammo of the player, one box per count. 'Inventory full' says what happens when there is no room. Gives back how many items were handed out. |
| **Give the inventory back** | Players, Take what they have now first | Gives back what 'Remember the inventory' saved. Nothing happens for players who have nothing saved. What does not fit falls to the floor. |
| **Remember the inventory** | Players, Take everything away afterwards | For minigames: save it now and give it back later with 'Give the inventory back'. Weapons keep their loaded ammo and attachments, and the candy bag its candies. It is forgotten when the project stops, the round restarts or the player leaves. |
| **Set ammo** | Players, Ammo, Bullets | The number of bullets the player carries, not counting what is inside a weapon. |
| **Take an item into the hand** | Players, Item | Only works if the player has the item. Leave the item empty to put everything away and have empty hands. |
| **Take everything away** | Players, Take the ammo too | Takes all items and, if you want, all ammo too. |
| **Take items away** | Players, Item, Count | The items disappear. For ammo the count is the number of bullets. Gives back how many were taken. |

### Status effects

| Block | Fields | What it does |
|---|---|---|
| **Give a status effect** | Players, Effect, Strength, Seconds | The strength goes from 1 to 255; what it means depends on the effect. 0 seconds keeps the effect until the player dies. Giving the effect again replaces the old one. |
| **Outline an item on the ground** | Item on the ground, Color, Seconds, Through walls, Who sees it, Thickness, Fill the item, Name | A coloured line around an item that lies on the ground, if you like also visible through walls. It goes away when somebody takes the item. |
| **Outline players** | Players, Color, Seconds, Through walls, Who sees it, Thickness, Fill the body, Name | A coloured line around the body, if you like also visible through walls. It stays when the player changes role. |
| **Remove outlines** | Players, Name, Item on the ground | Only outlines of this project. An empty name removes all of them. Give an item on the ground to clear that one too. |
| **Take a status effect away** | Players, Effect |  |
| **Take all status effects away** | Players | Good and bad effects both go. This also ends freezing, invisibility and speed changes. |

### Damage and explosions

| Block | Fields | What it does |
|---|---|---|
| **Hurt everyone in an area** | Place, Radius (metres), Damage, Fall-off, Reason, Attacker | Hurts everyone who is there, NPCs too. With fall-off the damage is full in the middle and gets smaller towards the edge. Walls do not stop it. Gives back how many were hurt. |
| **Make a flash** | Place | A flashbang that goes off at once. It blinds everyone who can see it, most of all those who look at it. |
| **Make an explosion** | Place, With damage, Attacker | A grenade explosion that also damages doors. Without damage it only looks and sounds like one. With an attacker the kills count for them and the server's friendly fire rules apply; without one nobody is spared. |
| **Place a dead body** | Place, Role, Name, Reason, Turn (degrees) | The reason is shown when someone inspects the body. Not every role leaves a body. |
| **Place a hazard** | Place, Kind, Size, Seconds | A tantrum is the slime of SCP-173, a sinkhole slows players down and an amnesia cloud is the one of SCP-939. It stays for the given seconds, with 0 until the project stops. Size 2 covers twice as far. |
| **Show a hit marker** | Players, Size | The small cross on the screen that tells a shooter they hit something. Size 1 is normal. |
| **Throw a grenade** | From, Direction, Type, Speed, Fuse seconds, Thrower | The speed is in metres per second. 0 seconds uses the normal fuse time of the grenade. The thrower gets the kills and friendly fire rules apply; without a thrower nobody is spared. |

### Messages and HUD

| Block | Fields | What it does |
|---|---|---|
| **Change the text of a HUD element** | HUD element, Text, Players | The text is worked out now and stays as it is until the project stops. Leave it empty to get the original text back. |
| **Hide a HUD element** | HUD element, Players | Also hides elements that are set to be always on. |
| **Remove a text from the screen** | Name, Players | Works for texts and countdowns shown by this project. A countdown that is removed never sends its signal. |
| **Remove announcements** | Players | Removes every announcement that is still on the screen. |
| **Show a HUD element** | HUD element, Players | Shows an element made in the HUD list of the project. It stays until you hide it. Its 'Visible when' condition still applies. |
| **Show a hint** | Players, Text, Seconds | Without a HUD a new hint replaces the one before it. Next to a HUD the newest three are shown under each other. |
| **Show a hint with the player's own key** | Players, Text, Key, Seconds | [key] in the text becomes the key this player has chosen for the menu entry, so the hint is right for everybody. The HUD steps aside while the hint is on the screen. |
| **Show a text on the screen** | Players, Text, Height, Alignment, Size, Seconds, Name | A text without a HUD element. Showing another one with the same name replaces it, and an empty text removes it. |
| **Show an announcement** | Players, Text, Seconds, Replace earlier ones | The big message at the top of the screen. Turn on 'Replace earlier ones' to remove the announcements still on the screen. |
| **Start a countdown** | Players, Seconds, Text, Signal at the end, Height, Alignment, Size, Name | Shows the time that is left and sends the signal once at 0. Starting one with the same name replaces it. |
| **Write to the player console** | Players, Text, Color | The player opens the console with the key below Escape. |

### Panels on the screen

| Block | Fields | What it does |
|---|---|---|
| **Change a panel** | Name, Players, Text, Title | Works on a panel or table that is on the screen. An empty title leaves the title as it is. |
| **Cinema bars** | Players, On, Color, Seconds to slide | Two bars slide in at the top and the bottom of the screen, as in a film scene. |
| **Fade back** | Players, Seconds | Ends a fade of this project. |
| **Fade the screen** | Players, Color, Seconds to cover, Seconds covered, Seconds to come back | The whole screen slowly turns into one colour and back. Useful when moving players. 0 seconds keeps it until 'Fade back'. |
| **Fill a bar over time** | Players, Title, Seconds, Signal at the end, From percent, To percent, Place, Color, Letter size, Width, Name | The bar moves by itself, goes away at the end and sends the signal once. Remove it before the end and the signal is never sent. [time] in the title becomes the time that is left. |
| **Remove a panel** | Name, Players | Works for panels, tables, bars, titles and fades of this project. An empty name removes all of them. |
| **Set a bar** | Name, Players, Percent, Title | Works on a bar that is on the screen. An empty title leaves the title as it is. |
| **Show a bar** | Players, Title, Percent, Place, Seconds, Color, Letter size, Width, Name | A bar that is as full as you say. Change it later with 'Set a bar'. |
| **Show a big title** | Players, Title, Line below, Seconds, Color, Letter size | Big letters in the upper middle of the screen that fade in and out, with a smaller line below. |
| **Show a notification** | Players, Text, Title, Seconds, Color, Place | A small box that fades in and out. Several stand under each other, the oldest goes away when there are more than five. |
| **Show a panel** | Players, Title, Text, Place, Seconds, Color, Letter size, Width, Name | A box with a title and a text. Panels at the same place are stacked under each other. Players can turn these panels off in the game settings. |
| **Show a ranking** | Players, Who is ranked, Variable, Title, How many, Place, Seconds, Color, Name | Sorts players by a variable that is separate for every player, the highest first. It keeps itself up to date while it is on the screen. |
| **Show a table** | Players, Title, Rows, Place, Seconds, Color, Letter size, Width, Name | Every line is a row. Put \| between the columns, for example: Kills \| 12. |

### Sound

| Block | Fields | What it does |
|---|---|---|
| **Announce the death of an SCP** | SCP, Cause, Own words | Says 'SCP number … terminated' like the game does. Use it while the player is still that SCP; the game announces real deaths by itself. Does nothing for players who are not SCPs. Several announcements close together are said as one. |
| **Change the volume of a sound** | Name, Volume (%) | Works while the sound plays. 0 makes it silent without stopping it. |
| **Play a sound at a place** | Place, Sound, Volume (%), Reach (metres), Repeat, Name | Everyone within the reach hears it. Give it a name to stop it later or change its volume. Only .ogg files from the audio folder work. |
| **Play a sound for players only** | Players, Sound, Volume (%), Repeat, Name | Only these players hear it, wherever they are. Nobody in the room hears it. |
| **Play a sound on an object** | Object, Sound, Volume (%), Reach (metres), Repeat, Name | The sound moves with the object and stops when the object is removed. |
| **Say something with CASSIE** | Words, Subtitle, Background noise, Glitches, Wait until it is said | The facility voice. It only speaks words from the CASSIE word list; other words are skipped. Subtitles are made from the words unless you write your own. *(may wait)* |
| **Stop CASSIE** |  | Cuts off the announcement that is being said and drops the ones waiting. |
| **Stop a sound** | Name | Stops the sound that was started with this name. Leave the name empty to stop every sound of this project. |

### Items and pickups

| Block | Fields | What it does |
|---|---|---|
| **Change the size of an item on the ground** | Item on the ground, Size | 1 is the normal size. The item is shown again to the players so they see the new size. |
| **Drop loot** | Loot table, Position, Push it | Draws from a loot table and puts everything that came out on the ground. The result is how many items were dropped. |
| **Give loot** | Players, Loot table, Drop what does not fit | Draws from a loot table and gives everything that came out. What does not fit in the inventory is dropped at the player's feet, if you want that. The result is how many items were given or dropped. |
| **Lock or unlock an item on the ground** | Item on the ground, Locked | A locked item cannot be picked up by anyone until it is unlocked. |
| **Put an item in a locker** | Item, Near, Kind of locker, Farthest | Puts the item in the nearest locker, in a chamber made for it when there is one. The kind narrows the search to lockers whose name contains it, for example Pedestal or Rifle. The result tells if the item was put in. |
| **Remove an item from the ground** | Item on the ground | Takes the item away for good. Nothing happens when it is already gone. |
| **Remove items from the ground** | Item, Distance, Around | Removes all items of one kind that lie on the ground. A distance of 0 means the whole map. The result is how many were removed. |
| **Spawn an item** | Item, Position, How many, Push it | Puts items on the ground. The result is the first one made; it is empty when nothing could be made, for example when the round limit of a custom item is used up. |
| **Turn the held item into another** | Players, New item | The item in the hand is replaced and the new one is taken in hand. Players holding nothing are left alone. The result is the new item of the first player. |

### Roles

| Block | Fields | What it does |
|---|---|---|
| **Give a custom role** | Players, Custom role | The player gets the base role with its items, size, effects and spawn from the role. |
| **Take a custom role away** | Players | They keep the base role but lose the special size, info text and effects. Players without a custom role are not touched. |

### NPCs

| Block | Fields | What it does |
|---|---|---|
| **Bring in an NPC** | NPC | Puts an NPC of this project on the map. If it is already there nothing happens. The NPC is given back as a player. Before the round has started it waits for the start. *(may wait)* |
| **Create an NPC** | Name, Position, Role, Custom role, Id, Cannot be hurt, Turn towards players within, Players can talk within | Makes a new character. It is given back as a player, so you can store it and give it orders. It goes away with the project. Before the round has started it waits for the start. *(may wait)* |
| **Let an NPC wander around** | NPC, Wander, How far | It picks places of its own, finds the way there, waits a moment and goes on. Near where it started when a distance is given, otherwise anywhere in its zone. 'thisNpc' is the NPC this script is about. |
| **Make an NPC follow a player** | NPC, Player, Distance | Keeps walking after the player and stays that far away. It stops when the player dies or leaves, or with 'Stop an NPC'. 'thisNpc' is the NPC this script is about. |
| **Make an NPC hold an item** | NPC, Item | The NPC takes the item in its hand. If it does not have it, it is given one. 'thisNpc' is the NPC this script is about. |
| **Make an NPC look somewhere** | NPC, At | It keeps looking there while it stands still. Leave the position empty to let it turn towards players again. 'thisNpc' is the NPC this script is about. |
| **Make an NPC say something** | NPC, Text, Seconds, Heard within | Players near the NPC see the text as a hint with its name. 'thisNpc' is the NPC this script is about. |
| **Make an NPC shoot or attack** | NPC, Times, Seconds between | The NPC fires or swings what it holds, towards where it looks, and never runs out of ammo. Combine it with 'Make an NPC look somewhere'. 'thisNpc' is the NPC this script is about. |
| **Make an NPC walk** | NPC, To, Wait until it is there | Finds its own way around walls, up stairs and through doors, and opens the doors it may open. When there is no way, it goes as far as it can and 'When an NPC cannot get through' runs. The result is yes when it got there (only when waiting). 'thisNpc' is the NPC this script is about. *(may wait)* |
| **Remove an NPC** | NPC | Takes the NPC off the map. It can be brought in again later. 'thisNpc' is the NPC this script is about. |
| **Start or stop an NPC's patrol** | NPC, Patrol | Only NPCs with patrol points can patrol. 'thisNpc' is the NPC this script is about. |
| **Stop an NPC** | NPC, Also stop patrolling | It stops walking or following where it stands. With 'Also stop patrolling' it stays until you start the patrol again. 'thisNpc' is the NPC this script is about. |

### Commands

| Block | Fields | What it does |
|---|---|---|
| **Answer the command** | Text, It worked | Sets what the player sees after typing the command. Use it before any wait. Without it they only see a short confirmation. |

### Zones

| Block | Fields | What it does |
|---|---|---|
| **Switch a zone on or off** | Zone, State | A zone that is off holds nobody: nobody enters it, 'inZone' says no, and players who were inside leave it. Zones start on unless they were switched off in Unity. |

### Doors and elevators

| Block | Fields | What it does |
|---|---|---|
| **Break doors** | Doors | Only doors that can be broken in the game break, such as the normal ones and checkpoints. Others stay as they are. |
| **Change the keycard a door needs** | Doors, Keycard permission | Choose none to make the doors open for everybody. Choosing several means a card with any of them works. |
| **Close doors** | Doors | Use doorsIn(room), doorsInZone(zone), doorNamed(name), nearestDoor(position) or allDoors to choose them. Elevator doors open and close with their elevator, so this leaves them alone. |
| **Lock doors** | Doors, Seconds, Position | Nobody can open or close a locked door: not with a keycard, not as SCP-079, not with a release lever. Seconds 0 keeps them locked until you unlock them. Locks of the game and of other scripts stay as they are. |
| **Lock elevators** | Elevators, Seconds | Nobody can call or use a locked elevator. Seconds 0 keeps it locked until you unlock it. |
| **Open doors** | Doors | Use doorsIn(room), doorsInZone(zone), doorNamed(name), nearestDoor(position) or allDoors to choose them. Elevator doors open and close with their elevator, so this leaves them alone. |
| **Place a new door** | Kind, Position, Rotation, Keycard permission, Open, Locked | Makes a real door that works like the ones of the game. It goes away together with this project. Store the result to open or lock it later. |
| **Repair doors** | Doors | Broken doors work again. |
| **Send elevators to the other floor** | Elevators | Use elevatorNamed(group), elevatorsInGroup(group) or allElevators to choose them. An elevator that is already moving finishes first. |
| **Switch doors** | Doors | Use doorsIn(room), doorsInZone(zone), doorNamed(name), nearestDoor(position) or allDoors to choose them. Elevator doors open and close with their elevator, so this leaves them alone. |
| **Unlock doors** | Doors, Every lock | Removes the lock made by 'Lock doors'. Turn on 'Every lock' to also remove locks of the game and of other scripts. |
| **Unlock elevators** | Elevators | Removes the lock made by 'Lock elevators'. |

### Rooms and lights

| Block | Fields | What it does |
|---|---|---|
| **Change the colour of the lights** | Rooms, Colour | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. |
| **Flicker the lights** | Rooms, Seconds | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. The lights flicker out, stay dark for that long and flicker back on by themselves. |
| **Give the lights their normal colour back** | Rooms | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. |
| **Lock down rooms** | Rooms, Seconds | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. Nobody can use the doors or elevators of the room meanwhile. Seconds 0 keeps them locked until you unlock them with 'Unlock doors'. |
| **Turn the lights off** | Rooms, Seconds | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. Seconds 0 keeps them off until you turn them on. |
| **Turn the lights on** | Rooms | Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them. |

### Map and schematics

| Block | Fields | What it does |
|---|---|---|
| **Change the time a generator still needs** | Generators, Seconds | The generator counts down while somebody is working on it and goes back up while nobody is. Read the time left with generator.RemainingTime. |
| **Change where a map teleport leads** | Teleport, Target | The old targets come back when this project stops. |
| **Fill lockers** | Lockers | Puts the items this kind of locker normally has into every empty drawer, also after the loot of the round is used up. Drawers that already have something are left alone. |
| **Load a map** | Map | Loads a MER map and everything in it. It is unloaded when this project ends, unless it was already loaded before. Loading a map that is already loaded loads it again. |
| **Open or close generator covers** | Generators, Open | Use generatorsIn(room) or allGenerators to choose them. |
| **Open or close lockers** | Lockers, Open | Opens or closes every drawer of the locker. Use lockersIn(room) or allLockers to choose them. |
| **Remove a schematic** | Object | Removes the whole schematic that this object belongs to, with everything inside it. Give it the result of 'Spawn a schematic' or schematic("name"). |
| **Send players to a map teleport** | Players, Teleport | Puts the players where they would come out. When several teleports share the id, each player gets a random one. |
| **Shock with tesla gates** | Gates | Plays the shock once. Whoever stands close to the gate is hurt as usual. Leave the gates empty to use all of them. |
| **Spawn a game prefab** | Prefab, Position, Rotation, Size | Spawns a ready-made thing of the game by its name, for example a workstation or a locker, and gives it back. Players, rooms, elevators and items cannot be spawned this way; items have their own blocks. |
| **Spawn a schematic** | Schematic, Position, Rotation, Size | Spawns a schematic from the MER folder and gives it back, so you can find parts of it or remove it. It goes away when this project ends. A name that does not exist is reported and nothing is spawned. |
| **Switch generators on or off** | Generators, Running | A generator that is switched on counts as done at once. Switching it off puts its progress back to the start. |
| **Switch tesla gates off** | Gates, Seconds | A switched off gate does not shock anybody. Seconds 0 keeps it off until you switch it on. Leave the gates empty to switch off all of them. |
| **Switch tesla gates on** | Gates | Undoes 'Switch tesla gates off'. Leave the gates empty to switch on all of them. |
| **Switch weapon workstations on or off** | Workstations, On | Use workstationsIn(room) or allWorkstations to choose them. |
| **Turn a map teleport on or off** | Teleport, On | A teleport that is off lets players walk through it. It is on again when this project stops. |
| **Unload a map** | Map | Removes everything the map spawned. Nothing happens when the map is not loaded. |
| **Unlock or lock generators** | Generators, Unlocked | A locked generator needs a keycard before players can open it. |

### Round

| Block | Fields | What it does |
|---|---|---|
| **Bring players into my lobby** | Players, Point, Role, Cannot be hurt | Only before the round starts. The players get the role, appear at the point and cannot be hurt. When the round starts they are handed back and get a role like everyone else, without you doing anything. |
| **Change the lobby countdown** | Seconds | Only works in the lobby, before the round has started. The countdown still waits for at least two players. |
| **End the round** | Winner | Shows the end screen and restarts the round after a few seconds. It ends even when the round is locked. It takes up to three seconds to show. Does nothing in the lobby or when the round is already over. |
| **Give players back to the game** | Players | Takes players out of your lobby before the round starts: they have no role again, like players who just connected. At the start of the round this happens by itself. |
| **Lock the lobby** | Locked | While the lobby is locked its countdown does not run and the round does not start. Undone when the round is over or this project goes away. |
| **Lock the round** | Locked | A locked round cannot end by itself, however few players are left. The 'End the round' block still works. Undone when the round is over or this project goes away. |
| **Only my scripts end the round** | On | While on, the normal end of the round (everyone on one side is gone) does not end it. Use it for game modes and end the round with 'End the round'. Undone when the round is over or this project goes away. |
| **Restart the round** | Fast restart | Ends the round at once, without the end screen. Fast restart skips the loading of the map where the game allows it. |
| **Show or hide the waiting screen** | Hidden | The game's own "waiting for players" screen. Hide it to show your own messages instead. It comes back by itself when this project goes away, and each new round starts with it shown, so hide it again at every start. |
| **Start the round** |  | Skips the lobby countdown. Does nothing when the round has already started. |

### Respawn waves

| Block | Fields | What it does |
|---|---|---|
| **Bring in a wave now** | Wave, With the arrival animation | Players who wait as spectators become the wave. Nothing happens when nobody is waiting. The result is how many came in (0 with the animation, as they arrive later). |
| **Bring waiting spectators in as a role** | Role, Custom role, Position, How many | Only spectators who may respawn are taken, in random order. Without a position they appear at the normal spawn of the role. The result is how many came in. |
| **Change the influence of a team** | Team, Amount, How | Influence grows when a team does well and gives its waves more tokens. A wave and its small wave share the same influence. |
| **Change the time until a wave** | Wave, Seconds, How | 'Set to' makes this the time that is left. 'Add' makes it longer, a negative number makes it shorter. The wave comes when it reaches 0. |
| **Change the tokens of a wave** | Wave, Amount, How | A wave needs at least one token to come. Every wave that comes uses one. |
| **Stop or allow waves** | Wave, Allowed | A stopped wave does not count down and does not come. Waves are allowed again when the round ends or this project stops. |

### Warhead and decontamination

| Block | Fields | What it does |
|---|---|---|
| **Allow the decontamination** |  | Undoes 'Stop the decontamination'. |
| **Close the blast doors** |  | The big doors that close in the last seconds of the warhead. |
| **Delay the decontamination** | Seconds | Moves the whole schedule back. A negative number brings it closer. It has no effect once the decontamination has started or was stopped. |
| **Explode the warhead now** |  | Skips the countdown. Everyone on the surface and in the facility is caught by the explosion as usual. |
| **Lock the warhead** | Locked | A locked warhead cannot be started or stopped by players. |
| **Move the warhead lever** | On | The lever has to be on before players can start the warhead at the surface panel. |
| **Open the blast doors** |  | The big doors that close in the last seconds of the warhead. |
| **Shake the screen like the warhead** |  | The shaking you feel when the warhead goes off, without the explosion. |
| **Start the decontamination now** |  | Skips the waiting. Everyone left in the light containment zone starts to melt. |
| **Start the warhead** | Seconds | Starts the countdown. Seconds 0 uses the normal countdown of the game. Does nothing while the warhead is locked or already counting. |
| **Stop the decontamination** |  | Switches it off, also when it has already started. 'Allow the decontamination' brings it back. |
| **Stop the warhead** | Even when the game refuses | The game does not let the warhead be stopped in its last ten seconds or while it is locked. Turn on 'Even when the game refuses' to stop it anyway. |

### SCP-914

| Block | Fields | What it does |
|---|---|---|
| **Start SCP-914** |  | Upgrades what lies in the intake chamber, just as if a player had turned the key. Nothing happens while it is already working. |
| **Turn the SCP-914 knob** | Setting | Rough ruins things, Very fine makes them the best. |

### SCP abilities

| Block | Fields | What it does |
|---|---|---|
| **Disguise SCP-953** | Players, Role, Pay with essence | Works on players who are SCP-953. Choose SCP-953 to show the real form. The result tells if at least one of them changed. |

### Server

| Block | Fields | What it does |
|---|---|---|
| **Ban players** | Players, Minutes, Reason | Keeps the players out for the given minutes. Players who are not real (dummies) are only removed. Needs AllowModeration in the config. |
| **Call a LabAPI method** | Method, On what | For everything that has no block of its own. Choose the method, then fill in what it needs. *(advanced)* |
| **Friendly fire** | On | On lets players hurt their own team. It goes back to how it was when the round ends or the schematic or package is removed. |
| **Kick players** | Players, Reason | Sends the players out of the server. They can join again. Needs AllowModeration in the config. |
| **Mute players** | Players | Nobody hears them in voice chat until they are unmuted or leave the server. Needs AllowModeration in the config. |
| **Run a server command** | Command, Typed in | Runs a command as if the server owner typed it, for example 'bc 5 Hello'. The answer of the command can be stored. Needs AllowServerCommands in the config. |
| **Send a Discord message** | Webhook address, Message, Name shown | Posts a message into a Discord channel through its webhook address. Mentions such as @everyone do not ping anybody. Messages are cut at 2000 characters. Needs AllowWebRequests in the config. |
| **Send a web request** | Address, JSON, How, Signal for the answer, Player to send along | Talks to a web address in the background; the game does not wait. Only https works. The text must be JSON. The answer can start a signal, with the answer text as its value. Needs AllowWebRequests in the config. |
| **Unmute players** | Players | Lets players speak again after 'Mute players'. Mutes given by the server's admins stay. Needs AllowModeration in the config. |
| **Write in the admin chat** | Text | Only players who can use the admin chat see it. |
| **Write to the server console** | Text | Useful to see what a script is doing. |

### Phones and recordings

| Block | Fields | What it does |
|---|---|---|
| **Hang up a phone** | Phone | Ends the ringing or the call of this phone. When only one other phone is left in the call, the game hangs that one up too. |
| **Make a phone ring** | Phone | The phone rings like a real call. Whoever presses the key on it answers. It stops by itself after a while. |
| **Pick up a phone** | Phone, Seconds to stay open | Everybody close to a connected phone hears those at the other connected phones. The game hangs up after a while of silence, unless you give the seconds to stay open. |
| **Play a recording** | Near | Starts the audio log of the facility that is closest to the place. Nothing happens while it is already playing. The result tells if it was started. |

### Classic ZAMERT components

| Block | Fields | What it does |
|---|---|---|
| **Call a Lua function** | Module group or id, Function, Object, Player | Write the group name or the id number of the Lua Module. Leave it empty to use the object this script sits on, or else the schematic of the project. |
| **Damage a Health Object** | Damage, Object, Player who did it | Works like a hit from a player: the Health Object may break and do what it was set up to do. Also reaches everything below the object. Leave it empty to use the object this script sits on, or else the schematic of the project. |
| **Heal a Health Object** | Health, Object | Never goes above the health the object started with. Broken objects stay broken. Also reaches everything below the object. Leave it empty to use the object this script sits on, or else the schematic of the project. |
| **Run a Function Executor function** | Function, Arguments, Object, Player | Runs a function of the schematic's Function Executor and gives back what it returned. A function that waits gives back nothing. Leave it empty to use the object this script sits on, or else the schematic of the project. |
| **Run a Groovy Noise** | Group or id, Object, Player | Write the group name or the id number of the Groovy Noise. All the noises of a group run. Leave it empty to use the object this script sits on, or else the schematic of the project. |
| **Switch classic components on or off** | Kind, Object, On, Group | Also reaches everything below the object. A switched off component ignores players until it is switched on again. Fill in the group to reach only the components of that group. |

### Logic

| Block | Fields | What it does |
|---|---|---|
| **By chance** | Percent | Rolls once and runs one of the two lists. |
| **Choose by value** | Value | Runs the first case whose value matches. |
| **Cooldown** | Seconds, Separately for (empty = shared) | Runs the first list when the time has passed, otherwise the second. |
| **Do again and again** | Seconds, How many times (0 = endless) | Repeats on the side. 0 keeps going until stopped with 'Stop here' or 'Stop waiting runs'. |
| **Do at the same time** |  | Runs the list on the side. The blocks below do not wait for it. It gets its own copy of temporary variables. |
| **Do later** | Seconds | Runs the list after a delay without holding up the blocks below. |
| **For each in list** | List, Name of one | Runs the blocks once for every element, with the element under the name you choose. |
| **For each player** | Players | Inside, 'player' is the one being handled. |
| **Give back a result** | Value | Ends the function and hands the value to the block that called it. |
| **Group** | Headline | Keeps blocks together under a headline. Changes nothing else. |
| **If** | Condition | Runs the first list when the condition holds, the second list when it does not. |
| **Leave the loop** |  | Ends the loop it is in and continues after it. |
| **Note** | Text | A note to yourself. Does nothing. |
| **Only once** | Separately for (empty = shared) | Runs the first list one time per round, or one time per round for each player. |
| **Pick one at random** |  | Runs exactly one of the options. A bigger weight comes up more often. |
| **Repeat** | How many times, Counter name | Runs the list several times. The counter starts at 1. |
| **Repeat while** | Condition | Repeats as long as the condition holds. Put a Wait inside, otherwise it runs as fast as it can. |
| **Run a function** | Function | Runs a function of this project and waits until it is done. *(may wait)* |
| **Send a signal** | Signal, Player to send along, Value to send along | Starts every 'When a signal arrives' with this name, in this project and in all others. |
| **Skip to the next repeat** |  | Skips the rest of this repeat. |
| **Stop here** |  | Ends this run. Other runs go on. Inside a function it only ends the function. |
| **Stop waiting runs** | Which | Ends runs that are still waiting, for example a countdown that must not finish any more. |
| **Wait** | Seconds | Pauses this run. The server goes on. *(may wait)* |
| **Wait until** | Condition, Wait at most (seconds, 0 = no limit) | Continues as soon as the condition holds. The limit stops it from waiting forever. *(may wait)* |

## Events

### Variables

| Event | Gives | What it does |
|---|---|---|
| **When a variable changes** | `player`, `value` | Runs after the value became different. 'player' is set for variables that are separate for every player. |

### Map objects

| Event | Gives | What it does |
|---|---|---|
| **Player finished holding E on an interactive object** | `player`, `interactable` | Happens when the hold time ran out and it succeeded. |
| **Player is about to start holding E on an interactive object** | `player`, `interactable` | Happens when a player starts holding E on an interactable toy that has a hold time. Cancelling it keeps the holding from starting. |
| **Player let go of E on an interactive object too early** | `player`, `interactable` | Happens when a player lets go of E before the hold time of an interactable toy ran out. |
| **Player pressed an interactive object** | `player`, `interactable` | Happens when a player presses E on an interactable toy that reacts instantly (hold time 0). Toys with a hold time use the search events instead. |
| **When a player comes near the object** | `player` | Distance is measured from the middle of the object. It runs once for every player who comes in, also when the player was already near when the project started or just came back to life. SCP-079 has no body and does not count. |
| **When a player goes away from the object** | `player` | Distance is measured from the middle of the object. It also runs when a player dies near it, but not when a player disconnects. |
| **When a player is refused by the object** | `player`, `item`, `permission` | Runs when a player presses the key on the object, is close enough, but has no keycard or role with the permission that 'When a player uses the object' asks for. |
| **When a player looks at the object** | `player` | Runs once for each time a player looks at it; the player has to look away before it can run again. Walls and other solid things in between hide the object, and a hidden object cannot be looked at. |
| **When a player stops touching the object** | `player` | The other half of 'touches the object'. It also runs when a player dies on it, but not when a player disconnects. |
| **When a player touches the object** | `player` | The box around the object, turned the way the object is turned, is compared with the body of the player; standing on it or against it counts. It also works for things players can walk through, such as an invisible box (neither Visible nor Collidable in Unity) or a hidden one. |
| **When a player uses the object** | `player`, `item` | Runs when a player presses the interaction key on the object. An invisible area that follows the object is made for it. With a hold time the key must be held. With a permission, the player needs a keycard (or a role, or bypass mode) that has it, like for a door. A hidden object cannot be used. Several events on one object share the longest hold time. Very big objects can only be used close to their middle. |
| **When the object breaks** | `player` | Runs once when the health has run out. The object stays where it is, so remove or change it yourself. 'Repair an object' makes it breakable again. Leave the health at 0 when 'When the object is hit' on this object already gives it; if several events give a health, the biggest counts. |
| **When the object has finished moving** | `position` | Runs when 'Move an object by', 'Move an object to' or 'Move along points' has arrived. It does not run when the movement was replaced or stopped on the way. |
| **When the object is hit** | `player`, `damage`, `health`, `damageType`, `weapon` | Bullets, explosions and SCP attacks hit it, as long as it is solid. With health above 0 the damage is taken off until it breaks (see 'When the object breaks'); with 0 it never breaks and you decide what happens. You can change 'damage' to make it hurt more or less, or to 0. Explosions count once, with their biggest hit. |
| **While a player is near the object** | `player` | Runs for each player separately, the first time {Seconds} seconds after the player came near. Distance is measured from the middle of the object. |

### Players

| Event | Gives | What it does |
|---|---|---|
| **Player changed how they move** | `player`, `oldState`, `newState` | Happens when a player starts or stops crouching, sneaking, walking or sprinting. |
| **Player changed their display name** | `player`, `oldNickname`, `newNickname` | Happens right after a player's display name changed. |
| **Player got an achievement** | `player`, `achievement` | Happens every time the game gives a player an achievement, even one they already have. |
| **Player is about to be freed from handcuffs** | `player`, `target`, `canUnDetainAsScp` | Happens when a player tries to free a handcuffed player. The target is the one being freed. SCPs can never free anyone. Cancel the event and it does not happen. |
| **Player is about to be handcuffed** | `player`, `target` | Happens when a player tries to handcuff another. The player is the one cuffing; the target is the one being cuffed. Cancel the event and it does not happen. |
| **Player is about to change their display name** | `player`, `oldNickname`, `newNickname` | Happens when a player's name shown to others changes. You can replace the new name. Cancel the event and it does not happen. |
| **Player is about to toggle noclip** | `player`, `newNoclipState` | Happens when a player presses the noclip key, even without permission. Cancel it to leave things as they are; allow the event to let them fly. |
| **Player is checked for being seen** | `player`, `target`, `isVisible` | Happens many times per second, for every pair of players, while the server decides who sees whom. Change 'isVisible' to hide or show a player to one other player. *(advanced)* |
| **Player is leaving the server** | `player` | Happens just before a player is gone, while their items and position can still be read. |
| **Player joined the server** | `player` | Happens once when a player has connected and is ready to play. They have no role yet, so do not give items here; wait for the role change. |
| **Player jumped** | `player`, `jumpStrength` | Happens each time a player jumps. 'jumpStrength' is the upward speed of the jump. |
| **Player left the server** | `player` | Happens when a player disconnects, for any reason. Their name and account id can still be read, but their items and position may already be gone. |
| **Player toggled noclip** | `player`, `isNoclipping` | Happens right after noclip was switched on or off. |
| **Player was freed from handcuffs** | `player`, `target`, `canUnDetainAsScp` | Happens right after a handcuffed player was freed. |
| **Player was handcuffed** | `player`, `target` | Happens right after a player was handcuffed. The target is the cuffed one. |
| **Spectator changed who they watch** | `player`, `oldTarget`, `newTarget` | Happens when a dead player starts watching someone else, or stops watching anyone. |

### Inventory

| Event | Gives | What it does |
|---|---|---|
| **Player dropped ammo** | `player`, `type`, `amount`, `ammoPickup` | Happens right after a player dropped ammo as a box on the floor. |
| **Player dropped an item** | `player`, `pickup`, `throw` | Happens right after an item appeared on the floor from a player's inventory. |
| **Player finished picking up ammo (never happens)** | `player`, `ammoPickup` | The game never reports this. Use 'Player finished picking up an item', which also happens for ammo. *(advanced)* |
| **Player finished picking up an item** | `player`, `pickup` | Happens when the pick up time ran out, for items, ammo, armor and candy bags alike, just before it is handed over. |
| **Player finished picking up armor (never happens)** | `player`, `bodyArmorPickup` | The game never reports this. Use 'Player finished picking up an item', which also happens for armor. *(advanced)* |
| **Player is about to drop ammo** | `player`, `type`, `amount` | Happens when a player drops ammo out of their ammo reserve, before the box appears on the floor. Cancel it and they keep the ammo. |
| **Player is about to drop an item** | `player`, `item`, `throw` | Happens when a player drops or throws an item out of their inventory. Cancelling it keeps the item with them; you can switch between drop and throw. |
| **Player is about to pick up a bag of candies** | `player`, `candyPickup` | Happens when a player picks up the SCP-330 bag of candies from the floor. Cancel the event and it does not happen. |
| **Player is about to pick up ammo** | `player`, `ammoType`, `ammoAmount`, `ammoPickup` | Happens when a player picks up a box of ammo. You can change how many bullets they get. Cancel the event and it does not happen. |
| **Player is about to pick up an item** | `player`, `pickup` | Happens when a player finishes picking up an item from the floor, before it goes into their inventory. Ammo, armor and candy bags have events of their own. Cancel it and the item stays on the floor. |
| **Player is about to pick up armor** | `player`, `bodyArmorPickup` | Happens when a player picks up a body armor from the floor. Cancel the event and it does not happen. |
| **Player is about to start picking up ammo** | `player`, `ammoPickup` | Happens when a player starts picking up a box of ammo from the floor. Cancel the event and it does not happen. |
| **Player is about to start picking up an item** | `player`, `pickup` | Happens when a player starts picking up anything from the floor, which takes a moment. Cancel it and they cannot even start. |
| **Player is about to start picking up armor** | `player`, `bodyArmorPickup` | Happens when a player starts picking up a body armor from the floor. Cancel the event and it does not happen. |
| **Player is about to switch the item in hand** | `player`, `oldItem`, `newItem` | Happens when a player takes out another item or puts the current one away. An empty old item means empty hands before; an empty new one means empty hands after. Cancel the event and it does not happen. |
| **Player is about to throw an item** | `player`, `pickup`, `rigidbody` | Happens when a dropped item leaves the player's hands with force. Cancelling it keeps the item. |
| **Player picked up a candy bag** | `player`, `candyPickup`, `candyItem` | Happens right after a player picked up the SCP-330 bag of candies. |
| **Player picked up ammo** | `player`, `ammoType`, `ammoAmount`, `ammoPickup` | Happens right after a player picked up ammo. |
| **Player picked up an item** | `player`, `item` | Happens right after an item was added to a player's inventory from the floor. |
| **Player picked up armor** | `player`, `bodyArmorItem` | Happens right after a player picked up a body armor. |
| **Player switched the item in hand** | `player`, `oldItem`, `newItem` | Happens right after a player took out another item or emptied their hands. |
| **Player threw an item** | `player`, `pickup`, `rigidbody` | Happens right after an item was thrown into the world. |

### Status effects

| Event | Gives | What it does |
|---|---|---|
| **Player's effect changed** | `player`, `effectName`, `effect`, `intensity`, `duration` | Happens right after an effect was turned on, off or changed. |
| **Player's effect is about to change** | `player`, `effectName`, `effect`, `intensity`, `duration` | Happens when an effect is turned on or off, or gets stronger or weaker. Intensity 0 means the effect ends; you can change the intensity and the time. Cancel the event and it does not happen. |

### Damage and explosions

| Event | Gives | What it does |
|---|---|---|
| **A shot is about to hurt** | `player`, `firearmItem`, `hitregModuleBase` | Happens when a gun has hit something and the damage is about to be applied. Cancel the event and it does not happen. |
| **Blood splash appeared** | `player`, `attacker`, `hitPosition`, `raycastStart` | Happens right after a blood splash appeared. *(advanced)* |
| **Blood splash is about to appear** | `player`, `attacker`, `hitPosition`, `raycastStart` | Happens when a shot player bleeds onto a wall or floor. You can move the splash. Cancel it and there is no blood. *(advanced)* |
| **Bullet hole appeared** | `player`, `decalType`, `hitPosition`, `raycastStart` | Happens right after a bullet hole mark appeared. *(advanced)* |
| **Bullet hole is about to appear** | `player`, `decalType`, `hitPosition`, `raycastStart` | Happens when a bullet leaves a hole mark on a wall. You can move it. Cancel it and no mark is left. *(advanced)* |
| **Corpse appeared** | `player`, `ragdoll`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens right after a dead player's body appeared on the floor. |
| **Corpse is about to appear** | `player`, `ragdollPrefab`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens when a dead player's body is about to be created. Cancelling it leaves no corpse. |
| **Explosion happened** | `player`, `position`, `settings`, `explosionType`, `destroyDoors` | Happens right after an explosion happened. |
| **Explosion is about to happen** | `player`, `position`, `settings`, `explosionType`, `destroyDoors` | Happens when anything explodes: grenades, SCP-018, a pink candy, SCP-207, the Jailbird, the particle disruptor or a script. You can move it, change its kind or decide whether it breaks doors. Cancel the event and it does not happen. |
| **Grenade exploded** | `timedGrenade`, `player`, `position` | Happens right after a timed grenade exploded. |
| **Grenade is about to explode** | `timedGrenade`, `player`, `position` | Happens when the fuse of a thrown grenade, SCP-018 or SCP-2176 runs out; the player is who threw it. You can move the blast. Cancel it and it never goes off. |
| **Hit marker is about to be shown** | `player`, `size`, `playAudio`, `hitmarker` | Happens when the cross on a shooter's screen is about to flash after a hit. You can change its size or sound. Cancel it and no marker shows. |
| **Hit marker was shown** | `player`, `size`, `playedAudio`, `hitmarker` | Happens right after the hit marker was shown to the shooter. |
| **Player aimed a weapon** | `player`, `aiming`, `firearmItem` | Happens when a player starts or stops aiming down the sights. 'aiming' tells which. |
| **Player changed the disruptor firing mode** | `player`, `firearmItem`, `singleShotMode` | Happens when a player switches the particle disruptor between single shot and rapid fire. |
| **Player changed weapon attachments** | `player`, `firearmItem`, `oldAttachments`, `newAttachments` | Happens right after the attachments of a weapon changed. |
| **Player died** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot`, `oldRole`, `oldPosition`, `oldVelocity`, `oldCameraRotation` | Happens right after a player died. The attacker is empty when nobody caused it. The old role, position and speed are what the player had before dying. |
| **Player fired a weapon** | `player`, `firearmItem` | Happens right after a shot was fired. It fires for every bullet, so it can be many times per second. |
| **Player is about to be hurt** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens just before a player loses health or shield from any damage: bullets, falling, fire, effects, SCP attacks. You can change the damage amount; the attacker is empty for falls and effects. Cancel the event and it does not happen. |
| **Player is about to change weapon attachments** | `player`, `firearmItem`, `oldAttachments`, `newAttachments` | Happens when a player changes the sight, barrel, stock or magazine of a weapon at a weapon workstation. You can change the new combination. Cancel the event and it does not happen. |
| **Player is about to die** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens when a player's health reached zero, just before they die. Cancel it and they stay alive below zero health, so set their health to a number; healing alone is not enough. |
| **Player is about to fire a weapon** | `player`, `firearmItem` | Happens every time a player pulls the trigger of a loaded weapon. Cancelling it makes the shot not happen. |
| **Player is about to pull the trigger of an empty weapon** | `player`, `firearmItem` | Happens when a player tries to shoot with no bullet in the weapon. Cancel the event and it does not happen. |
| **Player is about to reload a weapon** | `player`, `firearmItem` | Happens when a player presses reload, even if the weapon cannot be reloaded right now. Cancel it and the magazine stays as it is. |
| **Player is about to spin the revolver** | `player`, `revolver` | Happens when a player spins the cylinder of the revolver for fun. Cancel the event and it does not happen. |
| **Player is about to switch a weapon flashlight** | `player`, `firearmItem`, `newState` | Happens when a player turns the flashlight attachment of a weapon on or off. Cancel the event and it does not happen. |
| **Player is about to throw a grenade** | `player`, `throwableItem`, `fullForce` | Happens when a player throws a grenade, a ball or a snowball. Cancel it and they keep it in their hand. |
| **Player is about to unload a weapon** | `player`, `firearmItem` | Happens when a player holds the reload key to take the bullets out of a weapon. Cancel it and they stay in. |
| **Player pulled the trigger of an empty weapon** | `player`, `firearmItem` | Happens right after the trigger of an empty weapon was pulled. |
| **Player reloaded a weapon** | `player`, `firearmItem` | Happens when a reload ends, also when it was broken off by putting the weapon away. |
| **Player spun the revolver** | `player`, `revolver` | Happens right after the cylinder of the revolver was spun. |
| **Player switched a weapon flashlight** | `player`, `firearmItem`, `newState` | Happens right after the flashlight attachment of a weapon was turned on or off. |
| **Player threw a grenade** | `player`, `throwableItem`, `projectile`, `fullForce` | Happens right after a grenade, ball or snowball was thrown. The projectile is the thing flying. |
| **Player unloaded a weapon** | `player`, `firearmItem` | Happens when the unloading ends, also when it was broken off by putting the weapon away. |
| **Player was hurt** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens right after a player took damage, even if it did not kill them. It can fire many times per second with bleeding or poison. |
| **Player's favourite attachments are about to be saved** | `player`, `firearmType`, `oldAttachments`, `newAttachments` | Happens when a player's game tells the server which attachments they like for a weapon type. Cancel the event and it does not happen. *(advanced)* |
| **Player's favourite attachments were saved** | `player`, `firearmType`, `oldAttachments`, `newAttachments` | Happens right after the favourite attachments of a player were saved. *(advanced)* |
| **Server decided if a hit marker is allowed** | `player`, `victim`, `damage`, `damageType`, `weapon`, `isHeadshot`, `result` | Happens after a hit, when the game checks whether the shooter may see a hit marker; invisible players, for example, give none. 'result' says whether it will be shown. *(advanced)* |

### Sound

| Event | Gives | What it does |
|---|---|---|
| **A CASSIE announcement finished** |  | Happens when an announcement has been heard to the end. |
| **A CASSIE announcement is about to be queued** |  | Happens before any CASSIE announcement is put in the queue. Cancel the event and it does not happen. |
| **A CASSIE announcement is about to be stopped** |  | Happens before an announcement is taken out of the queue or cut off. Cancel the event and it does not happen. |
| **A CASSIE announcement is about to play** |  | Happens before a queued announcement starts to be heard. Cancel the event and it does not happen. |
| **A CASSIE announcement started** |  | Happens when an announcement has started to be heard. |
| **A CASSIE announcement was queued** |  | Happens after a CASSIE announcement was put in the queue. |
| **A CASSIE announcement was stopped** |  | Happens after an announcement was taken out of the queue or cut off. |
| **Announcer announced an SCP death** | `player`, `announcement`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens right after CASSIE announced the termination of an SCP. |
| **Announcer is about to announce an SCP death** | `player`, `announcement`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens when an SCP dies and CASSIE is about to announce that it was terminated. You can change or silence the text. Cancel the event and it does not happen. |
| **Player finished speaking on the intercom** | `player`, `state` | Happens when an intercom speech ends and the intercom starts to recharge. |
| **Player is about to hear another player** | `player`, `sender` | Happens for every voice packet a player is about to receive from another player. Cancelling it makes this listener not hear that sender. *(advanced)* |
| **Player is about to speak** | `player` | Happens for every voice packet a player sends. Cancelling it silences that packet for everybody. *(advanced)* |
| **Player is speaking on the intercom** | `player`, `state` | Happens many times per second while a player speaks into the facility intercom. Cancel it and they are not heard over it. |
| **The CASSIE queue was cleared** |  | Happens when all waiting announcements are removed at once. |

### Items and pickups

| Event | Gives | What it does |
|---|---|---|
| **A map item is about to be placed** | `itemType` | Happens for every item the game puts around the rooms while it prepares a round, such as a keycard on a desk; items inside lockers are not counted. Cancel it and the item is not placed. Changing the type does nothing. |
| **A map item was placed** | `pickup` | Happens right after a map item was placed. You get the item lying on the floor. |
| **An item appeared on the ground** | `pickup` | Happens whenever an item lies on the ground for any reason: dropped, thrown, spawned or made by a script. |
| **An item on the ground disappeared** | `pickup` | Happens when an item on the ground is removed for any reason: picked up, used up, destroyed by the game or a script. |
| **Item about to be used** | `player`, `item` | Runs when a player starts to use the item. Cancel the event to stop it. Other items count their own action: a coin being flipped, a keycard inspected, a flashlight or radio switched, a melee weapon swung, a grenade about to be thrown. Leave the item empty to mean the item this script is next to, or any item. |
| **Item about to hurt someone** | `player`, `item`, `target`, `damage` | Runs before a weapon or grenade hurts a player. Change 'damage' or cancel the event. 'item' is empty for a grenade. Leave the item empty to mean the item this script is next to, or any item. |
| **Item dropped** | `player`, `item` | Runs when a player drops or throws away the item, and when it falls because they died or were cuffed. 'item' is the item on the ground. Leave the item empty to mean the item this script is next to, or any item. |
| **Item effects are about to be applied** | `player`, `usableItem`, `continueProcess` | Happens when the use time of an item ran out, just before its healing and effects are given. Cancel it and nothing is given and they keep the item. *(advanced)* |
| **Item exploded** | `player`, `item`, `position` | Runs when a thrown grenade blows up. 'player' is who threw it. Leave the item empty to mean the item this script is next to, or any item. |
| **Item no longer in hand** | `player`, `item` | Runs when a player stops holding the item: for another item or nothing, by dropping it, using it up or losing it. Leave the item empty to mean the item this script is next to, or any item. |
| **Item picked up** | `player`, `item` | Runs when a player takes the item from the ground. Items handed out by blocks do not count. Leave the item empty to mean the item this script is next to, or any item. |
| **Item processed by SCP-914** | `player`, `item`, `setting` | Runs after SCP-914 processed an item, whether it went in or came out as this item. 'item' is what came out, empty when nothing did. 'player' is empty for an item that lay on the ground. Leave the item empty to mean the item this script is next to, or any item. |
| **Item refused** | `player`, `item` | Runs when a player tries to pick up an item that their role may not take. 'item' is the item on the ground. Leave the item empty to mean the item this script is next to, or any item. |
| **Item taken in hand** | `player`, `item` | Runs when a player takes the item in hand. Leave the item empty to mean the item this script is next to, or any item. |
| **Item thrown** | `player`, `item` | Runs when a grenade or another throwable item leaves the player's hand. 'item' is the flying item. Leave the item empty to mean the item this script is next to, or any item. |
| **Item used** | `player`, `item` | Runs after the item was used: also when a coin is flipped, a keycard inspected, a flashlight or radio switched or a melee weapon swung, and when its normal use is blocked. Guns run 'Weapon shot' and thrown items 'Item thrown' instead. Leave the item empty to mean the item this script is next to, or any item. |
| **Jailbird is about to react to an action** | `player`, `jailbirdItem`, `message`, `allowAttack`, `allowInspect` | Happens when the Jailbird gets a command, such as swinging, charging or being inspected. 'allowAttack' can forbid the attack; turning 'allowInspect' off blocks everything it does. Cancel the event and it does not happen. *(advanced)* |
| **Jailbird reacted to an action** | `player`, `jailbirdItem`, `message` | Happens right after the Jailbird handled such a command. *(advanced)* |
| **Player changed the radio range** | `player`, `radioItem`, `range` | Happens right after the range of a radio changed. |
| **Player flipped a coin** | `player`, `coinItem`, `isTails` | Happens right after a coin was flipped. 'isTails' says whether it came up tails. |
| **Player inspected a keycard** | `player`, `keycardItem` | Happens right after a player started inspecting a keycard. |
| **Player inspected an item** | `player`, `item` | Happens right after a player started inspecting the item in hand. |
| **Player is about to change the radio range** | `player`, `radioItem`, `range` | Happens when a player turns the range dial of a radio. You can pick another range. Cancel the event and it does not happen. |
| **Player is about to flip a coin** | `player`, `coinItem`, `isTails` | Happens when a player flips a coin. You can decide the result with 'isTails'. Cancel the event and it does not happen. |
| **Player is about to inspect a keycard** | `player`, `keycardItem` | Happens when a player presses the inspect key while holding a keycard. Cancel the event and it does not happen. |
| **Player is about to inspect an item** | `player`, `item` | Happens when a player presses the inspect key to look at the item in hand. Cancel the event and it does not happen. |
| **Player is about to stop using an item** | `player`, `usableItem` | Happens when a player interrupts the use of an item before it finished. Cancelling it forces them to finish. |
| **Player is about to switch a flashlight** | `player`, `lightItem`, `newState` | Happens when a player turns a flashlight or lantern on or off. Cancel the event and it does not happen. |
| **Player is about to switch a radio** | `player`, `radioItem`, `newState` | Happens when a player turns a radio on or off. Cancel the event and it does not happen. |
| **Player is about to take a candy** | `player`, `uses`, `playSound`, `allowPunishment`, `candyType` | Happens when a player reaches into the candy bowl of SCP-330. Taking more than two candies cuts their hands off; you can change the count, the sound, the punishment and the colour of the candy. Cancel the event and it does not happen. |
| **Player is about to use an item** | `player`, `usableItem` | Happens when a player starts using a medkit, painkillers, a SCP item or anything with a use time. Cancelling it keeps them from starting. |
| **Player stopped using an item** | `player`, `usableItem` | Happens right after a player interrupted the use of an item. |
| **Player switched a flashlight** | `player`, `lightItem`, `newState` | Happens right after a flashlight or lantern was turned on or off. |
| **Player switched a radio** | `player`, `radioItem`, `newState` | Happens right after a radio was turned on or off. |
| **Player took a candy** | `player`, `uses`, `playSound`, `allowPunishment`, `candyType` | Happens right after a player took a candy from the bowl of SCP-330. |
| **Player used an item** | `player`, `usableItem` | Happens when the use time ran out and the item took effect. |
| **Player was seen through walls by SCP-1344** | `player`, `target` | Happens when a player wearing SCP-1344 starts to see another player through walls. The player is the one wearing it; the target is the one seen. |
| **Radio battery drained** | `player`, `radioItem`, `drain` | Happens many times per second right after the battery of a radio lost some charge. *(advanced)* |
| **Radio battery is about to drain** | `player`, `radioItem`, `drain` | Happens many times per second while a radio is switched on, as its battery drains (faster while talking). Cancel it and no battery is used; you can also change 'drain'. *(advanced)* |
| **SCP-1509 is about to react to an action** | `player`, `scp1509Item`, `message`, `allowAttack`, `allowInspect` | Happens when SCP-1509 gets a command, such as swinging or being inspected. You can forbid the attack or the inspection. Cancel the event and it does not happen. *(advanced)* |
| **SCP-1509 reacted to an action** | `player`, `scp1509Item`, `message` | Happens right after SCP-1509 handled such a command. *(advanced)* |
| **Weapon about to reload** | `player`, `item` | Runs when a player starts to reload. Cancel the event and the weapon is not reloaded. Leave the item empty to mean the item this script is next to, or any item. |
| **Weapon about to shoot** | `player`, `item` | Runs before every shot. Cancel the event and nothing is fired. Leave the item empty to mean the item this script is next to, or any item. |
| **Weapon shot** | `player`, `item`, `target`, `position`, `hit` | Runs after every shot, once even when a shotgun fires many pellets. 'target' is empty when no player was hit. Leave the item empty to mean the item this script is next to, or any item. |

### Roles

| Event | Gives | What it does |
|---|---|---|
| **Player appeared in the world** | `player`, `role`, `useSpawnPoint`, `spawnLocation`, `horizontalRotation` | Happens right after a player was placed on the map. Use it to teleport them to the place you want. |
| **Player escaped** | `player`, `oldRole`, `newRole`, `escapeScenarioType` | Happens right after a player escaped and got their new role. |
| **Player got their starting items** | `player`, `items`, `inventoryReset` | Happens right after a role handed out its starting items and ammo. |
| **Player is about to appear in the world** | `player`, `role`, `useSpawnPoint`, `spawnLocation`, `horizontalRotation` | Happens when a player with a living role is about to be placed on the map. You can change the spawn position and turn, or skip the spawn point. Cancel it and they are not moved there. |
| **Player is about to escape** | `player`, `oldRole`, `newRole`, `escapeScenario` | Happens when a player reaches the escape zone. You can change the new role or the kind of escape. Cancel it and they stay in the facility. |
| **Player is about to get their starting items** | `player`, `items`, `inventoryReset` | Happens when a new role hands out its starting items and ammo. Cancel it and they get nothing. |
| **Player's role changed** | `player`, `oldRole`, `newRole`, `changeReason`, `spawnFlags` | Happens right after a player got a new role. Spectators and dead players also have a role. |
| **Player's role is about to change** | `player`, `oldRole`, `newRole`, `changeReason`, `spawnFlags` | Happens every time a player is given a new role: round start, respawn, death, escape, scripts. You can change the new role, the reason and the spawn flags. Cancel the event and it does not happen. |
| **SCP-1509 brought a player back** | `player`, `item`, `killedPlayer`, `revivedPlayer`, `respawnRole` | Happens right after SCP-1509 brought a dead ally back to life. |
| **SCP-1509 is about to bring a player back** | `player`, `item`, `killedPlayer`, `revivedPlayer`, `respawnRole` | Happens when a player kills a human with SCP-1509 and a dead ally is about to come back. You can pick who returns and with which role. Cancel the event and it does not happen. |
| **When a custom role dies** | `player`, `customRole`, `attacker` | Runs when the player dies while having the role. After it the role ends. |
| **When a custom role ends** | `player`, `customRole`, `reason` | Runs for every reason: death, another role, leaving the server or taking the role away. |
| **When a custom role hits someone** | `player`, `customRole`, `target`, `damage` | Runs before the damage lands. 'player' is the one who hits, 'target' the one who is hit. |
| **When a custom role is hurt** | `player`, `customRole`, `attacker`, `damage` | Runs before the damage lands. Change the damage, or cancel the event for no damage. |
| **When a custom role starts** | `player`, `customRole` | Runs after the player has the role with its items, effects and spawn. |

### NPCs

| Event | Gives | What it does |
|---|---|---|
| **When an NPC arrives** | `npc`, `point` | Runs when the NPC has walked to its goal or to a patrol point. |
| **When an NPC cannot get through** | `npc`, `point` | Runs when a wall, a closed door or a height difference has stopped the NPC for a few seconds. It then gives up on that goal; an NPC that follows a player waits until the player moves. |
| **When an NPC dies** | `npc`, `player` | Runs once when the NPC dies. The NPC is removed a moment later and comes back after its respawn time. |
| **When an NPC is hurt** | `npc`, `player`, `damage` | Runs before the damage lands. Change the damage, or cancel the event for no damage. NPCs that cannot be hurt never get here. |
| **When someone talks to an NPC** | `npc`, `player` | Runs when a player looks at the NPC and presses E. Needs a talk range above 0. |

### Commands

| Event | Gives | What it does |
|---|---|---|
| **A command is about to run** | `player`, `commandType`, `commandFound`, `commandName`, `argumentText`, `arguments` | Happens when anyone types a command in the server console, the admin panel or their own player console, found or not. Cancelling it stops the command. |
| **A command ran** | `player`, `commandType`, `commandName`, `argumentText`, `arguments`, `executedSuccessfully`, `response` | Happens right after a command ran. You can change the answer of server console and admin panel commands; player console commands were already answered. |
| **When a command is used** | `player`, `arguments` | Runs after the words typed were checked. Every input of the command is a value with its own name. Leave the command empty to listen to all commands of this project. |

### Settings menu and keys

| Event | Gives | What it does |
|---|---|---|
| **When a key is pressed** | `player`, `entry` | Players choose the real key in the settings menu of the game. Leave the key empty to listen to all keys of the menu. |
| **When a key is released** | `player`, `entry` | Runs when the player lets go of the key again. Leave the key empty to listen to all keys of the menu. |
| **When a menu button is pressed** | `player`, `entry` | Buttons are in the settings menu of the game (Server-specific settings). Leave the button empty to listen to all buttons of the menu. |
| **When a menu setting is changed** | `player`, `entry`, `number`, `text`, `isOn` | Runs when a player changes a toggle, slider, dropdown or text. The value a player already had when joining does not count. Leave the entry empty to listen to the whole menu. |

### Zones

| Event | Gives | What it does |
|---|---|---|
| **When a player enters a zone** | `player`, `zone` | Zones are drawn in Unity. Leave the zone empty to listen to every zone of this project, or put the script next to a zone. A player who is inside when the project starts counts as entering. It runs again when the player comes back to life inside the zone. |
| **When a player leaves a zone** | `player`, `zone` | Runs when a living player walks out of the zone, dies inside it, or when the zone is switched off while the player is inside. It does not run when a player disconnects or when the project ends, because nobody can answer then. It never runs twice for one visit. |
| **While a player is inside a zone** | `player`, `zone` | Runs for each player separately, the first time {Seconds} seconds after the player came in. Good for damage, healing or a counter. |

### Doors and elevators

| Event | Gives | What it does |
|---|---|---|
| **A thrown keycard is about to open a door** | `door`, `keycard`, `canOpen` | Happens when a thrown keycard reaches a door. You can decide whether it may open it. Cancel the event and it does not happen. |
| **A thrown keycard used a door** | `door`, `keycard` | Happens after a thrown keycard used a door. |
| **Checkpoint gate is about to go to its next step** | `checkpointDoor`, `currentSequence`, `newSequence` | Happens when a checkpoint gate between zones moves through its steps: waiting, access granted, open, about to close. You can change the next step. Cancel the event and it does not happen. |
| **Checkpoint gate went to its next step** | `checkpointDoor`, `currentSequence` | Happens right after a checkpoint gate went to its next step. |
| **Door is about to be repaired** | `door`, `remainingHealth` | Happens when a broken door is about to be fixed. You can change the health it gets back. Cancel the event and it does not happen. |
| **Door lock changed** | `door`, `prevLockReason`, `lockReason` | Happens when the reasons that lock a door change: SCP-079, lockdown, warhead, an admin, a script. Both the old and the new reasons are given. |
| **Door was repaired** | `door`, `remainingHealth` | Happens right after a broken door was repaired. |
| **Elevator moved to its next step** | `elevator`, `oldSequence`, `newSequence` | Happens when an elevator goes through its steps: starting, door closing, moving, arriving, door opening, ready. |
| **Player called an elevator** | `player`, `elevator`, `panel` | Happens right after a player sent an elevator on its way. |
| **Player damaged a door** | `player`, `door`, `damage`, `damageType` | Happens after a door that can break took damage. |
| **Player is about to call an elevator** | `player`, `elevator`, `panel` | Happens when a player presses an elevator button, inside or outside, even while it is busy or locked (then it starts out cancelled). Cancel it and the elevator stays; allow the event to send it anyway. |
| **Player is about to damage a door** | `player`, `door`, `damage`, `damageType` | Happens when a door that can break is about to take damage. The player is empty when nobody caused it. You can change the damage or its kind. Cancel the event and it does not happen. |
| **Player is about to use a door** | `player`, `door`, `canOpen` | Happens when a player presses a door button, even if the door will not open. You can force the door to open or to stay shut. Cancel the event and it does not happen. |
| **Player used a door** | `player`, `door`, `canOpen` | Happens right after a player used a door. It says whether the door was able to open. |

### Rooms and lights

| Event | Gives | What it does |
|---|---|---|
| **Player moved into another room** | `player`, `oldRoom`, `newRoom` | Happens when a player walks from one room into another. Either room can be empty, for example in the pocket dimension or outside. |
| **Player moved into another zone** | `player`, `oldZone`, `newZone` | Happens when a player goes from one facility zone to another, for example from Light to Heavy Containment. |
| **Room light colour changed** | `room`, `newState` | Happens when the colour of a room's lights is changed, for example for an alarm. |
| **Room lights were switched** | `room`, `newState` | Happens when the lights of a room turn on or off, for example by SCP-079, the overcharge that ends it or a script. |

### Map and schematics

| Event | Gives | What it does |
|---|---|---|
| **A player got into an elevator** | `player`, `elevator` | Happens when a player enters an elevator car. |
| **A player got out of an elevator** | `player`, `elevator` | Happens when a player leaves an elevator car. |
| **A player left a waypoint area** | `player`, `waypoint` | Happens when a player leaves the area of a waypoint object. |
| **A player stepped onto a waypoint area** | `player`, `waypoint` | Happens when a player enters the area of a waypoint object. |
| **A tesla gate started warming up** | `player`, `tesla` | Happens once when a tesla gate starts warming up because a player came near. *(advanced)* |
| **Admin is about to press a shooting target button** | `player`, `shootingTarget` | Happens when an admin with the facility management permission presses a button of a shooting target. Other players cannot press them. Cancel the event and it does not happen. |
| **Admin pressed a shooting target button** | `player`, `shootingTarget` | Happens right after an admin pressed a button of a shooting target. |
| **An item got into a waypoint area** | `pickup`, `waypoint` | Happens when an item on the ground enters the area of a waypoint object. |
| **An item got into an elevator** | `pickup`, `elevator` | Happens when an item lying on the ground is now inside an elevator car. |
| **An item left a waypoint area** | `pickup`, `waypoint` | Happens when an item on the ground leaves the area of a waypoint object. |
| **An item left an elevator** | `pickup`, `elevator` | Happens when an item on the ground is no longer inside an elevator car. |
| **Generator finished charging** | `generator` | Happens right after a generator was charged and switched on. When all are on, SCP-079 can be recontained with the button in its room. |
| **Generator is about to finish charging** | `generator` | Happens when the charge of a generator is complete and it is about to switch on for good. Cancel it and it waits, asking again every moment until you allow it. |
| **Map is about to be built** | `seed` | Happens while the facility of a new round is laid out, before anyone plays; set 'seed' to get a layout you know. Cancel it and there is no facility at all, so never do that. Only package scripts get it. |
| **Map was built** | `seed` | Happens right after the facility was built. Rooms and doors exist now. |
| **Player closed a generator panel** | `player`, `generator` | Happens right after a player closed the cover of a generator. |
| **Player damaged a window** | `player`, `window`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens right after a window took damage from a player. |
| **Player entered the pocket dimension** | `player` | Happens right after a player was sent into the pocket dimension. |
| **Player hit a shooting target** | `player`, `shootingTarget`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens right after a player hit a shooting range target. |
| **Player is about to close a generator panel** | `player`, `generator`, `playDeniedAnimation` | Happens when a player closes the cover of a generator. Cancel it and the cover stays open. |
| **Player is about to damage a window** | `player`, `window`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens when a player shoots or hits a breakable window. Cancel it and the window takes no damage. |
| **Player is about to enter the pocket dimension** | `player` | Happens when SCP-106, or the PocketCorroding effect, is about to send a player into the pocket dimension. Cancel it and they stay where they are. |
| **Player is about to hit a shooting target** | `player`, `shootingTarget`, `damage`, `damageType`, `weapon`, `isHeadshot` | Happens when a player shoots a shooting range target. Cancel it and the hit does not count. |
| **Player is about to leave a hazard** | `player`, `hazard` | Happens when a player walks out of a hazard. Cancel it and the hazard still counts them as inside. |
| **Player is about to leave the pocket dimension** | `player`, `teleport`, `isSuccessful` | Happens when a player reaches an exit of the pocket dimension. 'isSuccessful' tells whether they get out alive or die; you can change it. Cancel the event and it does not happen. |
| **Player is about to open a generator panel** | `player`, `generator`, `playDeniedAnimation` | Happens when a player opens the cover of an unlocked generator. Cancel it and the cover stays closed; 'playDeniedAnimation' can show a refusal. |
| **Player is about to start a generator** | `player`, `generator` | Happens when a player flips the lever to start charging a generator. The charge takes a while and can be stopped. Cancel the event and it does not happen. |
| **Player is about to step into a hazard** | `player`, `hazard` | Happens when a player walks into a hazard: SCP-173's tantrum, an amnestic cloud or a sinkhole. Cancel it and the hazard ignores them; it asks again while they stand in it. |
| **Player is about to stop a generator** | `player`, `generator` | Happens when a player stops a generator that is still charging. Cancel it and the generator keeps charging. |
| **Player is about to touch a generator** | `player`, `generator`, `colliderId` | Happens when a player presses any part of a generator: the cover, the lever or the stop button. Cancel the event and it does not happen. |
| **Player is about to trigger a tesla gate** | `player`, `tesla` | Happens when a player comes close enough to make a tesla gate fire. Cancel it and the gate stays quiet for them; it asks again and again while they stand there. |
| **Player is about to unlock a generator** | `player`, `generator`, `canOpen` | Happens when a player tries to unlock a generator, with or without the right keycard. Change 'canOpen' to allow or refuse it. Cancel the event and it does not happen. |
| **Player is about to use a locker** | `player`, `locker`, `chamber`, `canOpen` | Happens when a player presses a locker door to open or close it. Change 'canOpen' to allow it without the right keycard, or to deny it. Cancel the event and it does not happen. |
| **Player is near a tesla gate that is warming up** | `player`, `tesla` | Happens again and again while a player is near a tesla gate that is not firing yet. Cancel it and the gate stays asleep for them. *(advanced)* |
| **Player left a hazard** | `player`, `hazard` | Happens right after a player walked out of a harmful area. |
| **Player left the pocket dimension** | `player`, `teleport`, `isSuccessful` | Happens right after a player left the pocket dimension, alive or dead. |
| **Player opened a generator panel** | `player`, `generator` | Happens right after a player opened the cover of a generator. |
| **Player started a generator** | `player`, `generator` | Happens right after a player started charging a generator. |
| **Player stepped into a hazard** | `player`, `hazard` | Happens right after a player walked into a harmful area. |
| **Player stopped a generator** | `player`, `generator` | Happens right after a player stopped the charging of a generator. |
| **Player touched a generator** | `player`, `generator`, `colliderId` | Happens after a player pressed any part of a generator: the cover, the lever or the stop button. The part tells which one. |
| **Player triggered a tesla gate** | `player`, `tesla` | Happens right after a player made a tesla gate fire. |
| **Player unlocked a generator** | `player`, `generator` | Happens right after a player unlocked a generator with a keycard. |
| **Player used a locker** | `player`, `locker`, `chamber`, `canOpen` | Happens right after a player used a locker door. 'canOpen' says whether it was able to move. |
| **Players are standing in a hazard** | `affectedPlayers`, `hazard` | Happens many times per second while at least one player stands in a harmful area. The list holds everyone inside it. *(advanced)* |
| **When a map teleport has moved a player** | `player`, `teleport`, `target`, `position` | Runs after a teleport of MapEditorReborn has moved a player. |
| **When a map teleport is about to move a player** | `player`, `teleport`, `target`, `position` | Runs when a player steps into a teleport of MapEditorReborn that is ready, before the player is moved. You can stop it. |
| **When this starts** |  | In a schematic: right after it spawned. In a package: at the start of every round. |

### Round

| Event | Gives | What it does |
|---|---|---|
| **A faction objective is about to be completed** | `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens just before any faction objective is counted. The faction gets influence and its next respawn wave comes sooner; you can change both values. Cancel the event and it does not happen. |
| **A faction objective was completed** | `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after any faction objective was counted and its reward was given. |
| **Enemy kill objective is about to be completed** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens just before a human faction is rewarded for killing an enemy. Cancel the event and it does not happen. |
| **Enemy kill objective was completed** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after the reward for killing an enemy was given. |
| **Escape objective is about to be completed** | `oldRole`, `newRole`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens just before the reward for a player escaping the facility is given to their new faction. Cancel the event and it does not happen. |
| **Escape objective was completed** | `oldRole`, `newRole`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after the reward for an escape was given. |
| **Generator objective is about to be completed** | `generator`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens just before the faction of the player who started a generator is rewarded for it. Without SCP-079 in the round the reward is nothing. Cancel the event and it does not happen. |
| **Generator objective was completed** | `generator`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after the reward for turning on a generator was given. |
| **Round ended** | `leadingTeam`, `showSummary` | Happens right after the round ended and the summary shows. It says who won. |
| **Round is about to end** | `leadingTeam` | Happens when one side has won and the round is about to close. You can change the winner. Cancel it and the round goes on; the game asks again a few seconds later. |
| **Round is about to start** |  | Happens when the lobby countdown ends or an admin forces the start. Cancel it and only a forced start is stopped; to keep everyone in the lobby, use the Lock the lobby block instead. |
| **Round is restarting** |  | Happens the moment the server starts restarting for the next round, just before everything of this round is cleared away. Only package scripts get it. |
| **Round started** |  | Happens the moment the round starts. Roles are handed out right after this, so wait a second or use the role change event before giving items. |
| **SCP damage objective is about to be completed** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens each time humans take another tenth of an SCP's health, just before they are rewarded for it. The target is the SCP that was hurt. Cancel the event and it does not happen. |
| **SCP damage objective was completed** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after the reward for taking another tenth of an SCP's health was given. |
| **SCP item objective is about to be completed** | `item`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens just before a human faction is rewarded for picking up an SCP item for the first time; the bag of candies does not count. Cancel the event and it does not happen. |
| **SCP item objective was completed** | `item`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Happens right after the reward for picking up an SCP item was given. |
| **Server checks if the round can end** | `canEnd` | Happens every few seconds while the round runs, when the game checks whether only one side is left. Set 'canEnd' to false to keep the round going, or to true to end it. *(advanced)* |
| **Server is waiting for players** |  | Happens once when the server is ready for a new round and waits in the lobby. The map exists, but the round has not begun. |
| **When the number of players reaches a number** | `count` | Counts everyone who has joined, in the lobby and in the round. 'Goes up to' fires when the number becomes this or more, 'goes down to' when it becomes this or less. |
| **When the round has run for a while** | `elapsed` | Fires once in every round. A script that starts after the time has passed does not fire it any more. |

### Respawn waves

| Event | Gives | What it does |
|---|---|---|
| **A faction is about to reach an influence milestone** | `faction`, `threshold`, `milestoneIndex` | Happens when a faction collects enough influence to reach a milestone, which gives it a bonus for the next respawn wave. Cancel the event and it does not happen. |
| **A faction reached an influence milestone** | `faction`, `threshold`, `milestoneIndex` | Happens right after a faction reached an influence milestone. |
| **A faction's influence changed** | `faction`, `influence` | Happens right after the influence of a faction changed. |
| **A faction's influence is about to change** | `faction`, `influence` | Happens when a faction gains or loses influence, which decides how strong its next respawn wave is. You can change the new value. Cancel the event and it does not happen. |
| **A respawn wave arrived** | `wave`, `players` | Happens right after a respawn wave arrived. You get the wave and the players who became part of it. |
| **A respawn wave is about to arrive** | `wave`, `spawningPlayers` | Happens when dead players are about to be turned into the new team. You get the wave and the players it takes. Cancel it and nobody arrives: the wave is used up. |
| **Next respawn wave is about to be chosen** |  | Happens when a timer ran out and the game picks which team arrives next, before the arrival is announced. Cancel it and the wave waits: the game asks again right away until you allow it. |
| **Next respawn wave was chosen** | `wave` | Happens right after the game picked which team arrives next. |

### Warhead and decontamination

| Event | Gives | What it does |
|---|---|---|
| **Blast door is about to move** | `blastDoor`, `newState` | Happens when the big blast doors of the surface open or close, for example just before the warhead goes off. 'newState' is yes when they open. Cancel the event and it does not happen. |
| **Blast door moved** | `blastDoor`, `newState` | Happens right after the blast doors opened or closed. |
| **Dead man's switch is about to start** |  | Happens when neither side has had any reinforcements left for a few minutes and the game is about to start the warhead itself (dead man's switch). Cancel it and the waiting starts over. |
| **Dead man's switch started** |  | Happens right after the dead man's switch started the warhead. It cannot be stopped. |
| **Light Containment decontamination is about to start** |  | Happens when the decontamination of the Light Containment Zone is about to begin; doors lock and gas fills the zone. Cancel the event and it does not happen. |
| **Light Containment decontamination started** |  | Happens right after the decontamination of the Light Containment Zone started. |
| **Light Containment decontamination warning** | `phase` | Happens each time the announcer warns about the coming decontamination. 'phase' says which warning it is, counting from 0. |
| **Player is about to open the warhead button cover** | `player`, `canOpen` | Happens when a player tries to open the cover of the warhead button on the surface; without the right keycard it starts out cancelled. Cancel it to keep it shut, or allow the event to open it anyway. |
| **Player is about to pull the warhead lever** | `player`, `enabled` | Happens when a player moves the lever of the panel in the warhead silo. 'enabled' is the new position of the lever. Cancel the event and it does not happen. |
| **Player opened the warhead button cover** | `player` | Happens right after a player opened the protective cover of the warhead button. |
| **Player pulled the warhead lever** | `player`, `enabled` | Happens right after a player moved the lever of the warhead panel. |
| **Warhead countdown is about to be stopped** | `player` | Happens when someone tries to stop a running warhead countdown, which is not possible in the last 10 seconds. Cancel it and the countdown goes on. |
| **Warhead countdown is about to start** | `isAutomatic`, `suppressSubtitles`, `player` | Happens when someone presses the warhead button or the automatic countdown begins, before the countdown runs. The player is the server itself when it started on its own. Cancel the event and it does not happen. |
| **Warhead countdown started** | `isAutomatic`, `suppressSubtitles`, `player` | Happens right after the warhead countdown began. The player is the server itself when it started on its own. |
| **Warhead countdown was stopped** | `player` | Happens right after a running warhead countdown was stopped. |
| **Warhead exploded** | `player` | Happens right after the warhead exploded and the facility was destroyed. |
| **Warhead is about to explode** | `player` | Happens when the countdown reaches zero, just before everyone still inside the facility is killed. Cancel it and the warhead waits at zero and asks again every moment. |

### SCP-914

| Event | Gives | What it does |
|---|---|---|
| **A player in the booth is about to be upgraded** | `newPosition`, `knobSetting`, `player` | Happens for every player standing in the intake booth when SCP-914 runs. You can change where they come out. Cancel the event and it does not happen. |
| **A player in the booth was upgraded** | `newPosition`, `knobSetting`, `player` | Happens right after a player in the booth went through SCP-914. |
| **An item in a player's inventory is about to be upgraded** | `knobSetting`, `item`, `player` | Happens for every item in the inventory of a player standing in the intake booth when SCP-914 runs. You can change the setting for it. Cancel the event and it does not happen. |
| **An item in a player's inventory was upgraded** | `oldItemType`, `knobSetting`, `item`, `player` | Happens right after an item in an inventory was upgraded. You get the new item and the type it was before. |
| **An item on the floor is about to be upgraded** | `newPosition`, `knobSetting`, `pickup` | Happens for every item lying in the intake booth when SCP-914 runs. You can move the result or change the setting. Cancel the event and it does not happen. |
| **An item on the floor was upgraded** | `oldItemType`, `newPosition`, `knobSetting`, `pickup` | Happens right after an item on the floor was upgraded. You get the new item and the type it was before. |
| **Recipe used in SCP-914** | `player`, `input`, `output`, `recipe`, `setting` | Runs when SCP-914 handled an item with one of your recipes instead of its own rules. 'player' is empty for an item that lay on the ground. |
| **SCP-914 is about to start** | `knobSetting`, `player` | Happens when a player presses the start button of SCP-914. You can change the setting that is used. Cancel it and the machine does not start. |
| **SCP-914 setting changed** | `oldKnobSetting`, `knobSetting`, `player` | Happens right after the knob of SCP-914 was turned. You get the old and the new setting. |
| **SCP-914 setting is about to change** | `oldKnobSetting`, `knobSetting`, `player` | Happens when a player turns the knob of SCP-914. You can pick another setting. Cancel the event and it does not happen. |
| **SCP-914 started working** | `knobSetting`, `player` | Happens right after the machine was started. The items change a few seconds later; use the upgrade events to see them. |

### SCP abilities

| Event | Gives | What it does |
|---|---|---|
| **A player is about to start watching SCP-173** | `target`, `player` | Happens when a player's eyes meet SCP-173, which then cannot move. The target is the watcher. Cancel it and this watcher does not hold SCP-173 still. *(advanced)* |
| **A player is about to stop watching SCP-173** | `target`, `player` | Happens when a player looks away or can no longer see SCP-173. The target is the former watcher. Cancel it and they keep holding SCP-173 still. *(advanced)* |
| **A player started watching SCP-173** | `target`, `player` | Happens right after a player started watching SCP-173. The target is the watcher. *(advanced)* |
| **A player stopped watching SCP-173** | `target`, `player` | Happens right after a player stopped watching SCP-173. The target is the former watcher. *(advanced)* |
| **A scan by SCP-079 found nobody** | `player`, `teams`, `zones` | Happens when a scan of SCP-079 finds nobody. |
| **A scan by SCP-079 found somebody** | `player`, `teams`, `zones`, `target` | Happens when a scan of SCP-079 finds a player, who is given as the target. |
| **An SCP lost its hume shield** | `player` | Happens when the hume shield of an SCP drops to zero. Until it comes back, the SCP takes damage to its health. |
| **SCP-049 is about to finish reviving a corpse** | `ragdoll`, `target`, `player` | Happens when the revival is complete and the dead player is about to come back as SCP-049-2. You can pick who comes back. Cancel the event and it does not happen. |
| **SCP-049 is about to sense a player** | `target`, `player` | Happens when SCP-049 marks the player it is looking at with its Sense ability. You can pick another target. Cancel the event and it does not happen. |
| **SCP-049 is about to start reviving a corpse** | `canResurrect`, `ragdoll`, `target`, `player` | Happens when SCP-049 starts the revival of a corpse, which takes some seconds. You can allow or forbid it. Cancel the event and it does not happen. |
| **SCP-049 is about to touch a player** | `player`, `target`, `attacker`, `instantKill`, `isSenseTarget`, `cooldownTime` | Happens when SCP-049 hits a player with its touch. You can decide whether it kills at once and change the cooldown. Cancel the event and it does not happen. |
| **SCP-049 is about to use the Doctor's Call** | `player` | Happens when SCP-049 uses the Doctor's Call: for 20 seconds its zombies see where it is, and those within 10 metres of it rebuild a hume shield. Cancel the event and it does not happen. |
| **SCP-049 killed the player it sensed** | `player`, `target` | Happens when SCP-049 kills the player it marked with Sense. |
| **SCP-049 lost the player it sensed** | `player`, `target` | Happens when the Sense mark ends without a kill: the time ran out, SCP-049 lost sight of the player or it hit someone else. |
| **SCP-049 revived a corpse** | `target`, `player` | Happens right after a dead player came back as SCP-049-2. The target is the revived player. |
| **SCP-049 sensed a player** | `target`, `player` | Happens right after SCP-049 marked a player with Sense. |
| **SCP-049 touched a player** | `player`, `target`, `attacker`, `instantKill`, `isSenseTarget` | Happens right after SCP-049 touched a player. It says if the touch killed at once and if the victim was marked by Sense. |
| **SCP-049 used the Doctor's Call** | `player` | Happens right after SCP-049 used the Doctor's Call. |
| **SCP-079 blacked out a room** | `player`, `lightsController`, `room` | Happens right after SCP-079 turned off the lights of a room. |
| **SCP-079 blacked out a zone** | `player`, `zone` | Happens right after SCP-079 turned off the lights of a whole zone. |
| **SCP-079 chose a team to scan** | `player`, `team`, `active` | Happens when SCP-079 ticks or unticks a team in the scan menu. |
| **SCP-079 chose a zone to scan** | `player`, `zone`, `active` | Happens when SCP-079 ticks or unticks a zone in the scan menu. |
| **SCP-079 ended a room lockdown** | `player`, `room` | Happens right after SCP-079 released a room lockdown. |
| **SCP-079 fired a tesla gate** | `player`, `tesla` | Happens right after SCP-079 made a tesla gate fire. |
| **SCP-079 gained experience** | `player`, `amount`, `reason`, `subject` | Happens right after SCP-079 earned experience points. |
| **SCP-079 is about to be recontained** | `player`, `activator` | Happens when the overcharge is about to destroy SCP-079: after all generators are on and someone pressed the button in its room, or when it is the last SCP left. Cancel it and SCP-079 survives. |
| **SCP-079 is about to black out a room** | `player`, `lightsController`, `room` | Happens when SCP-079 turns off the lights of a room for a while. Cancel the event and it does not happen. |
| **SCP-079 is about to black out a zone** | `player`, `zone` | Happens when SCP-079 turns off the lights of a whole facility zone for a while. Cancel the event and it does not happen. |
| **SCP-079 is about to end a room lockdown** | `player`, `room` | Happens when a room lockdown of SCP-079 ends, because it released it or the time ran out. Cancel it and the room stays locked. |
| **SCP-079 is about to fire a tesla gate** | `player`, `tesla` | Happens when SCP-079 makes a tesla gate fire by itself. Cancel the event and it does not happen. |
| **SCP-079 is about to gain experience** | `player`, `amount`, `reason`, `subject` | Happens when SCP-079 earns experience points, for example for a kill nearby. You can change the amount and the reason. Cancel the event and it does not happen. |
| **SCP-079 is about to lock a door** | `player`, `door` | Happens when SCP-079 locks a door with its ability. Cancel the event and it does not happen. |
| **SCP-079 is about to lock down a room** | `player`, `room` | Happens when SCP-079 closes and locks all doors of a room at once. Cancel the event and it does not happen. |
| **SCP-079 is about to ping a place** | `player`, `position`, `normal`, `pingType` | Happens when SCP-079 marks a place for other SCPs. You can move the mark or change its kind. Cancel the event and it does not happen. |
| **SCP-079 is about to reach a new tier** | `player`, `tier` | Happens when SCP-079 has enough experience for the next tier, which unlocks new abilities. Cancel the event and it does not happen. |
| **SCP-079 is about to switch camera** | `player`, `camera` | Happens when SCP-079 jumps to another camera. You can pick a different camera. Cancel the event and it does not happen. |
| **SCP-079 is about to unlock a door** | `player`, `door` | Happens when a door SCP-079 locked opens its lock, because SCP-079 released it, ran out of energy or lost sight of it. Cancel the event and it does not happen. |
| **SCP-079 locked a door** | `player`, `door` | Happens right after SCP-079 locked a door. |
| **SCP-079 locked down a room** | `player`, `room` | Happens right after SCP-079 locked down a room. |
| **SCP-079 moved to another speaker** | `player`, `speaker` | Happens when SCP-079 switches the speaker it talks through. |
| **SCP-079 opened or closed its map** | `player`, `active` | Happens when SCP-079 opens or closes its map. |
| **SCP-079 pinged a place** | `player`, `position`, `normal`, `pingType` | Happens right after SCP-079 marked a place for other SCPs. |
| **SCP-079 reached a new tier** | `player`, `tier` | Happens right after SCP-079 reached the next tier. |
| **SCP-079 started a scan** | `player`, `teams`, `zones` | Happens when SCP-079 starts a scan for chosen teams and zones. |
| **SCP-079 switched camera** | `player`, `camera` | Happens right after SCP-079 switched to another camera. |
| **SCP-079 unlocked a door** | `player`, `door` | Happens right after SCP-079 unlocked a door. |
| **SCP-079 was recontained** | `player`, `activator` | Happens right after SCP-079 was recontained. 'activator' is who broke the glass of the button, or empty when nobody did. |
| **SCP-079's auxiliary power changed** | `player`, `previousAux`, `newAux` | Happens after the auxiliary power of SCP-079 changed. It happens very often. |
| **SCP-079's auxiliary power is about to change** | `player`, `previousAux`, `newAux` | Happens before the auxiliary power of SCP-079 changes. It happens very often. Cancel the event and it does not happen. |
| **SCP-079's scan countdown started again** | `player`, `teams`, `zones`, `cooldown` | Happens when the waiting time of the next scan starts over. |
| **SCP-079's signal is about to be lost or regained** | `player`, `projectile`, `currentlyLost`, `lockoutDuration` | Happens when an SCP-2176 lamp is about to cut SCP-079 off, or the signal is about to return. Cancel the event and it does not happen. |
| **SCP-079's signal was lost or regained** | `player`, `projectile`, `lost`, `lockoutDuration` | Happens after SCP-079 lost its signal or got it back. |
| **SCP-096 attacked a door** | `player`, `door`, `attackType` | Happens after SCP-096 hit a door. |
| **SCP-096 attacked a player** | `player`, `target`, `isTracked`, `attackType`, `attacker` | Happens after SCP-096 hit a player. |
| **SCP-096 attacked a window** | `player`, `window`, `attackType` | Happens after SCP-096 hit a window. Cancel changes nothing here, the window was already hit. |
| **SCP-096 charged** | `player` | Happens right after SCP-096 started its charge. |
| **SCP-096 covered its face** | `player` | Happens right after SCP-096 covered its face. |
| **SCP-096 forced a gate open** | `player`, `gate` | Happens right after SCP-096 forced a gate open. |
| **SCP-096 got a new target** | `player`, `target`, `wasLooking` | Happens right after a player became a target of SCP-096. |
| **SCP-096 got enraged** | `player`, `initialDuration` | Happens right after SCP-096 started its rage. |
| **SCP-096 is about to attack a door** | `player`, `door`, `attackType` | Happens before SCP-096 hits a door in its rage. Cancel the event and it does not happen. |
| **SCP-096 is about to attack a player** | `player`, `target`, `isTracked`, `attackType`, `attacker` | Happens before SCP-096 hits a player in its rage. Cancel the event and it does not happen. |
| **SCP-096 is about to attack a window** | `player`, `window`, `attackType` | Happens before SCP-096 hits a window in its rage. Cancel the event and it does not happen. |
| **SCP-096 is about to charge** | `player` | Happens when SCP-096 starts its charge forward while enraged. Cancel the event and it does not happen. |
| **SCP-096 is about to cover its face** | `player` | Happens when SCP-096 covers its face to hold back its tears; its shield recovers faster meanwhile. Cancel the event and it does not happen. |
| **SCP-096 is about to force a gate open** | `player`, `gate` | Happens when SCP-096 rips open a large gate while enraged. Cancel the event and it does not happen. |
| **SCP-096 is about to get a new target** | `player`, `target`, `wasLooking` | Happens when a player sees the face of SCP-096, or hurts it, and becomes one of the players it will hunt. Cancel it to spare that player. |
| **SCP-096 is about to get enraged** | `player`, `initialDuration` | Happens when SCP-096 starts its rage to kill everyone who saw its face. You can change how long the rage lasts at first. Cancel the event and it does not happen. |
| **SCP-096 is about to start crying again** | `player` | Happens when SCP-096 stops covering its face and goes back to normal. Cancel the event and it does not happen. |
| **SCP-096 started crying again** | `player` | Happens right after SCP-096 stopped covering its face. |
| **SCP-096's mood changed** | `player`, `state` | Happens right after SCP-096's mood changed. |
| **SCP-096's mood is about to change** | `player`, `state` | Happens when SCP-096 goes between calm, distressed, enraged and calming down. You can pick another state. Cancel the event and it does not happen. |
| **SCP-106 attacked** | `player`, `target`, `isTraumatized`, `isCorroding`, `attacker` | Happens after SCP-106 hit a player. |
| **SCP-106 caught a player** | `player`, `target`, `attacker` | Happens right after SCP-106 dragged a player into the pocket dimension. |
| **SCP-106 changed stalk mode** | `isStalkActive`, `player` | Happens right after SCP-106 turned its stalk ability on or off. |
| **SCP-106 is about to attack** | `player`, `target`, `isTraumatized`, `isCorroding`, `attacker` | Happens before SCP-106 hits a player. Cancel the event and it does not happen. |
| **SCP-106 is about to catch a player** | `player`, `target`, `attacker` | Happens when SCP-106 hits a player who is already corroding, its second hit, and is about to drag them into the pocket dimension. Cancel it to let them go. |
| **SCP-106 is about to change stalk mode** | `isStalkActive`, `player` | Happens when SCP-106 turns its stalk ability on or off. 'isStalkActive' is the new state. Cancel the event and it does not happen. |
| **SCP-106 is about to jump to a place** | `player`, `destinationPosition` | Happens when SCP-106 uses the Hunter Atlas to jump to a chosen spot. You can change 'destinationPosition'. Cancel the event and it does not happen. |
| **SCP-106 is about to sink or rise** | `isSubmerging`, `player` | Happens when SCP-106 sinks into the floor or comes back up. 'isSubmerging' says which. Cancel the event and it does not happen. |
| **SCP-106 jumped to a place** | `player`, `originalPosition` | Happens right after SCP-106 teleported with the Hunter Atlas. It knows where it came from. |
| **SCP-106 sank or rose** | `isSubmerging`, `player` | Happens right after SCP-106 sank into the floor or came back up. |
| **SCP-106's vigor changed** | `oldValue`, `value`, `player` | Happens right after the energy of SCP-106 changed. It runs very often while the energy refills. *(advanced)* |
| **SCP-106's vigor is about to change** | `oldValue`, `value`, `player` | Happens when the energy SCP-106 spends on abilities changes. The value is between 0 (empty) and 1 (full); you can change the new value. Cancel the event and it does not happen. *(advanced)* |
| **SCP-127 gained experience** | `scp127Item`, `experienceGain` | Happens right after SCP-127 earned experience. |
| **SCP-127 is about to gain experience** | `scp127Item`, `experienceGain` | Happens when SCP-127 earns experience from its owner's actions. You can change the amount. Cancel the event and it does not happen. |
| **SCP-127 is about to reach a new tier** | `scp127Item`, `tier` | Happens when SCP-127 has enough experience to become stronger. Cancel the event and it does not happen. |
| **SCP-127 is about to say something** | `scp127Item`, `voiceLine`, `priority` | Happens when the talking gun SCP-127 is about to speak a voice line. You can pick another line or be quiet. Cancel the event and it does not happen. |
| **SCP-127 reached a new tier** | `scp127Item`, `tier` | Happens right after SCP-127 became stronger. |
| **SCP-127 said something** | `scp127Item`, `voiceLine`, `priority` | Happens right after SCP-127 spoke a voice line. |
| **SCP-173 blinked to a place** | `player`, `position` | Happens right after SCP-173 jumped forward. |
| **SCP-173 is about to blink to a place** | `player`, `position` | Happens when SCP-173 jumps forward while nobody watches. You can change the destination. Cancel the event and it does not happen. |
| **SCP-173 is about to leave a tantrum puddle** | `player` | Happens when SCP-173 leaves a puddle that slows players who walk through it and stops them from sprinting. Cancel the event and it does not happen. |
| **SCP-173 is about to make a sound** | `soundId`, `player` | Happens when SCP-173 makes a typical sound, such as a snap or a teleport. You can pick another sound. Cancel the event and it does not happen. |
| **SCP-173 is about to snap a neck** | `player`, `target`, `attacker` | Happens when SCP-173 goes for a player's neck. You can pick another target. |
| **SCP-173 is about to start or stop its dash** | `active`, `player` | Happens when SCP-173 turns its very fast run on or off. Cancel the event and it does not happen. |
| **SCP-173 left a tantrum puddle** | `tantrum`, `player` | Happens right after SCP-173 placed a tantrum puddle. You get the puddle itself. |
| **SCP-173 made a sound** | `soundId`, `player` | Happens right after SCP-173 made a sound. |
| **SCP-173 snapped a neck** | `player`, `target`, `attacker` | Happens right after SCP-173 tried to snap a player's neck; the target is usually dead. |
| **SCP-173 started or stopped its dash** | `active`, `player` | Happens right after SCP-173 turned its very fast run on or off. |
| **SCP-3114 dropped its disguise** | `player`, `forced` | Happens right after SCP-3114 dropped its disguise. 'forced' says whether the time ran out. |
| **SCP-3114 is about to drop its disguise** | `player`, `forced` | Happens when SCP-3114 shows its skeleton again, by choice or because the disguise ran out. 'forced' says which. Cancel the event and it does not happen. |
| **SCP-3114 is about to let go of a victim** | `player`, `target`, `attacker` | Happens when SCP-3114 stops strangling: it let go, was hurt, or the victim got away or died. Cancel it and it keeps strangling. |
| **SCP-3114 is about to start dancing** | `player`, `danceId` | Happens when the idle skeleton starts one of its dances. You can pick the dance by its number, 'danceId'. Cancel the event and it does not happen. |
| **SCP-3114 is about to start strangling** | `player`, `target`, `attacker` | Happens when SCP-3114 grabs a player by the neck. The target is the victim. Cancel the event and it does not happen. |
| **SCP-3114 is about to take a disguise** | `player`, `ragdoll` | Happens when SCP-3114 puts on the look of a corpse. Cancelling it keeps the skeleton form. |
| **SCP-3114 let go of a victim** | `player`, `target`, `attacker` | Happens right after SCP-3114 stopped strangling. |
| **SCP-3114 started dancing** | `danceId`, `player` | Happens right after the skeleton started dancing; 'danceId' tells which dance. |
| **SCP-3114 started strangling** | `player`, `target`, `attacker` | Happens right after SCP-3114 grabbed a player by the neck. |
| **SCP-3114 took a disguise** | `player`, `ragdoll` | Happens right after SCP-3114 took the look of a corpse. |
| **SCP-939 asked for its amnesia cloud** | `player`, `targetState` | Happens when SCP-939 starts or stops holding the key for its amnesia cloud. |
| **SCP-939 hit a player** | `player`, `target`, `attacker`, `damage` | Happens right after SCP-939 hit a player. |
| **SCP-939 imitated a sound** | `player`, `playedSequence` | Happens right after SCP-939 imitated a sound. |
| **SCP-939 is about to hit a player** | `target`, `player`, `attacker`, `damage` | Happens when SCP-939 hits a player with its claws or its leap. You can change the target and the damage. Cancel the event and it does not happen. |
| **SCP-939 is about to imitate a sound** | `player`, `selectedSequence`, `cooldownTime` | Happens when SCP-939 plays one of its built-in sounds that imitate the facility. You can pick the sound and the cooldown. Cancel the event and it does not happen. |
| **SCP-939 is about to leap** | `player`, `lungeState` | Happens when SCP-939 leaps forward and again when it lands. You can change the state. Cancel the event and it does not happen. |
| **SCP-939 is about to release an amnestic cloud** | `player` | Happens when SCP-939 releases a cloud that makes players forget. Cancel the event and it does not happen. |
| **SCP-939 leaped** | `player`, `lungeState` | Happens right after SCP-939 leaped or landed. |
| **SCP-939 released an amnestic cloud** | `player`, `amnesticCloud` | Happens right after SCP-939 released a cloud. You get the cloud itself. |
| **SCP-939 started or stopped focusing** | `player`, `focusState` | Happens when SCP-939 starts or stops focusing: it then stands still and silent, ready to leap. |
| **Stare time of SCP-049-2 changed** | `player`, `isLooking` | Happens while a zombie is being looked at or stops being looked at. |
| **When SCP-953 changes its look** | `player`, `role`, `revealed` | Runs when SCP-953 has begun to take on a disguise or to show its real form. |
| **When SCP-953 decides about a grabbed player** | `player`, `decision` | Runs when SCP-953 chooses to kill the grabbed player for its strength or to take on the look of that player. The player dies either way. |
| **When SCP-953 grabs a player** | `player`, `target` | Runs when the pounce of SCP-953 grabs a bewitched player. A few seconds later it chooses what happens to that player. |
| **When SCP-953 is about to bewitch players** | `player`, `targets` | Runs before SCP-953 drops its disguise and stuns everybody around it. You can stop it. |
| **When SCP-953 is about to change its look** | `player`, `role` | Runs before SCP-953 takes on a disguise or shows its real form with its menu or its bewitching. You can stop it. The disguise it takes from a grappled player is not included. |
| **When SCP-953 starts or ends its fox hunt** | `player`, `hunting` | Runs when SCP-953 goes down on four legs to run faster and when it stands up again. |
| **When the pounce of SCP-953 changes** | `player`, `state`, `before` | Runs when SCP-953 starts to charge its pounce, jumps, misses, hits or grabs a player. |
| **Zombie finished eating a corpse** | `player`, `ragdoll` | Happens right after SCP-049-2 finished eating a corpse and healed. |
| **Zombie is about to finish eating a corpse** | `healAmount`, `addToConsumedRagdollList`, `healIfAlreadyConsumed`, `player`, `ragdoll` | Happens when the meal is done and the zombie is about to heal. You can change how much it heals. Cancel the event and it does not happen. |
| **Zombie is about to start eating a corpse** | `error`, `player`, `ragdoll` | Happens when SCP-049-2 tries to eat a corpse, even when it is not allowed (full health, already eaten). Cancel it to stop the meal, or set 'error' to 'No problem' to allow it. |
| **Zombie started eating a corpse** | `player`, `ragdoll` | Happens right after SCP-049-2 started eating a corpse. |

### Server

| Event | Gives | What it does |
|---|---|---|
| **A ban is about to be changed** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens when an existing ban on the list is about to be edited. Cancel the event and it does not happen. *(advanced)* |
| **A ban is about to be issued** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens when a ban is about to be written to the ban list, by a name, user id or address. You can change the kind of ban. Cancel the event and it does not happen. *(advanced)* |
| **A ban is about to be removed** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens when a ban is about to be taken off the ban list. Cancel the event and it does not happen. *(advanced)* |
| **A ban was changed** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens right after an existing ban was edited. *(advanced)* |
| **A ban was issued** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens right after a ban was written to the ban list. *(advanced)* |
| **A ban was removed** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Happens right after a ban was taken off the ban list. *(advanced)* |
| **Admin asked for extra player info** | `player`, `selectedIdentifiers`, `isSensitiveInfo` | Happens when an admin asks the remote admin panel for extra info lines about selected players. *(advanced)* |
| **Admin is about to look at one player's info** | `player`, `target`, `isSensitiveInfo`, `hasSensitiveInfoPerms`, `hasUserIdPerms` | Happens when an admin opens the info of one player in the remote admin panel. You can allow or hide the sensitive part. Cancel the event and it does not happen. *(advanced)* |
| **Admin is about to look at several players' info** | `player`, `targets`, `isSensitiveInfo`, `hasSensitiveInfoPerms`, `hasUserIdPerms` | Happens when an admin opens the info of several selected players in the remote admin panel. Cancel the event and it does not happen. *(advanced)* |
| **Admin is about to open the player list** | `player`, `isDescending`, `sorting`, `viewHiddenLocalBadges`, `viewHiddenGlobalBadges` | Happens when an admin opens the player list of the remote admin panel. You can change how it is sorted and which hidden badges are listed. Cancel the event and it does not happen. *(advanced)* |
| **Admin looked at one player's info** | `player`, `target`, `isSensitiveInfo`, `hasUserIdPerms` | Happens right after an admin got the info of one player in the remote admin panel. *(advanced)* |
| **Admin looked at several players' info** | `player`, `targets`, `isSensitiveInfo`, `hasUserIdPerms` | Happens right after an admin got the info of several players in the remote admin panel. *(advanced)* |
| **Admin opened the player list** | `player` | Happens right after an admin got the player list of the remote admin panel. *(advanced)* |
| **All plugins were loaded** |  | Happens once at server start, when every plugin has been loaded. *(advanced)* |
| **An admin chat message is about to be sent** | `message`, `player` | Happens when a staff member writes in the admin chat. You can change the message. Cancel the event and it does not happen. |
| **An admin chat message was sent** | `message`, `player` | Happens right after an admin chat message was sent. |
| **Connection is being checked** | `canJoin`, `userId`, `ipAddress`, `expiration`, `flags`, `region`, `signature`, `readerStartPosition`, `forceReject` | Happens while the server decides whether a connecting person may enter, when they are not a player yet: there is only their account id and address. Cancel it and they are turned away. *(advanced)* |
| **Connection was checked** | `userId`, `ipAddress`, `expiration`, `flags`, `region`, `signature`, `readerStartPosition` | Happens after the server checked a connecting person and let them through. *(advanced)* |
| **Player is about to be banned** | `player`, `playerId`, `issuer`, `reason`, `duration` | Happens when an admin or a script bans a player. You can change the reason and the length in seconds. Cancel the event and it does not happen. |
| **Player is about to be kicked** | `player`, `issuer`, `reason` | Happens when a player is about to be removed from the server. You can change the reason shown to them. Cancel the event and it does not happen. |
| **Player is about to be muted** | `player`, `issuer`, `isIntercom` | Happens when a player is about to lose their voice chat. 'issuer' is the admin who did it; 'isIntercom' says whether only the intercom is muted. Cancel the event and it does not happen. |
| **Player is about to be unmuted** | `player`, `issuer`, `isIntercom` | Happens when a muted player is about to get their voice chat back. Cancel the event and it does not happen. |
| **Player is about to report a cheater** | `player`, `target`, `reason` | Happens when a player sends a cheat report about someone to the game's central report system. The target is the accused. Cancel the event and it does not happen. *(advanced)* |
| **Player is about to report another player** | `player`, `target`, `reason` | Happens when a player reports someone to the server staff. The target is the reported player. Cancel the event and it does not happen. |
| **Player is about to show or hide their badge** | `player`, `isGlobalBadge`, `newVisibility` | Happens when a staff member turns their rank badge on or off. Cancel the event and it does not happen. *(advanced)* |
| **Player reported a cheater** | `player`, `target`, `reason` | Happens right after a cheat report was sent. The target is the accused. *(advanced)* |
| **Player reported another player** | `player`, `target`, `reason` | Happens right after a player was reported to the server staff. |
| **Player row is about to be added to the admin list** | `player`, `target`, `prefix`, `inOverwatch`, `isMuted`, `body` | Happens for every player while the remote admin player list is built. You can change the prefix and the text shown for that player. Cancel the event and it does not happen. *(advanced)* |
| **Player row was added to the admin list** | `player`, `target` | Happens for every player right after their row was added to the remote admin list. *(advanced)* |
| **Player showed or hid their badge** | `player`, `isGlobalBadge`, `newVisibility` | Happens right after a staff member turned their rank badge on or off. *(advanced)* |
| **Player was banned** | `player`, `playerId`, `issuer`, `reason`, `duration` | Happens right after a player was banned. The duration is in seconds. |
| **Player was kicked** | `player`, `issuer`, `reason` | Happens right after a player was kicked from the server. |
| **Player was muted** | `player`, `issuer`, `isIntercom` | Happens right after a player was muted. It says whether only the intercom was muted. |
| **Player was unmuted** | `player`, `issuer`, `isIntercom` | Happens right after a player was unmuted. |
| **Player's rank changed** | `player`, `groupBadge` | Happens right after a player's staff rank or badge was set or removed. *(advanced)* |
| **Player's rank is about to change** | `player`, `groupBadge` | Happens when a player's staff rank or badge is about to be set or removed. Cancel the event and it does not happen. *(advanced)* |
| **Server is shutting down** |  | Happens when the server is closing. Only quick things have time to run. |

### Phones and recordings

| Event | Gives | What it does |
|---|---|---|
| **When a phone rings, connects or hangs up** | `phone`, `state`, `before`, `player` | Runs each time a landline phone goes from one state to another. All phones of the facility share one call. |
| **When a player is about to play a recording** | `player`, `position`, `seconds` | Runs when a player presses the key on one of the audio logs of the facility and it is not playing yet. You can stop it. |
| **When a player is about to use a phone** | `player`, `phone` | Runs when a player presses the key on a landline phone, before the phone dials, answers or hangs up. You can stop it. |

### Classic ZAMERT components

| Event | Gives | What it does |
|---|---|---|
| **When a Health Object breaks** | `player`, `name`, `schematic`, `damage`, `health` | Runs right after the 'damaged' event of the same hit. |
| **When a Health Object is damaged** | `player`, `name`, `schematic`, `damage`, `health` | Also runs for the hit that breaks it. Hits that were stopped do not count. |
| **When an Interactable Object is used** | `player`, `name`, `schematic` | Runs after the actions of the classic component were done. It does not run when the player was denied, for example for lacking the keycard. |

### Logic

| Event | Gives | What it does |
|---|---|---|
| **Every few seconds** | `tick` | Runs again and again for as long as the project is there. |
| **When a signal arrives** | `signal`, `player`, `value` | Signals let scripts talk to each other, also between schematics and packages. |

## Functions

| Name | What it does |
|---|---|
| `abs(value)` | Without the minus sign. |
| `all(list, rule)` | Yes when every one fits the rule. |
| `any(list, rule)` | Yes when at least one fits the rule. |
| `bar(value, max, length, full, empty)` | A bar for a HUD: bar(30, 100, 10) gives ███░░░░░░░. |
| `best(list, rule)` | The one with the biggest number. |
| `between(from, to, part)` | A point between two positions. 0 is the first, 1 the second. |
| `cassieSeconds(text)` | How many seconds an announcement takes to say, for example cassieSeconds("BELL_START"). |
| `ceil(value)` | Rounds up. |
| `chance(percent)` | Yes with the given chance in percent: chance(25). |
| `childOf(parent, name)` | The object with this name inside another object, or nothing: childOf(door, "Handle"). |
| `clamp(value, min, max)` | Keeps a number between two limits: clamp(value, 0, 100). |
| `clock(seconds)` | Seconds as a clock: clock(75) gives 1:15. |
| `concat(values)` | Puts several things together into one text. |
| `cos(degrees)` | Cosine of an angle in degrees. |
| `count(list)` | How many are in a list. |
| `customRole(player)` | The id of the custom role the player has right now, or empty when there is none: customRole(player). |
| `direction(from, to)` | The direction from one thing to another, one metre long. |
| `distance(a, b)` | Metres between two things: players, objects, doors, rooms or positions. |
| `doorNamed(name)` | The door with a known name, for example doorNamed(Hcz096). Empty when this map has none. |
| `doorsIn(room)` | The doors of a room. |
| `doorsInZone(zone)` | The doors of a whole zone, for example doorsInZone(HeavyContainment). |
| `elevatorNamed(group)` | The elevator of a group, for example elevatorNamed(GateA01). Empty when this map has none. |
| `elevatorsInGroup(group)` | Every elevator of a group. |
| `findObject(name)` | The object with this name inside the schematic of this script, or nothing. A path works too: findObject("Door/Handle"). |
| `findObjects(name)` | Every object with this name inside the schematic of this script. |
| `findPhone(name)` | The landline phone with this name, or nothing. |
| `findPlayer(text)` | Finds a player by id, user id or name. A unique beginning of the name is enough. Nobody when it is not clear. |
| `flatDistance(a, b)` | Metres between two things, ignoring height. |
| `floor(value)` | Rounds down. |
| `generatorsIn(room)` | The generators of a room. |
| `hue(degrees)` | A colour of the rainbow: 0 to 360. Changing the number over time makes colours cycle. |
| `inZone(player, id)` | Yes when the player is alive and inside the zone with this id: inZone(player, "vault"). |
| `isItem(item, id)` | Yes when the item, the item on the ground or the text is this custom item or this item type: isItem(item, "MedGun"). |
| `itemName(item)` | The name of an item: the custom name when it has one, otherwise the readable name of its type. Works on items, items on the ground and texts. |
| `join(list, separator)` | Puts the elements together into one text: join(names, ", "). |
| `jsonText(text)` | The text made safe to put between quotes in JSON for a web request: "{jsonText(player.Nickname)}". |
| `least(list, rule)` | The one with the smallest number: least(everyone, x => distance(x, player)). |
| `lerp(from, to, part)` | A point between two numbers. 0 is the first, 1 the second, 0.5 the middle. |
| `lockersIn(room)` | The lockers of a room. |
| `lookAt(from, to)` | The rotation that looks from one thing to another. |
| `loot(table)` | Draws from a loot table and gives the names of what came out, as a list. Nothing comes out for an empty draw or a table that does not exist. |
| `map(list, rule)` | Takes one thing from each: map(everyone, x => x.Nickname). |
| `max(values)` | The biggest of the numbers. |
| `menuNumber(player, entry)` | The number a player has in a menu entry: the value of a slider, the position of a dropdown choice (starting at 0), 1 for the first choice of a toggle and 0 for the second. The starting value counts until the player changes it. |
| `menuText(player, entry)` | The words a player has in a menu entry: the typed text, or the chosen words of a toggle or dropdown. |
| `menuYes(player, entry)` | Yes when a toggle shows its first choice, a slider is not zero, a dropdown is not on its first choice, a text is not empty or a key is held down. |
| `min(values)` | The smallest of the numbers. |
| `nearestDoor(position, metres)` | The door nearest to a position. The second number limits the distance in metres, 0 means any distance. |
| `nearestPhone(position)` | The landline phone closest to a place, or nothing. |
| `nearestPlayer(position, among)` | The living player closest to a place, or nobody. Give a list as the second value to look only among those. |
| `nextWaveSeconds(wave)` | Seconds until the next wave of this kind: nextWaveSeconds("mtf"), "chaos", "miniMtf" or "miniChaos". -1 when there is no such wave. |
| `npc(id)` | An NPC as a player, by its id: npc("guide"). Empty when it is not there. |
| `npcs()` | Every NPC that is there right now, as a list of players. |
| `number(value)` | Turns something into a number. Text that is not a number gives 0. |
| `pick(list)` | One at random from a list. |
| `pickMany(list, count)` | Several different ones at random. |
| `pickupsNear(position, metres)` | The items on the ground within the distance, nearest first. |
| `playersInRoom(room)` | Players who are in a room. |
| `playersInsideZone(id)` | The living players inside the zone with this id: playersInsideZone("vault"). |
| `playersInTeam(team)` | Players in a team: playersInTeam(Team.SCPs). |
| `playersInZone(zone)` | Players who are in a zone of the facility. |
| `playersNear(position, metres)` | Living players closer than the given number of metres to a place. |
| `playersWithCustomRole(id)` | Everyone who has this custom role right now: playersWithCustomRole("medic"). |
| `playersWithRole(roleName)` | Players with a role: playersWithRole("ClassD") or the id of a custom role. |
| `point(id)` | Where a point of this project is. Points are made in Unity and move with the object or room they belong to. |
| `pointRotation(id)` | The rotation of a point of this project, in degrees. |
| `random(from, to)` | A random number between the two. Whole numbers in give a whole number out, both ends included. |
| `randomAround(center, radius)` | A random spot on the ground plane around a position. |
| `randomRoom(zone)` | A random room, of a zone if you name one. Empty when there is none. |
| `range(from, to)` | The whole numbers from one to another. |
| `rgb(red, green, blue, alpha)` | A colour from red, green and blue, 0 to 255 each. |
| `roomAt(position)` | The room a position is in. Empty outside of every room. |
| `roomNamed(name)` | A room by its name, for example roomNamed(Hcz096). When the name exists several times, one of them. Empty when this map has none. |
| `roomsInZone(zone)` | Every room of a zone, for example roomsInZone(LightContainment). |
| `roomsNamed(name)` | Every room with this name. |
| `round(value, decimals)` | Nearest whole number, or to a number of decimals: round(1.26, 1). |
| `schematic(name)` | The top of a spawned schematic by its name, or nothing when it is not there. |
| `shuffle(list)` | The same list in random order. |
| `sin(degrees)` | Sine of an angle in degrees. |
| `sortBy(list, rule)` | Sorted by a number, smallest first. |
| `sqrt(value)` | Square root. |
| `sum(list, rule)` | Adds up one number from each. |
| `teleportOn(id)` | Yes when the map teleport with this id exists and is turned on. |
| `teslasIn(room)` | The tesla gates of a room. |
| `text(value)` | Turns anything into text. |
| `vec(x, y, z)` | A position or direction from three numbers. |
| `where(list, rule)` | Only those that fit a rule: where(everyone, x => x.Health < 50). |
| `without(list, removed)` | The list without some elements: without(everyone, [player]). |
| `workstationsIn(room)` | The weapon workstations of a room. |

## Ready-made values

| Name | What it does |
|---|---|
| `time` | Seconds since the server started. Good for measuring how long something took. |
| `hour` | Hour of the day on the server, 0 to 23. |
| `minute` | Minute of the hour on the server, 0 to 59. |
| `today` | Date on the server, for example 2026-12-31. |
| `weekday` | Day of the week, 1 is Monday and 7 is Sunday. |
| `allDoors` | Every door of the facility. |
| `allElevators` | Every elevator of the facility. |
| `inLobby` | Yes while the server waits for the round to start. |
| `lobbyTime` | Seconds left on the lobby countdown. -1 while it waits for more players, 0 once the round has started. |
| `lobbyGuests` | The players who are in the lobby of your mod. |
| `allTeslas` | Every tesla gate of the facility. |
| `allGenerators` | Every generator of the facility. |
| `allLockers` | Every locker of the facility. |
| `allWorkstations` | Every weapon workstation of the facility. |
| `thisNpc` | The NPC this script is about: the one of the event, or the one the script sits next to. Empty anywhere else. |
| `allPhones` | Every landline phone of the facility. |
| `everyone` | All players on the server. NPCs and the server itself are not in it. |
| `alive` | All players who are alive, including SCPs and Tutorials. |
| `spectators` | All players who are dead and watching. |
| `humans` | All living humans: Class-D, scientists, guards, MTF, Chaos and Tutorials. SCPs are not humans. |
| `scps` | All players who are an SCP. |
| `classD` | All Class-D players. |
| `scientists` | All scientists. |
| `guards` | All facility guards. |
| `mtf` | All Foundation forces (Nine-Tailed Fox), without the facility guards. |
| `chaos` | All Chaos Insurgency players. |
| `tutorials` | All players with the Tutorial role. |
| `playerCount` | How many players are on the server. NPCs are not counted. |
| `allRooms` | Every room of the facility. |
| `roundTime` | Seconds since the round started. 0 while players are still in the lobby. |
| `roundNumber` | How many rounds this server has played since it started, counting the current one. |
| `warheadSeconds` | Seconds until the Alpha Warhead explodes. 0 when it is not counting down. |
