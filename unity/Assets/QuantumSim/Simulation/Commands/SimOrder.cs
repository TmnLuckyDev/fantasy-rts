// AI-236 (Q-21): the player order as plain data (the Quantum twin of the oracle's MatchCommand, same kinds in the same order) plus the compact wire form.
// SimOrder is what SimCommands.Apply consumes, whether it came from a DeterministicCommand (human) or from the computer system (AI-247).
namespace Quantum
{
    using System;
    using Photon.Deterministic;

    public static class SimKind
    {
        public const int Issue = 0, IssueGroup = 1, Build = 2, BuildWallLine = 3, QueueBuild = 4, CancelFoundation = 5, Demolish = 6, Dismiss = 7, Train = 8, CancelNewest = 9,
            ScoutTrain = 10, ScoutCancel = 11, UpgradeHall = 12, Research = 13, UpgradeStructure = 14, UpgradeAll = 15, RallySet = 16, RallyClear = 17, HeroCast = 18, AbilityCast = 19,
            BuildQueued = 20, Surrender = 21, LearnSkill = 22, SkillCast = 23, KeepTraining = 24, Count = 25;

        // Same names and order as AshAndIron.Game.Rules.MatchCommandKind, so AI-221 scripts read as they are.
        public static readonly string[] Names =
        {
            "Issue", "IssueGroup", "Build", "BuildWallLine", "QueueBuild", "CancelFoundation", "Demolish", "Dismiss", "Train", "CancelNewest",
            "ScoutTrain", "ScoutCancel", "UpgradeHall", "Research", "UpgradeStructure", "UpgradeAll", "RallySet", "RallyClear", "HeroCast", "AbilityCast", "BuildQueued", "Surrender", "LearnSkill", "SkillCast", "KeepTraining"
        };

        public static int Parse(string name) { for (int i = 0; i < Names.Length; i++) if (Names[i] == name) return i; return -1; }

        // The seven kinds that act for the seat as a whole carry no unit ids.
        public static bool NeedsIds(int kind) => kind != ScoutTrain && kind != ScoutCancel && kind != UpgradeHall && kind != UpgradeAll && kind != Surrender && kind != LearnSkill && kind != KeepTraining;
    }

    public struct SimOrder
    {
        public int Kind, X, Y, X2, Y2, Target;
        public int[] Ids;
        public string Extra;

        public SimOrder(int kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0)
        { Kind = kind; Ids = ids ?? Array.Empty<int>(); X = x; Y = y; X2 = x2; Y2 = y2; Target = target; Extra = extra ?? ""; }
    }

    // One DeterministicCommand class carries every order family (SDK 3.1: several per tick, applied in send order). Wire form: flags byte, kind byte, the present
    // fields as zigzag varints, the extra text (length byte + ASCII) and the ids as runs of consecutive ascending ids (delta from the previous run end, run length - 1).
    // A 1,000-id selection of consecutive ids is therefore a handful of bytes; the worst case (scattered ids) is about 2 bytes per id. Order of ids is preserved.
    public class OrderCommand : DeterministicCommand
    {
        public const int MaxIds = 1200, MaxExtra = 40;
        const int FX = 1, FY = 2, FX2 = 4, FY2 = 8, FTarget = 16, FExtra = 32, FIds = 64;
        public int Kind, X, Y, X2, Y2, Target;
        public int[] Ids = Array.Empty<int>();
        public string Extra = "";
        public bool Bad; // the stream could not be decoded (forged or truncated): Apply rejects it the same way on every client

        public static OrderCommand Of(SimOrder o) => new OrderCommand { Kind = o.Kind, X = o.X, Y = o.Y, X2 = o.X2, Y2 = o.Y2, Target = o.Target, Ids = o.Ids ?? Array.Empty<int>(), Extra = o.Extra ?? "" };
        public SimOrder Order => new SimOrder(Kind, Ids, X, Y, Target, Extra, X2, Y2);

        public override void Serialize(BitStream stream)
        {
            if (stream.Writing) Write(stream);
            else Read(stream);
        }

        bool CanWrite => (uint)Kind <= byte.MaxValue && (Ids == null || Ids.Length <= MaxIds) &&
            (Extra == null || (Extra.Length <= MaxExtra && IsAscii(Extra)));

        static bool IsAscii(string text)
        {
            foreach (char ch in text) if (ch >= 128) return false;
            return true;
        }

        void Write(BitStream stream)
        {
            byte flags = 0, kind = byte.MaxValue;
            if (CanWrite)
            {
                kind = (byte)Kind;
                if (X != 0) flags |= FX; if (Y != 0) flags |= FY; if (X2 != 0) flags |= FX2; if (Y2 != 0) flags |= FY2;
                if (Target != 0) flags |= FTarget;
                if (!string.IsNullOrEmpty(Extra)) flags |= FExtra;
                if (Ids != null && Ids.Length > 0) flags |= FIds;
            }
            stream.Serialize(ref flags); stream.Serialize(ref kind);
            if ((flags & FX) != 0) WriteVar(stream, X);
            if ((flags & FY) != 0) WriteVar(stream, Y);
            if ((flags & FX2) != 0) WriteVar(stream, X2);
            if ((flags & FY2) != 0) WriteVar(stream, Y2);
            if ((flags & FTarget) != 0) WriteVar(stream, Target);
            if ((flags & FExtra) != 0)
            {
                byte len = (byte)Extra.Length; stream.Serialize(ref len);
                foreach (char ch in Extra) { byte b = (byte)ch; stream.Serialize(ref b); }
            }
            if ((flags & FIds) == 0) return;
            WriteVar(stream, Ids.Length);
            int i = 0, prevEnd = 0;
            while (i < Ids.Length)
            {
                int j = i;
                while (j + 1 < Ids.Length && Ids[j] < int.MaxValue && Ids[j + 1] == Ids[j] + 1) j++;
                WriteVar(stream, unchecked(Ids[i] - prevEnd)); WriteVar(stream, j - i);
                prevEnd = unchecked(Ids[j] + 1); i = j + 1;
            }
        }

