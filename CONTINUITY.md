# Continuity Ledger

## Goal
- Implement server-side CFSquadSystem for runtime squads under _Forge per provided requirements.

## Constraints/Assumptions
- Only read files explicitly listed by user plus required CONTINUITY.md updates; no repo-wide search.
- Squads are created only after invite acceptance; no prototypes.
- Integrate with PrimaryFaction via CFPrimaryFactionSystem/shared faction APIs.
- No RMC extras (radio, overwatch, access, spawn auto-assign, job overrides).
- Invite constraints (range, target state, pending, timeout) and UI permissions per spec.
- Disband on leader death or disconnect; auto-disband if leader alone.
- Sandbox is read-only; writes/builds require escalation.
- Write CFSquadSystem.cs in one pass; run one build; fix only on build errors by reading only error-referenced files.

## Key decisions
- None yet.

## State
- **Done:** Read ledger; captured new user constraints.
- **Now:** Implement Content.Server/_Forge/Squads/CFSquadSystem.cs.
- **Next:** Run single build to verify; fix compile errors if any.

## Open questions
- None.

## Working set
- `Content.Server/_Forge/Squads/CFSquadSystem.cs`
- `CONTINUITY.md`
