using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AshAndIron.QuantumData
{
    // Tile and resource numbers match the oracle export.
    public enum TerrainTile : byte { Grass, Road, Forest, Water, Rock, Bridge, Mine, Quarry }
    public enum MapResource : byte { Gold, Wood, Stone }

    public readonly struct MapPoint
    {
        public readonly int X, Y;
        public MapPoint(int x, int y) { X = x; Y = y; }
    }

    public readonly struct Deposit
    {
        public readonly MapResource Resource;
        public readonly MapPoint Cell;
        public Deposit(MapResource resource, int x, int y)
        { Resource = resource; Cell = new MapPoint(x, y); }
    }

    public readonly struct ResourceSource
    {
        public readonly MapResource Resource;
        public readonly TerrainTile Tile;
        public readonly int PerHalf, Stock, Workers;
        public ResourceSource(MapResource resource, TerrainTile tile, int perHalf, int stock, int workers)
        { Resource = resource; Tile = tile; PerHalf = perHalf; Stock = stock; Workers = workers; }
    }

    public sealed class TerrainMap
    {
        public const int MaxSide = 512;
        readonly string[] rows;

        public readonly string Id, Name, SourceChecksum, ContentChecksum;
        public readonly int Width, Height;
        public readonly MapPoint Seat0, Seat1;
        public readonly IReadOnlyList<Deposit> Deposits;
        public readonly IReadOnlyList<ResourceSource> Sources;

        public TerrainMap(string id, string name, string sourceChecksum, int width, int height,
            MapPoint seat0, MapPoint seat1, string[] rows, Deposit[] deposits, ResourceSource[] sources)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || sourceChecksum == null)
                throw new ArgumentException("Map identity is missing.");
            if (width < 1 || width > MaxSide || height < 1 || height > MaxSide || rows == null || rows.Length != height)
                throw new ArgumentException("Map dimensions are invalid.");
            foreach (string row in rows)
            {
                if (row == null || row.Length != width) throw new ArgumentException("Map row width is invalid.");
                foreach (char tile in row)
                    if (tile < '0' || tile > '7') throw new ArgumentException("Map tile is invalid.");
            }

            Id = id; Name = name; SourceChecksum = sourceChecksum;
            Width = width; Height = height; Seat0 = seat0; Seat1 = seat1;
            this.rows = (string[])rows.Clone();
            Deposits = Array.AsReadOnly((Deposit[])deposits.Clone());
            Sources = Array.AsReadOnly((ResourceSource[])sources.Clone());
            if (!IsLand(seat0.X, seat0.Y) || !IsLand(seat1.X, seat1.Y) || (seat0.X == seat1.X && seat0.Y == seat1.Y))
                throw new ArgumentException("Map needs two distinct land bases.");
            foreach (var deposit in Deposits)
                if (TileAt(deposit.Cell.X, deposit.Cell.Y) != DepositTile(deposit.Resource))
                    throw new ArgumentException("Deposit does not match the terrain.");
            foreach (var source in Sources)
                if (source.Tile != DepositTile(source.Resource) || source.PerHalf < 0 || source.Stock < -1 || source.Workers < -1)
                    throw new ArgumentException("Map source is invalid.");
            ContentChecksum = Checksum();
        }

        public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

        public TerrainTile TileAt(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException(nameof(x), "Cell is outside the map.");
            return (TerrainTile)(rows[y][x] - '0');
        }

        public bool IsLand(int x, int y)
        {
            if (!InBounds(x, y)) return false;
            var tile = TileAt(x, y);
            return tile == TerrainTile.Grass || tile == TerrainTile.Road || tile == TerrainTile.Bridge;
        }

        public bool IsWater(int x, int y) => InBounds(x, y) && TileAt(x, y) == TerrainTile.Water;

        static TerrainTile DepositTile(MapResource resource) => resource switch
        {
            MapResource.Gold => TerrainTile.Mine,
            MapResource.Wood => TerrainTile.Forest,
            MapResource.Stone => TerrainTile.Quarry,
            _ => throw new ArgumentException("Unknown map resource.")
        };

        // FNV-1a over the canonical, LF-delimited contents. SourceChecksum preserves the original map file checksum.
        string Checksum()
        {
            var text = new StringBuilder().Append(Id).Append('\n').Append(Name).Append('\n');
            text.Append(FormattableString.Invariant($"{Width} {Height} {Seat0.X} {Seat0.Y} {Seat1.X} {Seat1.Y}\n"));
            foreach (string row in rows) text.Append(row).Append('\n');
            foreach (var d in Deposits)
                text.Append(FormattableString.Invariant($"d {(int)d.Resource} {d.Cell.X} {d.Cell.Y}\n"));
            foreach (var s in Sources)
                text.Append(FormattableString.Invariant($"s {(int)s.Resource} {(int)s.Tile} {s.PerHalf} {s.Stock} {s.Workers}\n"));
            uint hash = 0x811c9dc5;
            foreach (byte value in Encoding.UTF8.GetBytes(text.ToString())) hash = unchecked((hash ^ value) * 0x01000193);
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }
    }
}
