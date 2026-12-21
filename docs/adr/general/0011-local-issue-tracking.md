# 0011. Track issues in Markdown

Accepted 2026-12-21

## Context

Issues need to link to requirements and designs and stay in version control with them.

## Decision

Store numbered issues in `docs/issues/`. Use a root `package.json` to run the
standalone Node viewer in `tools/issues-viewer/`. This developer tool lives two
levels below the repository root so it can resolve the checkout from its own path.

## Consequences

The viewer reads local files and binds to loopback. It needs no package installation,
application server or deployment step. Contributors update issues by editing Markdown.
The Angular workspace keeps its own package scripts in `src/frontend/`.
