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
            bool w = stream.Writing; byte flags = 0, kind = (byte)Kind;
            if (w)
            {
                if (X != 0) flags |= FX; if (Y != 0) flags |= FY; if (X2 != 0) flags |= FX2; if (Y2 != 0) flags |= FY2; if (Target != 0) flags |= FTarget;
                if (!string.IsNullOrEmpty(Extra)) flags |= FExtra; if (Ids != null && Ids.Length > 0) flags |= FIds;
            }
            stream.Serialize(ref flags); stream.Serialize(ref kind);
            if (!w) { Kind = kind; X = Y = X2 = Y2 = Target = 0; Extra = ""; Ids = Array.Empty<int>(); Bad = false; }
            if ((flags & FX) != 0) Var(stream, ref X); if ((flags & FY) != 0) Var(stream, ref Y); if ((flags & FX2) != 0) Var(stream, ref X2);
            if ((flags & FY2) != 0) Var(stream, ref Y2); if ((flags & FTarget) != 0) Var(stream, ref Target);
            if ((flags & FExtra) != 0)
            {
                byte len = w ? (byte)Math.Min(Extra.Length, MaxExtra) : (byte)0; stream.Serialize(ref len);
                if (len > MaxExtra) { Bad = true; return; }
                var chars = new char[len];
                for (int i = 0; i < len; i++) { byte b = w ? (byte)(Extra[i] < 128 ? Extra[i] : '?') : (byte)0; stream.Serialize(ref b); chars[i] = (char)b; }
                if (!w) Extra = new string(chars);
            }
            if ((flags & FIds) != 0) SerializeIds(stream, w);
        }

        void SerializeIds(BitStream stream, bool w)
        {
            int n = w ? Ids.Length : 0; Var(stream, ref n);
            if (n < 0 || n > MaxIds) { Bad = true; Ids = Array.Empty<int>(); return; }
            if (!w) Ids = new int[n];
            int i = 0, prevEnd = 0;
            while (i < n)
            {
                int start = 0, extra = 0;
                if (w) { start = Ids[i] - prevEnd; int j = i; while (j + 1 < n && Ids[j + 1] == Ids[j] + 1) j++; extra = j - i; }
                Var(stream, ref start); Var(stream, ref extra);
                if (!w)
                {
                    if (extra < 0 || i + extra >= n) { Bad = true; Ids = Array.Empty<int>(); return; }
                    for (int k = 0; k <= extra; k++) Ids[i + k] = prevEnd + start + k;
                }
                prevEnd = (w ? Ids[i] : prevEnd + start) + extra + 1; i += extra + 1;
            }
        }

        // zigzag varint over single bytes
        static void Var(BitStream stream, ref int v)
        {
            if (stream.Writing)
            {
                uint z = unchecked((uint)((v << 1) ^ (v >> 31)));
                while (z >= 0x80) { byte b = (byte)(z | 0x80); stream.Serialize(ref b); z >>= 7; }
                byte last = (byte)z; stream.Serialize(ref last);
            }
            else
            {
                uint z = 0; int shift = 0;
                for (int i = 0; i < 5; i++) { byte b = 0; stream.Serialize(ref b); z |= (uint)(b & 0x7f) << shift; if ((b & 0x80) == 0) break; shift += 7; }
                v = unchecked((int)(z >> 1) ^ -(int)(z & 1));
            }
        }

        // Bytes the writer produces for this command (same rules as Serialize), used to split before the session's FailedTooBig limit is hit.
        public int WireBytes()
        {
            int n = 2; // flags + kind
            n += VarLen(X) * (X != 0 ? 1 : 0) + VarLen(Y) * (Y != 0 ? 1 : 0) + VarLen(X2) * (X2 != 0 ? 1 : 0) + VarLen(Y2) * (Y2 != 0 ? 1 : 0) + VarLen(Target) * (Target != 0 ? 1 : 0);
            if (!string.IsNullOrEmpty(Extra)) n += 1 + Math.Min(Extra.Length, MaxExtra);
            if (Ids != null && Ids.Length > 0)
            {
                n += VarLen(Ids.Length); int i = 0, prevEnd = 0;
                while (i < Ids.Length) { int j = i; while (j + 1 < Ids.Length && Ids[j + 1] == Ids[j] + 1) j++; n += VarLen(Ids[i] - prevEnd) + VarLen(j - i); prevEnd = Ids[j] + 1; i = j + 1; }
            }
            return n;
        }

        static int VarLen(int v) { uint z = unchecked((uint)((v << 1) ^ (v >> 31))); int n = 1; while (z >= 0x80) { z >>= 7; n++; } return n; }
    }
}
