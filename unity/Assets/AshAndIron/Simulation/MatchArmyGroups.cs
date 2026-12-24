using System;
using System.Collections.Generic;

namespace AshAndIron.Game
{
    // AI-434: client selection data. MatchSaveStore writes it beside the simulation state.
    [Serializable]
    public sealed class MatchArmyGroups
    {
        internal const int Count = 4;
        internal const int SaveVersion = 1;

        public int version;
        public List<int> one = new List<int>();
        public List<int> two = new List<int>();
        public List<int> three = new List<int>();
        public List<int> four = new List<int>();

        internal List<int> Members(int number)
        {
            switch (number)
            {
                case 1: return one ?? (one = new List<int>());
                case 2: return two ?? (two = new List<int>());
                case 3: return three ?? (three = new List<int>());
                case 4: return four ?? (four = new List<int>());
                default: return null;
            }
        }
    }
}
