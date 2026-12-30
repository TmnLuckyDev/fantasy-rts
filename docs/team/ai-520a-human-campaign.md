# AI-520a: the first campaign, Valorian Crown (Human)

**The Bells of the March.** Eight missions, 4 to 15 minutes each, offline, one hand. Story, names and the ending (truce with Gorak) approved by the user 2026-12-29: "keep it very Warcraft 3 inspired" (AI-534).

## The line we hold

Inspiration is structure, mood, pacing, staging and craft. No names, characters, places, copied plot beats, quotes, music or art from Warcraft III or any other game. Our story is missing villagers and a steward who profits. It must not drift toward a plague, a cursed weapon or a prince who falls. No undead anywhere in this campaign.

## The story

Aldren the Warden guards the Eastmarch, where every village has an iron bell. One night the bell of Millbrook stays silent: the people are gone and orc axes lie in the road. With the scout Nera, whose brother Tam is among the taken, and the old master builder Oda, Aldren goes to war on the orcs, paid for by the helpful Crown Steward Corven. The turn: the orc camp is half empty too. Corven has been taking people from both sides to dig iron in a secret mine, and leaving axes behind so that each side blames the other. Aldren is arrested, Nera gets him out, and he makes an uneasy truce with the orc chief Gorak. Corven falls and the bells ring again, but the last page of his ledger names the buyer of the iron: Gorak's own high chief. That is the Orc campaign.

People: Aldren (hero, steady, slow to doubt an order), Nera (hero, quick, trusts nobody), Oda Fenwick (builder, dry), Tam (Nera's brother), Steward Corven Hale (polite, counts everything), Gorak Ironhand (orc chief, wants his people back). Small voices that give the soldiers their humour: Hob (old Footman, thinks about breakfast and his feet), Jory, Wat (miller's boy), Gammer Oll (fisher), Bess (baker).

## What the craft is (and how we use it)

| Craft of the Warcraft III campaigns | Our use |
|---|---|
| Each mission is a small story: heroes, a few soldiers, a talk on the spot, then a walk | Every mission opens and closes with people talking where they stand |
| Quests appear as you find them; side quests are hidden until you stumble on them | Optional goals are shown only on discovery |
| Off the road there is always something: a guarded thing, a person in trouble, a cache | One or two finds per mission, each with a reward you can see |
| Enemies stand in camps and are beaten one group at a time | Groups stand apart; guards hold their place (AI-529) |
| A new unit or skill arrives when it is useful | Each new thing is handed over next to a use for it |
| Mission types keep changing; heroes carry over under a level limit | No two of a kind in a row; level limit per mission |

## Judgement of the eight missions

| # | Has | Thin (before AI-534) | Fix, now written in |
|---|---|---|---|
| 1 | small party, clear mystery | nobody stands in the world, one side quest, no reward | three finds, two people who join, Nera met at the end |
| 2 | scouting, new ranged troops | three camps alike, watch stone did nothing | three different camps, stone shows them all, Gammer joins |
| 3 | first base | optional was a restriction, nothing off the road, Pikeman unused | two camps with rewards, Pikemen arrive with the Barracks |
| 4 | last stand | no discovery, one long wait | night sortie for a stranded supply wagon, night turns to dawn |
| 5 | the mood turns (strongest) | the turn happened only in end text | ledger found and arrest staged on the ground |
| 6 | rescue and choice | two heroes needed (size L) | Nera as hero, Aldren as an unarmed named prisoner |
| 7 | race | no people, only sheds | a fisher's ferry and a beacon to find |
| 8 | final assault | little payoff for what the player did | earlier friends return; bell hung in the closing talk |

Still thin even so: **no hero items** unless addition 4 is built, **no wild creature camps** (no animal art and no third side), and enemy camps are only ever the other side's soldiers. That is the biggest gap from the model, and filling it is size L. Not proposed.

## Additions beyond the mission core (at most five, best first)

