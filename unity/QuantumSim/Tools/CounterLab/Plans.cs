using System.Collections.Generic;
static partial class Lab
{
    const int Limit = 30000; // ticks, 25 minutes at 20 Hz

    static Plan Rush = new Plan { Name = "rush", Workers = 6, Barracks = 2, AttackAt = 10, FloorAt = 3 };
    static Plan Eco = new Plan { Name = "eco", Workers = 15, Barracks = 3, Ranges = 1, AttackAt = 30, FloorAt = 10, WorkersFirst = true };
    static Plan Tower = new Plan { Name = "tower", Workers = 11, Barracks = 2, Ranges = 1, Towers = 3, AttackAt = 24, FloorAt = 8, TowersFirst = true };

    public static Dictionary<string, Plan[]> Families() => new Dictionary<string, Plan[]>
    {
        // the start variations of each opening: attack size, worker count, building count
        { "rush", new[] { Rush, Rush.With(p => { p.AttackAt = 6; p.Workers = 4; p.FloorAt = 1; }), Rush.With(p => { p.AttackAt = 8; p.Workers = 6; p.Raid = true; }), Rush.With(p => { p.Ranges = 1; p.AttackAt = 11; p.Barracks = 1; }) } },
        { "eco", new[] { Eco, Eco.With(p => { p.AttackAt = 24; p.Workers = 13; }), Eco.With(p => { p.AttackAt = 40; p.Workers = 18; }), Eco.With(p => { p.Ranges = 2; p.Barracks = 2; }) } },
        { "tower", new[] { Tower, Tower.With(p => { p.Towers = 2; p.AttackAt = 20; }), Tower.With(p => { p.Towers = 5; p.AttackAt = 28; }), Tower.With(p => { p.Workers = 14; p.AttackAt = 32; }) } },
    };


}

