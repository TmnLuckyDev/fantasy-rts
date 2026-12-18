# Generate and verify Quantum rules data

The live Unity oracle writes `unity/Assets/AshAndIron/Data/rules-export.json` through `FirstMatchTableExport.Export` or the existing `RunOpeningEconomy` fixture. All values are integers or strings. Boolean knobs are 0 or 1. Computer build orders contain successive (role, x, y) triples. An ability's `ruleId` selects its timed modifier or instant effect. Classic hero casts use the rule IDs under `heroes`.

From the repository root:

```powershell
node unity/QuantumSim/Tools/generate-rule-tables.mjs
node unity/QuantumSim/Tools/generate-rule-tables.mjs --check
dotnet run -c Release --project unity/QuantumSim/Tools/RuleTableCheck -- unity/Assets/AshAndIron/Data/rules-export.json
```

Race, kind and ability rows are keyed by ID. Role order is the order in `RulesTables.Roles`. The P0 check compiles the generated C# and compares every non-map JSON value. Lane X stages generated files under `Tools/Data` for the coordinator to integrate into `unity/Assets/QuantumSim/Data`.
