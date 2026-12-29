# AI-518 — One hero at a time, also at sea

In progress. Owner is the AI-518 coder. Base is local int/batch6 at 587a95e3.

The hero_at_sea fixture links against the offline simulation and uses JSON field serialization under .NET 5 on Windows. The baseline fails because both the embarked and reloaded hero allow a second purchase. Cargo cleanup, buying back, and the queued-hero guard pass. The Unity entry uses MatchSaveStore. The coordinator owns the Unity gate.

Next action: fix hero ownership and cooldown lifetime in both simulations, keeping embarked units out of battlefield queries.
