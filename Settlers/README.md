# Ryfylki - Settlers

Build a town in Valheim and let settlers work for you. Settlers need a house and food, use their own chest, and are managed from
the **Jarl's Table**.

**Needs [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/).** Everybody on a server needs this mod, and the server too.

> **Early version.** Most of it has been played by one person, but the newest changes have not, and nothing has been tested on a server.
>
> **Before you remove the mod:** the game deletes things that it does not know. If you open a world without this mod, the
> Jarl's Table is gone for good, with all settlers and their equipment, and so are the mines and the underground veins.

## Start

1. Build the **Jarl's Table** (hammer, Settlers, near a workbench): 10 surtling cores and 25 fine wood.
2. Press E on it and choose **Change area**. The table must be inside.
3. Put food in a chest in the town and choose it with **Choose chest** beside **Shared chest**.
4. Hire a settler and open **Details**: choose a bed with a roof above it, a chest and a job. The first five settlers cost 50 coins each, the next five 100, then 150, and so on.

While you choose something in the world, attack chooses and Escape cancels. For an area:

- Scroll moves the yellow side out or in, faster with Shift. The side changes when you clearly look along the other one.
- Right-click chooses the corner closest to you. M moves the whole area. Scroll turns a new area before you put it down.
- An area can have any shape, as long as it is not larger than its limit in square metres.

**Show border** marks the town on the ground. **Get a Jarl's Book** gives you a book that opens the same window anywhere near the town.

## The town

- Monsters can only damage doors, and go for a door that is in their way. Nothing spawns inside.
- Settlers prefer paths and paved roads. They walk around deep water when they can. They open doors on their way and close them again. Doors that need a key, drawbridges and trapdoors are not used.
- The town can have a name. Settlers in the list can be sorted by name or job.
- Settlers and thralls never damage what players built.
- Settlers without a job walk around in the town or stay at home, and pay a **tax**: 1 to 10 coins each day. The better both the food and the comfort at the bed are, the faster it rises: about 3 coins in the middle, and 10 only with the best of both. They bring it to the shared chest
  between 6:00 and 9:00. They need a bed with a roof above it. Hungry settlers pay nothing.
- While a player is in the town or within 50 m of it, the whole town stays loaded, so settlers also work at the other end of a large one. It can be turned off with F7 (Load the whole town).
- The table can be moved inside the town. It cannot be removed while there are settlers.
- **Move Town** (the red button on the General page) takes the town to another place. Everybody walks out and disappears within 2 minutes, and the table is removed. The next Jarl's Table that the same
  character builds in this world gets the name, the level, the research and all settlers. Press **Spawn** beside each of them there: it is free, and they keep their job and gear. Buildings and chests stay, and the area,
  beds, chests, work areas, posts and gates are chosen again. Until everybody is gone, the move can be stopped.

| Level | Largest area | Settlers | Cost |
| --- | --- | --- | --- |
| 1 | 1600 m² | 5 | |
| 2 | 3025 m² | 8 | 40 fine wood, 20 bronze |
| 3 | 4900 m² | 12 | 60 core wood, 30 iron |
| 4 | 7225 m² | 16 | 80 fine wood, 30 silver |
| 5 | 10000 m² | 20 | 100 fine wood, 40 black metal |

### Raids

- Raids only come to towns, and only while somebody is there. Other bases are left alone. After the death of any player there is peace for 5 minutes.
- Raiders appear outside the town. With **Add gate** (tab General) you mark where the ways out are, and then raiders come from there. **Show gates** shows them through walls: look at one and press Delete to remove it, or Esc to stop. **Remove gates** removes all.
- Each level of the town makes raids 25% larger, so they are twice as large at level 5.
- With the upgrade **Scout**, the tab General warns about 5 minutes before a raid, and you can hang up a **Warning Bell** (20 iron, near a forge) below a roof.
  It rings at the warning and for 15 seconds when the raid begins, and is heard in the whole town.

