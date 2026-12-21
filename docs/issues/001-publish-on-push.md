# 001 — Publish directly on pushes to main

**Status:** Completed · **Type:** Slice · **Journey:** n/a · **Effort:** 0.5 days

## Goal

Publish and deploy pushes to main without workflow checks.

## Requirements

- [L2-084, L2-086 and L2-087](../specs/L2.md) — deployment, rollback and UAT

## Design

- [Deployment](../detailed-designs/platform/deploy-to-production/README.md)
- [ADR 0015](../adr/platform/0015-publish-on-push.md)

## Definition of done

- [x] 1. Updated deployment requirements
- [x] 2. N/A for journeys because only the release process changes
- [x] 3. N/A for screen composition because no UI changes
- [x] 4. N/A for mocks because no UI changes
- [x] 5. N/A for design system because no UI changes
- [x] 6. Updated deployment design
- [x] 7. Updated and ran deployment architecture tests
- [x] 8. Recorded completion

## Notes

Local Release publishes succeeded for the API, worker and migrator after patching
the two package versions that blocked restore.
