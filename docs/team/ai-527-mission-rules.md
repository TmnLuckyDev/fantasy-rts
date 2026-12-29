# AI-528 and AI-527: the hero grows through the campaign, buildings open gradually

No player can reach a mission yet (`FirstMatchMissions.All` is empty).

## Hero (AI-528)

- The mission hero is the first hero placed for the player, else the first one a trigger spawns. It gets a kit from the skills the mission allows (`skills`). War Cry and Iron Will are today's signature and innate.
- Skills learned in an earlier won mission are known again, as far as the hero's level has points. Level floor and limit are as in AI-522.
- More open than slots (3): `defaultKit` (skill keys), else the Standard kit's order. A picked-away skill gives its point back.
- For the start page (AI-524): `FirstMatchMissions.KitChoices(id)` (open skill ids), `Kit(id, picks)` (what will be taken), `FirstMatchCampaign.Start(record, id, picks: ids)`.
- Mission 1: `skills = { "shoulder-charge" }`, `heroLimit = { 2, 0 }`: the point at level 2 learns it.

## Locks (AI-527)

- `buildings`, `units`, `research`: null = all, empty = none. `Open(id)` adds one. `research` also takes `FirstMatchMissions.WallUpgrades`. New: `hallLimit` (0 = none), lifted by `Open(HallId(n))`.
- Refused with "Opens later in the campaign.": build, wall line, train, Scout, keep training on, research, hall upgrade, wall and tower upgrade. Only the player's seat.
- Panels leave closed things out. The build, recruit and research lists show one more: what this mission opens next, else what a later mission has. Buttons on unit and building cards are only removed.
- An opening shows at once, with one line: "New: Archery Range."
- Resume of a building has no own lock: a foundation can only exist for an open building, because openings are never taken back.

## Hero buy-back (user decision 2026-12-29)

- `heroMayReturn = true` for missions with a base (`Check` wants a headquarters for the player): the fallen mission hero is bought at the hall for 460 gold and 80 wood at any hall level, and returns with experience and skills. Without a base the mission is lost. Hall card and recruit list show it; the other hero is never offered. Normal matches keep the level 3 rule.

## Touched shared screen lines

`FirstMatchRuntime.cs`: `OpenSheet` and `DrawSheet` set `FirstMatchSheet.Tiles`; research loop uses `ShownLines`; `DrawBuildSheet` uses `ShownKinds` and keeps "Needs level N" only for open kinds. `FirstMatchRuntime.Recruit.cs`: closed rows in `Rows`, one call at the top of `RecruitInput` for the notice. `FirstMatchCommandCard.cs`: `partial`, `Compute` passes through `MissionTrim` (new file). `FirstMatchRuntime.Losses.cs`: the fallen-hero line. `FirstMatchSheet.cs`: `Tiles`, `ShownKinds`, `ShownLines`, lock texts.

## Verification

- Unity `quick.sh`: determinism lint, mission core, campaign save, recruit, quick wins, hero start, build flow (first commit) and the new `mission_rules=1` over two missions: all passed.
- Normal matches: the same hashes as 6e5ef964 on First Land, Ashford and the practice map over 12000 ticks (`missionlab`, dotnet), after both commits.
- No full fixture run, no pin comparison, no Web build, nothing seen on screen.

## Weak

- The research panel and the unit cards keep their size, so fewer entries leave empty space.
- A skill opened mid-mission takes a free slot only, and a carried point for it is not restored by itself.
- The campaign record keeps only the learned skills of the last mission's kit.
