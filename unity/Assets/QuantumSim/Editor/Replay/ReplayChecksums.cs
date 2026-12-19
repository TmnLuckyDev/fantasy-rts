using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Quantum;

namespace AshAndIron.QuantumSpike.Editor
{
    sealed unsafe class ReplayChecksums
    {
        readonly Frame frame;
        readonly TextWriter output;
        readonly FrameChecksumerBitStream stream = new FrameChecksumerBitStream();
        readonly FrameSerializer serializer;
        readonly List<(string Name, Action Serialize)> components = new List<(string, Action)>();

        public ReplayChecksums(Frame frame, TextWriter output, int ticks)
        {
            this.frame = frame;
            this.output = output;
            serializer = new FrameSerializer(frame, stream);

            // Bind once to each registered component type so new .qtn components need no replay-tool edits.
            var method = typeof(ReplayChecksums).GetMethod(nameof(SerializeComponent), BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var type in ComponentTypeId.Type)
            {
                if (type == null) continue;
                var serialize = (Action)method.MakeGenericMethod(type).CreateDelegate(typeof(Action), this);
                components.Add((type.Name, serialize));
            }
            components.Sort((a, b) => StringComparer.Ordinal.Compare(a.Name, b.Name));
            output.WriteLine("AICHECKSUMS 1\t" + ticks.ToString(CultureInfo.InvariantCulture));
        }

        public void Write(int tick)
        {
            output.Write(FormattableString.Invariant($"{tick}\t{frame.CalculateChecksum():x16}"));
            ResetSerializer();
            _globals_.Serialize(frame.Global, serializer);
            WriteComponent("Globals");

            foreach (var (name, serialize) in components)
            {
                ResetSerializer();
                serialize();
                WriteComponent(name);
            }
            output.WriteLine();
        }

        void ResetSerializer()
        {
            serializer.Reset();
            serializer.Writing = true;
            serializer.Frame = frame;
            stream.Checksum = 0;
        }

        void SerializeComponent<T>() where T : unmanaged, IComponent
        {
            var serialize = ComponentTypeId<T>.Callbacks.Serialize;
            foreach (var (entity, value) in frame.GetComponentIterator<T>())
            {
                stream.WriteInt(entity.Index);
                stream.WriteInt(entity.Version);
                T data = value;
                serialize?.Invoke(&data, serializer);
            }
        }

        void WriteComponent(string name)
            => output.Write(FormattableString.Invariant($"\t{name}={stream.Checksum:x16}"));
    }
}