| # | Addition | Size | What it gives | Without it |
|---|---|---|---|---|
| 1 | **Talk scene**: opening and closing talk pauses the match, the camera glides to a named area, two dark bars (top and bottom), portrait and name, one SKIP button ends the whole talk | M | the campaign feel, every mission, start and end | lines pop up over a running match |
| 2 | **Named people**: a placed unit can carry a name: name over its head, own portrait, extra health | S | Oda, Wat, Tam, Bess stand in the world; replaces a second hero | an ordinary unit, named only in dialogue |
| 3 | **Finds you can see**: chest, shrine, cart or cage as a prop with a gold mark; a trigger action changes it (open, lit) and may heal the party | S | off-path discovery reads on a small screen | the reward appears from nowhere |
| 4 | **Keepsakes** (simple hero items): one permanent bonus from the optional find in missions 1, 2, 4, 7. No inventory, drops or selling: four icons on the hero and the end card | M | a reward that lasts; reason to explore and replay | the finds give soldiers and resources only |
| 5 | **Hour of the day**: a soft ground tint per mission (dawn 1, mist 2, night then dawn 4, evening 5). Units and rings are not tinted | S | mood, and the turn in mission 5 | all missions look like noon |

Keepsakes cost: a list in the campaign record, one argument to the mission start, the bonus added where level bonuses are added (and to the hash and save), four icons. Reeve's Buckler +1 armour, Marsh Cloak +30 health, Fenwick's Whetstone +3 damage, Beacon Lamp +2 sight.

Checked and **not** proposed: two heroes on one side (L: cooldown, kit and buttons are per side; a named companion with more health gives nearly the same scene); quest log (already there: AI-525 lists main, optional and done goals on a tap on the goal line); items with an inventory (too many buttons at 320 px).

## What the builders must settle (found while writing this)

1. **Closing lines are never shown today.** AI-525 hides dialogue once the outcome is set, and actions stop at `Win`. Until addition 1: say the end lines, then `Win` in a later trigger with a delay of about 7 s per line. The match also does not pause for opening lines.
2. **Three difficulties for placed groups** have no data form: `MissionDef` has one `place` list. Proposed (S): a lowest difficulty on each placed or spawned unit. Counts below are Easy/Normal/Hard.
3. **Buying the hero back in mission 8.** With hall levels on, today's rule needs a level 3 hall. The user's decision (460 gold, 80 wood in any mission with a base) needs that rule off in missions (S). Missions 3, 4, 5 and 7 have hall levels off and work as they are.
4. Hero skills in missions come with AI-527/528 (in progress). Missions are written for it.

## Rules for the whole campaign

- Two sides, one race each: no allies, third side or neutrals. A unit's look follows its side, so an orc cannot stand on our side or on a Human enemy's side. Where that would be needed, Gorak is a voice with a portrait.
- Heroes: Aldren (Vanguard) and Nera (Pathfinder). **The campaign chooses the hero.** Experience and learned skills carry over, with a **level limit per mission**.
- **A fallen hero loses a mission without a base** (1, 2, 6). In a mission with a base (3, 4, 5, 7, 8) the hero can be bought back at the hall for 460 gold and 80 wood.
- Stars: win; all optional goals; both within the target time.
- Workers start idle. Enemy bases start hidden. No attack warnings, and no line or goal tells the player what to build or press. A clock is shown only for the player's own goal.
- Lines: one speaker, at most 60 characters (two rows at 320 px).
- Guard groups stand at least 10 cells apart so they can be taken one by one. No difficulty gets an economy bonus.

## Mission table

| # | Title | Type | Hero | New | Map | Min |
|---|---|---|---|---|---|---|
| 1 | The Silent Bell | small party | Aldren | move, attack, Footman, War Cry, Shoulder Charge | Millbrook Road (built) | 4-5 |
| 2 | Eyes in the Reeds | scouting party | Nera | fog, Scout, Archer, Arrow Storm, Pinning Shot | Reedmarsh (AI-532) | 5-7 |
| 3 | Smoke at Ashford | first base | Aldren | Town Hall, Peasant, Farm, Barracks, Pikeman | Ashford Crossing | 8-10 |
| 4 | The Long Night | hold 10 minutes | Aldren | Range, Archer training, Guard Tower, Wall | Twinmere Basin | 11 |
| 5 | The Empty Camp | destroy a base (turn) | Aldren | Blacksmith, Stables, Knight, Crossbowman, Settlement | Pinewatch Vale | 12-14 |
| 6 | Under the Hill | rescue, escort, choice | Nera | Caltrop Line, Quickdraw, Marked Quarry | new: Hale's Delve | 7-9 |
| 7 | The Iron Ships | race against a clock | Aldren | Harbor, Transport, Warship, Siege Engine | new: Gull Narrows | 12 |
| 8 | Ring the Bells | final assault | Aldren | Town Hall levels, all open | Ironbreak Pass | 13-15 |