        void Read(BitStream stream)
        {
            Bad = true;
            Kind = -1; X = Y = X2 = Y2 = Target = 0; Extra = ""; Ids = Array.Empty<int>();
            if (!ReadByte(stream, out byte flags) || !ReadByte(stream, out byte kind) || (flags & 128) != 0) return;
            Kind = kind;
            if (((flags & FX) != 0 && !ReadVar(stream, out X)) ||
                ((flags & FY) != 0 && !ReadVar(stream, out Y)) ||
                ((flags & FX2) != 0 && !ReadVar(stream, out X2)) ||
                ((flags & FY2) != 0 && !ReadVar(stream, out Y2)) ||
                ((flags & FTarget) != 0 && !ReadVar(stream, out Target))) return;
            if ((flags & FExtra) != 0)
            {
                if (!ReadByte(stream, out byte len) || len == 0 || len > MaxExtra || !stream.CanRead(len * 8)) return;
                Span<char> chars = stackalloc char[len];
                for (int i = 0; i < len; i++)
                {
                    if (!ReadByte(stream, out byte b) || b >= 128) return;
                    chars[i] = (char)b;
                }
                Extra = new string(chars);
            }
            if ((flags & FIds) != 0 && !ReadIds(stream, out Ids)) return;
            Bad = false;
        }

        static bool ReadIds(BitStream stream, out int[] ids)
        {
            ids = Array.Empty<int>();
            if (!ReadVar(stream, out int count) || count <= 0 || count > MaxIds) return false;
            var read = new int[count];
            long previousEnd = 0;
            for (int i = 0; i < count;)
            {
                if (!ReadVar(stream, out int delta) || !ReadVar(stream, out int extra) ||
                    extra < 0 || extra >= count - i) return false;
                long start = previousEnd + delta, end = start + extra;
                if (start <= 0 || end > int.MaxValue) return false;
                for (int k = 0; k <= extra; k++) read[i + k] = (int)(start + k);
                previousEnd = end + 1;
                i += extra + 1;
            }
            ids = read;
            return true;
        }

        static bool ReadByte(BitStream stream, out byte value)
        {
            value = 0;
            if (!stream.CanRead(8)) return false;
            stream.Serialize(ref value);
            return true;
        }

        // Zigzag varints accept at most 32 bits and one encoding per value.
        static void WriteVar(BitStream stream, int value)
        {
            uint z = unchecked((uint)((value << 1) ^ (value >> 31)));
            while (z >= 0x80) { byte b = (byte)(z | 0x80); stream.Serialize(ref b); z >>= 7; }
            byte last = (byte)z; stream.Serialize(ref last);
        }

        static bool ReadVar(BitStream stream, out int value)
        {
            value = 0;
            uint z = 0;
            for (int i = 0; i < 5; i++)
            {
                if (!ReadByte(stream, out byte b) || (i == 4 && b > 15)) return false;
                z |= (uint)(b & 0x7f) << (7 * i);
                if ((b & 0x80) != 0) continue;
                if (i > 0 && b == 0) return false;
                value = unchecked((int)(z >> 1) ^ -(int)(z & 1));
                return true;
            }
            return false;
        }

        // Bytes the writer produces for this command (same rules as Serialize), used to split before the session's FailedTooBig limit is hit.
        public int WireBytes()
        {
            if (!CanWrite) return 2; // rejected sentinel
            int n = 2; // flags + kind
            n += VarLen(X) * (X != 0 ? 1 : 0) + VarLen(Y) * (Y != 0 ? 1 : 0) + VarLen(X2) * (X2 != 0 ? 1 : 0) + VarLen(Y2) * (Y2 != 0 ? 1 : 0) + VarLen(Target) * (Target != 0 ? 1 : 0);
            if (!string.IsNullOrEmpty(Extra)) n += 1 + Extra.Length;
            if (Ids != null && Ids.Length > 0)
            {
                n += VarLen(Ids.Length); int i = 0, prevEnd = 0;
                while (i < Ids.Length) { int j = i; while (j + 1 < Ids.Length && Ids[j] < int.MaxValue && Ids[j + 1] == Ids[j] + 1) j++; n += VarLen(Ids[i] - prevEnd) + VarLen(j - i); prevEnd = Ids[j] + 1; i = j + 1; }
            }
            return n;
        }

        static int VarLen(int v) { uint z = unchecked((uint)((v << 1) ^ (v >> 31))); int n = 1; while (z >= 0x80) { z >>= 7; n++; } return n; }
    }
}
