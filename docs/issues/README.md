# TuTuMuch issues

Run `npm run issues` from the repository root with Node.js installed. Open
[the viewer](http://127.0.0.1:4321/) and stop it with Ctrl+C. To change the port,
run `PORT=5000 npm run issues`. Alternatively, open
[`index.html`](../../tools/issues-viewer/index.html) from disk in a browser that
supports folder selection and choose the repository folder.

## Create an issue

Copy [TEMPLATE.md](TEMPLATE.md) to `NNN-short-slug.md` in this folder. Start at
`001`, increment without gaps and never reuse a number. The viewer ignores
`README.md` and `TEMPLATE.md`. Edit the Markdown file to update an issue.

Use the same number in the first heading and keep the metadata on one line.

```md
# 001 — Title

**Status:** Open · **Type:** Slice · **Journey:** n/a · **Effort:** 2 days
```

- Use `Open` or `Completed`. The viewer also recognizes `Done` and `Closed` as complete.
- Use `Slice` for individual work or `Epic` for a group of slices. Epics are excluded
  from slice counts and effort totals. Use **Hide epics** to filter them out.
- Use the journey code from [journeys.md](../journeys.md) when available, or `n/a`.
- Estimate effort in days. The viewer counts `- [ ]` and `- [x]` checklist items.
- Relative links to Markdown files under `docs/` open in the viewer.