Notation below: `T` is a trigger (fires once, in list order), `->` its actions, `E/N/H` counts per difficulty. Cells are x,y from the lower left. Times are first estimates until a scripted run and a human play.

---

## Mission 1: The Silent Bell

`c1-01` on Millbrook Road (`c1-millbrook`, 80 × 48). Dawn. Aldren starts at level 1 and reaches level 2 at the ford, where Shoulder Charge becomes available to learn. The party starts with four Footmen, including Hob, and Oda by the cart. The three-star time is 6:00.

**The road.** Clear the old standing stone and enter the village. Hitting the first group draws the raiders out from behind the southern houses. At the bell tower, Aldren finds the cut rope and reveals the villagers’ pen. Kill its guards and enter the pen to free two villagers. Two Footmen join, the party heals in the village and pen, and a returning patrol of two Grunts heads to the pen seven seconds later.

**The camp.** Pass the valley drovers and the lookout. At the crossing, two looters on Easy and three on Normal or Hard rush the west bank. Clearing them heals the party there. Meet the rearguard beyond the ford, clear the camp’s outer fires, and defeat Rukk Sackback in the hollow. With the pen freed and both camp groups defeated, the trail opens and Nera joins at (76, 42). The closing talk reveals the new iron on Rukk’s axe and Nera’s connection to the bell. Aldren’s death ends the mission in defeat.

**The finds.**

| Find | Where | What happens |
|---|---|---|
| The reeve’s chest | Across the north bridge | Discovery reveals the optional goal “Save the reeve's chest”. Clearing the cart guards opens the chest, heals the party in the area and brings Jory out as a Footman. |
| Wat | At the mill south of the road | Clearing the mill guards heals the party in the area and frees Wat, who joins as a Footman. |
| The spring | Off the road behind the lookout | Reaching the spring heals the party and brings its guard into the clearing. Defeating the guard heals the party there again. |

**Main goals, in order of discovery.** “Reach the bell tower”, “Free the villagers”, and “Rout the raiders' camp”. The camp goal can also appear on entering the camp early.

**Opening talk**

- **Oda** — “Millbrook's bell never rang this morning.”
- **Aldren** — “Then somebody stopped it.”
- **Hob** — “Before breakfast, too. Wicked folk.”
- **Oda** — “Go gently, Warden. I'll mind the cart.”

**Lines along the way**

- **Hob** — “Orcs sat on the old stone. No manners.”
- **Aldren** — “Raiders this far west? In daylight?”
- **Hob** — “That's the reeve's cart. It has visitors.”
- **Jory** — “I hid under it. Tactically.”
- **Wat** — “Don't hit me! I only grind the flour!”
- **Wat** — “I've a spear now. Which end goes first?”
- **Aldren** — “Cold hearths. Every door left open.”
- **Aldren** — “The rope is cut. Someone wanted quiet.”
- **Villager** — “Up here! In the pen! Is that the Warden?”
- **Villager** — “The others went up the valley. Toward the reeds.”
- **Hob** — “Uphill. With orcs it is always uphill.”
- **Aldren** — “Pots and spoons. They loot like movers.”
- **Hob** — “Their supper's on. Smells better than ours.”
- **Rukk** — “More porters! Good. Sacks don't carry themselves.”
- **Hob** — “Cold water. Even my feet are grateful.”

Hob’s roadside lines are suppressed after he falls. The pen call is skipped if the villagers are already free. The first cart and mill lines are skipped after their guards have been cleared. Hob’s first line at the standing stone and his supper line are skipped after their respective encounters.

**Closing talk**

- **Aldren** — “Look at this axe. Not one notch in it.”
- **Nera** — “New iron. Odd thing for a raider to carry.”
- **Aldren** — “And who might you be?”
- **Nera** — “Nera. My brother rang that bell.”
- **Aldren** — “Then we follow them. Together.”

## Mission 2: Eyes in the Reeds

`c1-02`, map `c1-reedmarsh` (AI-532; the mission asks it for the places named here). No computer. Nera level 1, limit 2. Skills: `pinning-shot`, `spotters-flare`. Target 7:00. Morning mist.

