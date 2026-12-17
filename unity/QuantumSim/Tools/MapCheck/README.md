# Generate and verify terrain data

Use .NET SDK 5.0. From the repository root:

```powershell
dotnet run -c Release --project unity/QuantumSim/Tools/MapCheck -- --generate unity/QuantumSim/Assets/QuantumSim/Data/MapTables.g.cs
dotnet run -c Release --project unity/QuantumSim/Tools/MapCheck -- --check unity/QuantumSim/Assets/QuantumSim/Data/MapTables.g.cs
```

The generator reads the five file maps through the oracle parser and reads First Land's geometry, seat starts and deposits from its live rules. For First Land, its open and blocked cells are encoded as grass and rock, with the six deposit cells encoded by resource. File maps retain all eight tile classes, original names, their ordered deposits and resource settings, and their source checksums. Every map has a content checksum over its decoded terrain and metadata.

`MapTables.Get(id)` returns immutable terrain. The headless gate compiles the generated data and checks every cell, passability, bases, deposits, sources and checksums against the oracle. It also loads a 128 Ã— 128 terrain with a water channel, bridge and mine. Integrate both files under `Tools/Data` into `Assets/QuantumSim/Data` during the coordinator merge.