- With the upgrade **Call to arms**, press Shift + E at the Warning Bell or the button on the tab General during a raid, or whenever enemies are in the town. For 3 minutes everybody with a weapon joins the fight, thralls too,
  and all of them, guards too, have 150 more health and do 15% more damage. The town must have a Warning Bell, which then rings. The next call is possible 5 minutes after the end. Those who are badly hurt still run home.

### The travelling merchant

Walks into the town with a cart for one day, and comes again after 3 to 5 days. Takes one of the gates, if you marked any (tab General), and stops on a paved road if there is
room, otherwise on a path or other ground, but never on a field. The way must be about 2 m wide. Without a way in, the merchant stays outside. After the visit they walk out again.
 Press E to trade. The goods depend on the bosses that are dead, and are others each time.
Ores and other rare things are only there now and then. There is a limit for each thing, and for the coins that the merchant has. What you pay is added to them. **Send away** ends the visit.

## Settlers

- One piece of food lasts a day. They take the best in the shared chest, then in their own chest.
- **Strike**: settlers without a bed, or hungry ones when there is no food in the shared chest and their own chest, walk around in the town with a sign.
  It shows a bed or food with a red Ø over it. They go back to work when they have what they miss. Guards on strike still fight when monsters come.
- **Stop working** gives a settler free time: they walk around in the town and talk to the others, and need no food and no pay.
- They work for a while and then rest at home. Better food and more comfort at the bed make the rest shorter.
- At 18:00 they go home and sit on a chair if there is one. They sleep from 21:00 to 6:00. Guards stay on duty, unless you change it with F7.
- Press E on a settler to see their gear and what they carry. Click (left or right) or drag items to give or take them: armour, cape, weapon, shield and three tools.
- Settlers, guards and thralls stagger when they are hit too hard. They walk around you and each other. Somebody who is stuck for long is put beside the table.
- They hide when monsters come. If they are attacked they fight back with their weapon, or run home when they have none or are badly hurt.
- A dead settler lies on the ground for 5 minutes. Hold E for 10 seconds to revive them; damage interrupts you. At the table it costs 50 coins at any time.
- The line **Job** also shows the last job, so you can find the way back after you changed it.
- They stop when the chest is full or gone, or when a tool is missing. The table tells why.

| Job | Needs | What it does |
| --- | --- | --- |
| Guard | 2 coins a day in the shared chest. Weapon, shield and armour from you | Stands at a post and looks where you point the arrow (scroll to turn it), patrols (walking or running), or goes after everything that attacks a settler. Without a post, walks around the town. On a round, guards stay on roads and floors in the open. Somebody who was pushed away from the post goes back. **Combat style**: Aggressive stays close to the enemy; Defensive steps back after each hit, keeps archers at a distance, and stays away below half health; Healer (after research) fights the same way, and revives dead settlers in 5 seconds when no enemy is within 12 m and nothing attacks the healer. An archer on a tower shoots from there, and goes down to help when nothing can be hit. Brings home what its kills drop. Fills ballistas in the town and up to 20 m around it that are three quarters full or less with missiles from its own chest: the kind that is already in the ballista, or the best one when it is empty. A ballista on a parapet is filled from the floor below it. A shield counts as some armour. Fights close, or with a bow or crossbow from a tool slot, without arrows |
| Forester | A work area within 100 m of the town, and an axe in a tool slot | Fells the trees that the axe is good enough for, and plants new ones in the shares you choose. A better axe fells more trees in each round. With nothing else to do, takes care of small trees, which then grow faster. Can also only plant and take care, with more distance between the trees |
| Farmer | A work area, a cultivator in a tool slot, seeds in the chest | Harvests ripe crops and plants new ones in the shares you choose. Only uses ground that you have cultivated |
| Miner | A mine, and a pickaxe that is good enough in a tool slot | Works in the mine you choose. One miner for each mine |
| Gatherer | A chest | Leaves in the morning and comes back just before 18:00 with plants, berries, stones and more from the biomes within 500 m |
| Hunter | A bow or crossbow in a tool slot. No arrows | The same with animals. Stronger animals need a better bow |
| Fisherman | A work area with water within 100 m of the town, a fishing rod in a tool slot, and the right bait in the chest | Stands at the shore or on a dock and catches the fish that live in that water. Each fish costs one bait. Without chosen shares, catches everything it has bait for |
| Thrall | Nothing. A weapon and armour from you | Walks around in the town until you take them along. See below |
| Cook | Ingredients in the own chest, and stations in the town with fire where they need it | Makes the dishes you choose and puts them back in the own chest. Up to 3 portions at a time, or as many as the station has room for. Lights the fire with wood from the chest. Each dish takes as long as it takes you. Takes wood for the oven from the same chest |
| Brewer and Beekeeper | Ingredients, or finished mead bases, in the own chest. A fermenter with a roof and walls around it, a crafting station for mead bases, or beehives, birds' nests or sap extractors in the town | Makes the mead bases of what you choose, fills the fermenters, and brings the finished mead to the own chest. The brewing takes the normal time. Empties every fermenter in the town, also those you filled. Collects honey, feathers and sap from all of them |

