using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public sealed class CampaignChapter
    {
        public readonly MissionDef Definition;
        public readonly string Name;
        public readonly uint GroundTint;
        public readonly Func<MatchState, uint> SceneTint;
        public readonly string[][] Lost;
        public string Id => Definition.id;

        public CampaignChapter(MissionDef definition, string name, uint groundTint = 0,
            Func<MatchState, uint> sceneTint = null, string[][] lost = null)
        {
            Definition = definition;
            Name = name;
            GroundTint = groundTint;
            SceneTint = sceneTint;
            Lost = lost ?? Array.Empty<string[]>();
        }
    }

    public sealed class CampaignDef
    {
        public readonly string Id, Title, Subtitle, Race, MapPrefix;
        public readonly IReadOnlyList<CampaignChapter> Chapters;
        public readonly IReadOnlyList<MissionDef> Missions;
        public readonly IReadOnlyList<CampaignKeepsake> Keepsakes;
        // Hero entries also provide the speaking names used for portraits. The selected hero's standard
        // kit is in FirstMatchKits, with any chapter-specific limits and defaults in its MissionDef.
        public readonly IReadOnlyList<(string Speaker, string Kind)> Heroes;
        public readonly IReadOnlyList<(string Source, int Goal, string Target, CampaignChoice Choice)> Choices;
        public readonly (string Source, int Goal, string Target, string[] Opened, string[] Closed) Memory;

        public CampaignDef(string id, string title, string subtitle, string race, string mapPrefix,
            CampaignChapter[] chapters, CampaignKeepsake[] keepsakes = null, (string, string)[] heroes = null,
            (string, int, string, CampaignChoice)[] choices = null,
            (string, int, string, string[], string[]) memory = default)
        {
            Id = id;
            Title = title;
            Subtitle = subtitle;
            Race = race;
            MapPrefix = mapPrefix;
            Chapters = Array.AsReadOnly(chapters);
            Missions = Array.AsReadOnly(Array.ConvertAll(chapters, chapter => chapter.Definition));
            Keepsakes = Array.AsReadOnly(keepsakes ?? Array.Empty<CampaignKeepsake>());
            Heroes = Array.AsReadOnly(heroes ?? Array.Empty<(string, string)>());
            Choices = Array.AsReadOnly(choices ?? Array.Empty<(string, int, string, CampaignChoice)>());
            Memory = memory;
        }

        public int IndexOf(string missionId)
        {
            for (int i = 0; i < Missions.Count; i++)
                if (Missions[i].id == missionId) return i;
            return -1;
        }

        public CampaignChapter Chapter(string missionId)
        {
            int index = IndexOf(missionId);
            return index < 0 ? null : Chapters[index];
        }
    }

    public static class FirstMatchCampaigns
    {
        const uint Morning = 0xedc37014, Noon = 0xd4d7b507, Evening = 0xc5675721, Night = 0x3c5ba120, Underground = 0x815e8922;
        public const string HumanId = "human";

        // det-ok: Fixed campaign data and order, shared with the headless simulation.
        public static readonly CampaignDef Human = new CampaignDef(HumanId, "The Bells of the March", "Valorian Crown campaign",
            MatchSetup.Human, "c1-", new[]
            {
                new CampaignChapter(Mission01.Def, "The Silent Bell", Morning,
                    lost: new[] { new[] { "Oda", "Fall back, Warden. We try again." } }),
                new CampaignChapter(Mission02.Def, "Eyes in the Reeds", Morning),
                new CampaignChapter(Mission03.Def, "Smoke at Ashford", Noon),
                new CampaignChapter(Mission04.Def, "The Long Night", Night, s => s.tick >= Mission04.DawnTick ? Morning : Night),
                new CampaignChapter(Mission05.Def, "The Empty Camp", Noon, s => Mission05.ArrestUnderway(s) ? Evening : Noon),
                new CampaignChapter(Mission06.Def, "Under the Hill", Underground),
                new CampaignChapter(Mission07.Def, "The Iron Ships", Evening),
                new CampaignChapter(Mission08.Def, "Ring the Bells", Evening),
            },
            new[]
            {
                new CampaignKeepsake(1, Mission01.Def.id, Mission01.ReeveChestGoal, "Reeve's Buckler",
                    "A dented shield from the reeve's chest.", "+1 armour", "shield", armour: 1),
                new CampaignKeepsake(2, Mission02.Def.id, Mission02.WatchStoneGoal, "Marsh Cloak",
                    "A thick cloak for the wet road.", "+30 health", "heal", health: 30),
                new CampaignKeepsake(4, Mission04.Def.id, Mission04.StrandedWagonGoal, "Fenwick's Whetstone",
                    "A pocket stone from Oda's tool roll.", "+3 attack damage", "attack", damage: 3),
                new CampaignKeepsake(8, Mission07.Def.id, Mission07.BeaconGoalIndex, "Beacon Lamp",
                    "A lamp kept burning at the crossing.", "+2 sight cells", "explore", sight: 2),
            },
            new[] { ("Aldren", FirstMatchRaces.AldrenTheWarden), ("Nera", FirstMatchRaces.NeraThePathfinder), ("Gorak", FirstMatchRaces.GorakIronhand) },
            new[]
            {
                (Mission05.Def.id, Mission05.SpareWorkersGoalIndex, Mission08.Def.id, CampaignChoice.SparedWorkers),
                (Mission07.Def.id, Mission07.BeaconGoalIndex, Mission08.Def.id, CampaignChoice.LitBeacon),
            },
            (Mission06.Id, Mission06.OrcCagesGoal, Mission07.Def.id,
                new[] { "Gorak", "I remember who opened the cage." },
                new[] { "Aldren", "The orcs' cage is still locked in my head." }));

        // det-ok: Read-only shipped campaign list.
        public static readonly IReadOnlyList<CampaignDef> Shipped = Array.AsReadOnly(new[] { Human });
        // det-ok: Fixtures can append a campaign for the duration of a test. Null in the game.
        public static CampaignDef FixtureCampaign;

        public static IEnumerable<CampaignDef> All()
        {
            foreach (var campaign in Shipped) yield return campaign;
            if (FixtureCampaign != null) yield return FixtureCampaign;
        }

        public static CampaignDef Get(string id)
        {
            foreach (var campaign in All())
                if (campaign.Id == id) return campaign;
            return null;
        }

        // det-ok: Fixed mission-id lookup. Simulation only reads by key.
        static readonly Dictionary<string, (CampaignDef Campaign, CampaignChapter Chapter)> ChaptersById = IndexChapters();

        static Dictionary<string, (CampaignDef, CampaignChapter)> IndexChapters()
        {
            var index = new Dictionary<string, (CampaignDef, CampaignChapter)>(StringComparer.Ordinal);
            foreach (var campaign in Shipped)
                foreach (var chapter in campaign.Chapters)
                    index.Add(chapter.Id, (campaign, chapter));
            return index;
        }

        public static CampaignDef ForMission(string missionId) => FindChapter(missionId, out var campaign) == null ? null : campaign;

        public static CampaignChapter FindChapter(string missionId, out CampaignDef campaign)
        {
            if (missionId != null && ChaptersById.TryGetValue(missionId, out var found))
            {
                campaign = found.Campaign;
                return found.Chapter;
            }
            var fixture = FixtureCampaign;
            var chapter = fixture?.Chapter(missionId);
            campaign = chapter == null ? null : fixture;
            return chapter;
        }

        public static string PlayerRace(MissionDef mission) => ForMission(mission.id)?.Race ?? mission.race0;
        public static string OpponentRace(MissionDef mission) => mission.race1 == MatchSetup.DefaultOpponent
            ? FirstMatchRaces.Opposite(PlayerRace(mission)) : mission.race1;
    }
}
