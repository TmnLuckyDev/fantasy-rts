# AI-523: campaign save slot, progress record and stars

No screen. API in `Runtime/CampaignStore.cs`.

## Mission save slot

- The slot is the path `MatchSaveStore.Save` already takes, with `.mission` added (`CampaignSave.PathFor(SavePath)`); on the Web it has its own `AshAndIron.Mission.Save.*` keys. So a running mission can use the runtime's existing save, load and recovery code with that path.
- `Save` throws when a mission is written to the skirmish slot or a skirmish to the mission slot, and neither slot loads the other kind.
- `CampaignSave.Read(SavePath)` gives `None`, `Ready`, `Changed` or `Damaged`, the mission id and a line for the menu. `TryLoad` resumes only `Ready`. A damaged current generation falls back to the one before.
- Call `CampaignSave.Clear(SavePath)` before starting a mission (also "start it again") and after it ends.

## Progress (`AshAndIron.Campaign`)

- One entry per won mission, by id: stars, and XP and learned skill ids per hero at its end. Order is `FirstMatchMissions.All`.
- `FirstMatchCampaign.Record(record, match)` after a result, then `Save`. `Next` is the first mission without a star.
- A mission starts its heroes from the nearest earlier won mission, so replays never add up. A weaker replay changes nothing; a replay with more XP raises that mission's end once.
- Carry-over is the one switch `FirstMatchCampaign.CarryHeroes` (open question to the user).
- A missing or damaged record reads as empty (damaged text kept under `AshAndIron.Campaign.corrupt`). A newer record is read and never written over, so an older build then keeps no new progress.

## Stars

1 for the win, 2 with the optional goal done, 3 with the optional goal done within `MissionDef.targetTicks` (0 = no time limit). A mission without an optional goal gives 1.

## Not done

- Learned skills are recorded but not put into the next mission, and missions start without a hero kit (AI-528).
- Nothing calls this yet: menu (AI-524), in-match autosave path.

## Verification

Unity, `quick.sh` with `VerifyOldSaves`, `VerifyMissionCore` and `VerifyCampaignSave`: `ONE_TEST_OK old_saves=1 mission_core=1 campaign_save=1`. The fixture runs the file branch of the store. The Web branch (PlayerPrefs) was run with dotnet stand-ins: save, resume, same hash after 2000 ticks, skirmish untouched. Not tried in a browser; no full fixture run.