**Play.** Three camps in any order among pools and reeds, each with its own shape. A dry back path lets the Scout walk past the guards. An old watch stone on an island shows all three camps. A fisher's hut hides a friend.

**Party** at `start`: Nera, 1 Scout, Archers 5/4/4, 2 Footmen (Hob is one).

**Enemy.**

| Tag | Where | Shape | Units E/N/H |
|---|---|---|---|
| racks | camp_nw | fish racks, open ground | Grunt 2/3/4 |
| road | camp_mid | sunken road, narrow | Grunt 1/2/3 + Spearman 1/2/2 |
| fire | camp_east | chief's fire on a rise | Grunt 2/3/4 + Spearman 1/2/2 + Cleaver 0/1/1 |
| walker | causeway, Patrol | walks between two pools | Grunt 1/2/2 |
| hut | hut | two orcs at the fisher's door | Grunt 1/2/3 |
| ambush | ford, spawned by T6 | waits behind reeds | Grunt 0/2/4 |

**Goals.** 0 "Search the fish racks". 1 "Search the sunken road". 2 "Search the chief's fire". 3 optional "Climb to the watch stone".

**Opening talk** (camera: start)
- Nera: "My brother rang the bell at Millbrook."
- Hob: "And now I'm wading to his bell. Lovely."
- Nera: "I hid in these reeds as a child."
- Hob: "Did you ever find the way out?"

**Triggers**
```
T0  Time 0              -> Show 0,1,2. Opening talk.
T1  Reach camp_mid,hero -> Nera: "They're prodding the mud. They lost something."
                           Hob: "Keys, I'd say. Happens to us all."
T2  Dead racks          -> Done 0. Nera: "That one kept calling 'Brakka'. Who is that?"
T3  Dead road           -> Done 1. Nera: "A child's shoe. An orc child's."
T4  Reach hut,hero      -> Oll: "Two louts on my step, and me out of eels."
T5  Dead hut            -> Spawn Archer "Gammer Oll" at hut.
                           Oll: "Forty years I shot eels. Men are bigger."
T6  Reach ford,hero     -> Spawn ambush, Attack ford. Hob: "Reeds with legs! I knew it!"
T7  Reach watch,hero    -> Show 3, Done 3. Reveal camp_nw, camp_mid, camp_east.
                           Nera: "The old watch stone. Tam loved it up here."
                           Hob: "You can see their washing from here."
T8  Dead fire           -> Done 2.
T9  After T2, Dead road -> (both done, nothing to show)
T10 After T9, Dead fire -> Closing talk, wherever the last camp fell.
T11 After T10, 35 s     -> Win.
```
T9 and T10 chain the three camps so that any order works: each waits for a state, not a moment.

**Closing talk** (camera: the hero)
- Nera: "Tam's bell clapper. He tied that red cord."
- Hob: "Then he's alive, miss. Or he was."
- Nera: "They weren't guarding anyone. They searched."
- Hob: "Orcs, missing folk? Who'd take an orc?"
- Nera: "The Warden needs to hear this."

**Loss.** Nera falls.

## Mission 3: Smoke at Ashford

`c1-03`, map `ashford-original` (88x40, unchanged). No computer player; raids are spawned. Aldren limit 3. Skills: `shoulder-charge`, `rallying-horn`. **With a base: the hero may be bought back** (`heroMayReturn`, hall levels off). Bank 250 gold, 150 wood, 60 stone. Allowed: Town Hall, Farm, Barracks; Peasant, Footman, Pikeman, Aldren; no research. Target 10:00.

**Play.** Make Ashford hold, take back two things on the home bank, then cross the river and burn out the raiders' hall.

**Party.** Town Hall 6,11 (tag `home`). Aldren 10,12. Peasants 7,9 / 8,9 and Oda (named Peasant) 9,9. Footmen 11,11 / 11,13.

**Enemy (Hold).**

| Tag | Where | Units E/N/H |
|---|---|---|
| cart | 37,34 | Grunt 2/3/4 |
| toll | 36,5 | Grunt 1/2/2 + Spearman 0/1/2 |
| gate | 66,28 | Grunt 1/2/3 + Spearman 1/1/2 |
| pens | 74,24 | Grunt 2/3/4 |
| guard | 79,27 | Grunt 2/3/3 + Cleaver 0/1/2 |
| hall | 81,28 | Great Hall (does not shoot) |

