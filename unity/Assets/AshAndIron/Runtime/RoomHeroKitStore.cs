using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public static class RoomHeroKitStore
    {
        static string Key(int heroId) => "AshAndIron.RoomHeroKit." + heroId;

        public static string ReadCode(string race, int heroPick)
        {
            var hero = RoomHeroKits.HeroFor(race, heroPick);
            return hero == null ? "" : RoomHeroKits.Restore(race, heroPick, PlayerPrefs.GetString(Key(hero.Id), ""));
        }

        // Passing null selects Standard. Invalid edits leave the saved choice intact.
        public static bool TrySave(int heroId, HeroLoadout choice, out string error)
        {
            if (!RoomHeroKits.TryEncode(heroId, choice, out var code, out error)) return false;
            if (code == "") PlayerPrefs.DeleteKey(Key(heroId));
            else PlayerPrefs.SetString(Key(heroId), code);
            PlayerPrefs.Save();
            return true;
        }
    }
}
