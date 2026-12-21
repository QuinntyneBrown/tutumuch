# 0015 — Publish directly on pushes to main

Accepted. Supersedes the GitHub Actions verification and smoke test decisions in
platform ADRs 0002, 0012 and 0013.

GitHub Actions builds and publishes the four images on pushes to `main` and manual
dispatch. Deployment uses the checked-out SHA and runs migrations before restarting
the stack. Pull requests start no workflows. Verification stays local.

Build, registry, migration and deployment errors still fail the run. A successful
run no longer confirms that the API or UAT host responds.
