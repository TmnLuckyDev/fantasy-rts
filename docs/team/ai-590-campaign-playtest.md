# AI-590 Campaign phone playtest

In progress. Owner Codex. Based on origin/main at c4cb2f5a. Unity verification is owned by the coordinator.

1. Lower buttons. The Web card re-hit-tested the current slots on release and required the same button and an in-bounds point. Start Attack near the edge, move four pixels over it, and release, or move the slot between press and release. The old release rejects the tap. Native touch and additional lower controls also used IMGUI hot-control identity across draws. The lower bars now capture the painted button and its original bounds, show press feedback, accept a nearby release and consume it once. Group holds and mixed-unit portraits keep their existing gesture handlers. The fixture replays a redraw, a slipped release, a duplicate release and cancellation.

Next action is to implement SELECT auto-exit after a successful tap or box selection.