**Raids** (spawned at 62,30, Attack area `home` 2,7,12,10): Grunts 2/3/4 at 4:00, 6:00, 8:00, 10:00, 12:00, 14:00. Hard starts at 3:00. No line announces them. (The earlier Hard start needs builder item 2.)

**Areas:** cart 33,31,9,8; toll 31,2,10,7; gatewatch 60,24,10,9.

**Goals.** 0 "Burn the raiders' hall". 1 optional "Bring in Bess's cart". 2 optional "Reopen the toll shed".

**Opening talk** (camera: home)
- Oda: "Ashford has one hall and a lot of smoke."
- Aldren: "Then we give it more than that."
- Corven: "Good day. I bring gold from the Crown."
- Corven: "Spend it well. I shall be counting."
- Hob: "He counted my buttons. I'm one short."

**Triggers**
```
T0  Dead home            -> Lose.
T1  Time 0               -> Show 0. Opening talk.
T2  Stands Farm          -> Hob: "A roof! Bagsy the dry side."
T3  Stands Barracks      -> Spawn 2 Pikemen 12,15.
                            Hob: "Ashford's old guard. Older than the pikes."
                            Pikeman: "We heard you had a roof."
T4  Reach cart,hero      -> Show 1. Bess: "Off my cart! Oh. It's you, Warden."
T5  Dead cart            -> Done 1. Give 120 gold. Spawn Peasant "Bess" 37,34.
                            Bess: "Bread for the hall. Not for thieves."
T6  Reach toll,hero      -> Show 2. Hob: "Toll shed. I still owe them a penny."
T7  Dead toll            -> Done 2. Give 120 stone.
                            Oda: "Good dressed stone. I'll have that."
T8  Reach gatewatch,hero -> Aldren: "They pitched to stay. Why here?"
T9  Time 7:00            -> Corven: "How many men left, Warden? For my book."
T10-15 Time (raids)      -> Spawn raid.
T16 Dead hall            -> Done 0. Closing talk.
T17 After T16, 30 s      -> Win.
```

**Closing talk** (camera: the hall)
- Corven: "Splendid. The Crown will want more of this."
- Aldren: "They had time to run, Oda. They stayed."
- Oda: "Folk stay put when they're looking."
- Aldren: "Looking for what?"

**Loss.** Town Hall destroyed.

---

## Missions 4 to 8

All lines below are openings, turns and endings; the in-between barks are written with each mission card. Missions with a base: hero can be bought back, loss is the Town Hall (or the stated goal).