Kinds that are missing, or do not live near the town, are red in the list and skipped. Point at one to see why.

Gatherers, hunters and fishermen have good and bad days: from 40% less to 40% more than on an average day.

Trees that can be planted give 1.2 seeds on average, also when you fell them yourself.

In a world with the modifier "passive enemies", monsters leave settlers alone too, until a settler attacks them.

All numbers can be changed with F7.

## While you are away

The game only runs places near players. When you come back, the mod works out what the settlers did in the meantime, up to 30 days. They
use real food, pay, seeds, bait and ingredients from the chests, and stop when something runs out or the chest is full. Trees and crops give what
could have grown, shared between those who work in the same area, and look the same as when you left. The first time in an older town, this counts from when you leave it next.

## Research

The tab **Research** at the table has these upgrades.

**Travel** decides how far away a mine can be. Without it, miners go up to 1500 m. Each upgrade needs the next boss dead, and is paid from your
inventory and the chests in the town. The way takes less of the day with each one: with the last, 25% for 5000 m and 50% for 10000 m.

| Upgrade | Reaches | Coins | Upgrade | Reaches | Coins |
| --- | --- | --- | --- | --- | --- |
| Raft | 2500 m | 100 | Lox Caravan | 8000 m | 2000 |
| Karve | 3500 m | 250 | Dvergr Skiff | 10000 m | 3500 |
| Longship | 5000 m | 500 | Drakkar | 13000 m | 5000 |
| Wolf Sled | 6500 m | 1000 | Moose Sleigh | whole map | 7500 |

The boats also cost ten times what the boat in the game does.

All research is paid from your inventory and the chests in the town.

**Biomes** has a level from 1 to 8, one for each biome, for miners, gatherers, hunters and fishermen. The other jobs work with what you give them.

- Gatherers, hunters and fishermen bring things from a biome when its boss is dead and their level is high enough. The ocean is always open.
- Miners need level 2 for copper and tin, 3 for iron, 4 for silver, 6 for the giant brains, 7 for flametal and 8 for gold. Level 5 opens nothing of its own. Stone is always possible.
- A level needs the dead boss, a town level, 25 coins more each time, and something that belongs to the job.

**Efficiency** has five expensive upgrades for each job. Each one gives 10% more resources, or makes cooks need less time.

**Combat and defence** has everything about fighting:

- **Armour** (five levels): settlers, guards and thralls only get half of what their armour is worth. Each level adds 10%, up to all of it.
- **Damage** (five levels): each level makes all settlers, guards and thralls hit 10% harder.
- **Stamina**, **Healer**, **Berserker Tactics**, **Troll Tactics**, **Ballista Defence**, **Reinforced Doors** and **Defensive Measures**: see below.