### 4. The Long Night
**Story.** Gorak comes for his answer: "Give them back." Aldren takes it as a threat. Oda walls the crossing between the two lakes; hold until the Crown's riders arrive at dawn.
**Party.** Aldren (limit 3), Town Hall, 4 Peasants, Barracks, Farm, 4 Footmen, 2 Pikemen; 300/250/250. Bess and Wat stand with him as named people.
**New, used at once.** Range with 2 Archers standing on the wall line; Guard Tower; Wall; repair; Brace.
**Goals.** Main: the Town Hall stands for 10 minutes. Optional, appears at 3:00: "Bring in the stranded wagon", a sortie beyond the wall to a guarded wagon that gives 200 stone (Fenwick's Whetstone, add. 4).
**Enemy.** Waves from two sides: 5/7/8, Hard both sides at once from wave 4 and one Siege Engine. Night tint that lifts to dawn at 9:00.
**Lines.** Oda: "Stone holds what men cannot." / Gorak: "Where are our people, Warden?" / Nera: "He's asking about HIS people. Listen."
**End.** Aldren: "Dawn. And no riders." / Oda: "Corven keeps a tidy diary. Odd, that." / Aldren: "Then we go to Gorak. Today."
**Map.** Twinmere Basin, part of it, start moved to the middle crossing.

### 5. The Empty Camp (the turn)
**Story.** Aldren marches to end the war and finds old orcs, cold beds and a locked chest.
**Party.** Aldren (limit 4), Town Hall, 5 Peasants, Barracks, Range, Farm, 6 soldiers; 400/300/200. New: Blacksmith, Stables, Knight, Crossbowman, Settlement; Banner Plant. Two Knights arrive as "the Steward's gift" when the Stables stand.
**Goals.** Main: destroy the Great Hall. Then, staged: "Open the chest" (hero reaches it). Optional: "Spare the orc workers". Optional find: a shrine at the second mine that heals the party.
**Enemy.** The Orc computer player (AI-529) in two guarded outposts and the base.
**The turn, on the ground.** When the hall falls, the chest appears. Aldren reads, the colour goes to evening, and four Knights in our own colours walk up from behind: the player's own side has come for him. They surround him, and the screen holds still.
**Lines.** Corven: "End it, Warden. The Crown is patient, not slow." / Nera: "These beds are cold. Weeks cold." / Aldren: "Names. Weights. A price for hands." / Aldren: "This is Corven's writing. All of it." / Corven: "Treason, Warden. Your sword, please." / Hob: "Sir? Do we... sir?" / Aldren: "Put it down, Hob. All of you."
**Win / loss.** After the arrest talk / Town Hall lost.
**Map.** Pinewatch Vale, unchanged.

### 6. Under the Hill
**Story.** Nera follows the prison cart to a mine on no map.
**Party.** Nera (limit 4), 1 Scout, 3 Archers, 2 Crossbowmen. New: Caltrop Line, Quickdraw, Marked Quarry. No base: **Nera falling loses the mission.**
**Aldren without a second hero.** Behind the first cell door stands Aldren, a named Footman with extra health and no sword; he is lost if he falls. Hob is in the next cell. Tam, a named Peasant, waits at the rock face.
**Goals.** Main: free Aldren, then bring the villagers (8 Peasants) to the back tunnel; lost at the 5th/3rd/2nd villager. Optional, the choice: "Open the orc cages" at the bottom; a guard captain's group appears and the way out gets harder. A side find: the steward's strong room (guarded, gives the villagers two armed Footmen).
**Enemy.** Corven's Human guards in standing groups; two or three chase groups after the rescue.
**Lines.** Nera: "He's down there. So is Tam." / Aldren: "You broke the law to get me out." / Nera: "Your law. I never liked it." / Tam: "Nera? I knew you'd hear the bell." / Gorak (voice, caged): "Open it, and I will remember."
**End.** Gorak: "We are not friends, Warden." / Aldren: "No. But we want the same man." / Tam: "The ore goes to sea tonight. Folk with it."
**Map.** New, 64x64: a round pit with a spiral path down, cells west, rock face south, cages at the bottom, back tunnel south-west.

### 7. The Iron Ships
**Story.** Corven ships iron and the last captives across the Gull Narrows.
**Party.** Aldren (limit 5), shore camp: Town Hall, 5 Peasants, Barracks, Range, Stables, 2 Farms, 8 soldiers; 500/500/300. New: Harbor, Transport, Warship, Siege Engine; Last Stand. A fisher's old Transport lies ready, so the sea is used in the first minute once found.
**Goals.** Main: destroy the three ore sheds in 15/12/10 minutes (the only clock). Optional: "Light the old beacon" on the island: shows the far shore (Beacon Lamp, add. 4). Find: Gammer Oll, from mission 2, rows out with two Archers.
**Enemy.** Dock towers, 2 Warships (Hard 3, Easy none), a garrison. The sheds are enemy Farms. Nothing trains.
**Lines.** Oda: "No ship, no people. Where's my saw?" / Corven: "You cannot sink a ledger, Warden." / Hob: "I'm not a sea man. I'm barely a land man."
**End.** Aldren: "Every hold is open." / Tam: "Corven ran for the pass. With the book." / Oda: "Then we ring him out of it."
**Map.** New, 96x56: home coast west, a sea about 22 cells wide, beacon island in the middle, two landings east (far and open, or short and guarded).

### 8. Ring the Bells
**Story.** Corven sits in the old toll fort in Ironbreak Pass.
**Party.** Aldren (limit 5), Town Hall level 1, 5 Peasants, 6 soldiers; 500/350/200. Nera stands with him as a named Archer with extra health. Old friends (Wat, Bess, Oll, Tam) arrive as named people when the hall reaches level 2.
**New.** Town Hall levels; the full Human set is open.
**Goals.** Main: destroy Corven's Town Hall. Optional: keep Oda's bell tower standing. Find: a shrine camp off the north path, guarded, that reveals the side gate early.
**Enemy.** The Human computer player, defensive, walls already built; one thinly guarded gap, shown at 6:00 by Gorak's line. Hard adds a second wall line.
**Lines.** Oda: "His walls. Our bells." / Corven: "I count your dead, Warden. Do you?" / Gorak: "There is a side gate. I watched him build it."
**End** (camera: the bell tower). Oda: "Millbrook's bell. New rope." / Tam: "May I?" The bell sound plays. / Gorak: "The buyer of the iron is my own high chief." / Aldren: "Go home, Gorak. You won't go unarmed."
**Map.** Ironbreak Pass, fort walls across the eastern approach.

---

## Speaker portraits (style brief)

Painted busts, three-quarter view, light from upper left, chunky head and shoulders, one strong shape each that reads at 44 px; original faces and dress, no likeness of any game's character.

1. **Aldren:** broad, forties, short greying beard, plain steel pauldron, cobalt collar; steady, brows level. Prison variant (6): no armour, bruised cheek.
2. **Nera:** young woman, lean, weathered hood pushed back, cropped dark hair, bow tip over shoulder; narrowed eyes, half a frown.
3. **Oda:** old builder, round, bald with white side whiskers, leather apron, mason's chisel behind ear; dry squint.
4. **Corven:** thin, neat, ink-stained cuffs, small round spectacles, fur-trimmed dark coat, quill; a polite smile that stops at the mouth.
5. **Gorak:** old orc chief, heavy jaw, one capped tusk, iron band on forearm raised into frame, undyed fur; tired, proud, not snarling.
6. **Hob:** stout Footman, dented flat helm tipped back, red nose, crumb in moustache; put-upon.
7. **Tam:** boy of sixteen, Nera's dark hair, rope-burned collar, red cord at the wrist; hopeful.
8. **Townsfolk** (Wat, Jory, Bess, Oll, Villager): one shared style, told apart by hat or tool (flour cap, pot helm, kerchief, eel hat).
9. **Expressions:** one per person; only Aldren (steady, shaken for mission 5) and Corven (smile, cold) get two.
10. Plain dark backing with a team-colour rim; name stays as text. Until painted, today's unit portrait or first letter is used (AI-525).

## Build order

1. Mission 1 with what the core has, plus the three core items above that block it (end lines, difficulty counts).
2. Addition 1 (talk scene), then 2 and 3; play mission 1 on a phone.
3. Missions 2 and 3; then 4 to 8. Additions 4 and 5 after mission 3 has been played.

## Sources (read 2026-12-29)

- [Warcraft III: Reign of Chaos, Wikipedia](https://en.wikipedia.org/wiki/Warcraft_III:_Reign_of_Chaos): campaign pattern, hero carry-over, optional quests found along the way, reception.
- [Campaign overview](https://warcraft.wiki.gg/wiki/Warcraft_III_campaigns) and [Prologue](https://warcraft.wiki.gg/wiki/Exodus_of_the_Horde): prologue as tutorial, chapter order.
- [First Human chapter](https://warcraft.wiki.gg/wiki/The_Defense_of_Strahnbrad_(WC3_Human)): one main and two optional quests, a person in a cage, a side bandit, item and tome rewards, small creature camps.
- [Human chapter list](https://warcraft.wiki.gg/wiki/The_Scourge_of_Lordaeron): mission types across the campaign.
- Player opinions (anecdotal): [campaign impressions](https://us.forums.blizzard.com/en/warcraft3/t/warcraft-3-campaign-impressions/7568), [bad missions thread](https://us.forums.blizzard.com/en/warcraft3/t/updating-bad-campaign-missions/502): praised variety, persistent heroes, strong story; disliked dragging, escorts that walk into fights, unwanted time limits.
- Not verified online: what players remember about staging, soldier humour and pacing is the expert's own knowledge of the game.

## Checkpoint

- Assignment AI-534 (follows AI-520a). Status: done, not yet reviewed by the coordinator or played. Changed files: this file and `ai-520a-human-campaign.da.md`. No code, no build, no test run; cells were checked against the map text only, times and counts are estimates.
- Open: the four builder items above; which of additions 1 to 5 the user wants.
- Next action: the coordinator settles core items 1 and 2 and cuts the card for mission 1 from "Mission 1" above.