| Level | Coins | Bars | For armour | For damage |
|---|---|---|---|---|
| 1 | 250 | 20 bronze | 20 troll hides | 50 bone fragments |
| 2 | 350 | 20 iron | 10 chains | 10 withered bones |
| 3 | 500 | 20 silver | 50 wolf pelts | 20 wolf fangs |
| 4 | 750 | 30 black metal | 50 lox pelts | 50 needles |
| 5 | 1000 | 50 flametal | 50 asksvin hides | 50 charred bones |

**Stamina** is for everybody who fights. They start with 100 and get 5 back each second while they do not attack. An attack costs 10. Without any left they keep away until half of it is back.
Each of the five upgrades gives guards and thralls 25 more, and it comes back 10% faster.

| Level | Coins | Food |
|---|---|---|
| 1 | 150 | 40 honey |
| 2 | 350 | 20 carrot soups |
| 3 | 650 | 40 sausages |
| 4 | 1100 | 20 onion soups |
| 5 | 1800 | 20 lox pies |

The other upgrades:

- **Landnám** (1000 coins, 2000 stone, 2000 wood): the largest area of every town level is twice as large, so 20000 m² at level 5. No side is longer than 160 m.
- **Veizla** (3000 coins, 50 lox pies, 50 honey glazed chickens, 50 roasted crust pies): 5 more settlers at every town level.
- **Bows** (25 coins): guards and thralls can fight with a bow or crossbow.
- **Scout** (100 bronze, 50 troll hides, 250 coins): warns before a raid. See above.
- **Call to arms** (20 silver, 250 coins, after Scout): everybody fights in a raid. See above.
- **Healer** (2500 coins, 500 cloudberries, 50 lox pies): guards can get the combat style Healer. See the table of jobs.
- **Berserker Tactics** (3 Berserker trophies, 20 black metal): everybody who fights a Berserker runs from the great slam.
  Those with a bow or crossbow in a tool slot keep away and shoot, guards without the upgrade Bows too. The others hit it from behind when it fights somebody else, also during the slam, or wait for the slam and hit afterwards.
- **Troll Tactics** (3 troll trophies, 50 coins): the same for trolls. Everybody runs from the slam and the swings of a tree trunk, archers keep away and shoot, and the others hit from behind when they can, or after each heavy attack.
- **Ballista Defence** (2500 coins, 200 black metal, 250 Yggdrasil wood, 20 mechanical springs): ballistas in the town and up to 20 m around it do not shoot at players, settlers and tame animals.
- **Reinforced Doors** (five levels): each level gives wooden doors and gates 200% more health, and those of metal and stone 50% more, everywhere in the world. Gates of camps and ruins do not count.
- **Defensive Measures** (five levels): each level gives everything you built, except doors and gates, 100% more health, everywhere in the world. Costs 200 wood and 200 stone each time, 100 coins more each time (100 to 500),
  and from the second level on 10 bars: bronze, iron, silver and black metal. While the town is protected, monsters only damage buildings outside of it, but spikes also wear out by each monster that they hurt.
- **Portals**: metals and other things that are not allowed through portals. Each upgrade opens one biome for all players of the world, and costs what its boss leaves behind and 25 bars.
  The first one is for copper, tin and bronze and costs the trophy of the Elder and 25 bronze. The next ones are iron, silver, black metal, dvergr things, flametal and gold.

**Reinforced Doors**, **Defensive Measures** and **Portals** count for all towns and players of the world. Everything else belongs to one town.

The rule about bosses can be turned off with F7.

## Thralls

Press E on a thrall and open **Work and home** to give orders, also far from the town:

- **Aggressive**: follows you and attacks every enemy near you. **Defensive**: follows you and fights what you hit and what hits you.
- **Passive**: follows you and does not fight. **Stay**: waits there. **Back to town**: goes home.
- Thralls go through portals and into crypts, and over water in a boat. Following you comes before a fight when you walk away. If you get more than 80 m away, the thrall goes back to town.
- Shift + E on a cart or sled lets a thrall pull it, and again to stop. A thrall who may fight lets go of the cart to fight and fetches it afterwards. A passive one
  keeps the cart and stays away from enemies, behind you. Carts cannot go through portals.
- **Choose boat**: all thralls who follow you sit down in the boat you point at and stay there, also in a fight, until you press **Leave boat**. You are told how many found no seat.
- **Fights with**: close combat, or a bow or crossbow from a tool slot, after the research Bows.
- Each thrall who follows you has an own place behind you.
- The **Thrall Horn** (3 bronze at a forge) gives the same order to all thralls who are with you. Equip it, hold Left Alt (another key can be chosen with F7) and scroll to choose the order, and let go. Near a boat, it also has **Choose boat** and **Leave boat**. Other mods do not see this key while you hold the horn. Attack blows the horn and gives the order again.
- At night, guards and thralls without an enemy hold a torch, if they have one in a tool slot.
- With the same weapon, a thrall does half the damage of a guard.

## Mines and veins

- A mine costs 25 core wood, 25 wood and 10 stone (hammer, Settlers). A mine that was used gives nothing back.
- On plain ground it gives stone. Within 10 m of a vein that was dug free it gives what the vein has, and uses the vein up in about 30 days in the game.
  A vein that is still below the ground gives nothing: dig until a part of the rock can be seen. The copper deposits of the game always count.
  A miner gets about 2.5 times as much ore out of a vein as a player. A better pickaxe breaks more plain stone: black metal of rank 4 more than 7 times as much as antler.
- Press E on a mine to give it a name.
- The picture of a mine on the right side of the large map shows all mines that you have built, with their names. It is off at first.
- New veins lie deep in the ground: copper, tin and iron in the Meadows, Black Forest, Plains and Mistlands, flametal in the Ashlands and gold in the Deep North.
  The wishbone finds them within 50 m, as silver, also counted downwards. About every fifth square of 64 x 64 m has one. Iron veins give iron ore.
  It is quiet about a vein that was dug free, also silver, and leads you to the next one.
  The text on the screen while you hold the mine tells whether there is an exposed vein.
- A mine within 10 m of a giant brain in the Mistlands gives soft tissue, and uses the brain up.
- Copper and tin need any pickaxe, iron a bronze one, silver an iron one, and flametal, gold and brains a black metal one.
- Miners go inside a mine within 100 m of the town for a while, again and again. To one further away they are gone until the evening. The list shows which travel upgrade a mine needs.

## Commands for testing

In the console (F5), after `devcommands`, while you are in a town. Tab completes the names.

- `ryfylki_raid` lists the raids. `ryfylki_raid <raid>` starts one at the town at once, and `ryfylki_raid <raid> 60` after a warning of 60 seconds, with scout and bell. A part of the name is enough. Host only.
- `ryfylki_merchant` lets the merchant come to the town now, also at night. It takes about 20 seconds until they appear outside.
- `ryfylki_reset upgrades` takes away all upgrades: the level of the town, everything in Research, and the portals, doors and buildings of the whole world. Settlers and the area stay.
- `ryfylki_reset items` empties all chests in the town. `ryfylki_reset all` does both. **Nothing brings them back.**

## Build

Copy `RyfylkiSettlers.local.props.example` to `RyfylkiSettlers.local.props` and write your folders in it. Then:

```powershell
dotnet build RyfylkiSettlers.csproj -c Release -o build/mod
dotnet run --project tests/LogicTests.csproj -c Release
.\install.ps1
```

Close Valheim before installing. `src/Logic` has no game code, so it is tested outside the game.
