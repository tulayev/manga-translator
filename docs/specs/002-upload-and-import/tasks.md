# 002: Upload and import, tasks

Each task names the requirements it serves. Tests come before the code they cover.

- [x] T01 (FR-002-04, 05, 09) Domain: `Project`, `Page`, languages and project states, with unit tests
- [x] T02 (FR-002-16) Tables, configurations and migration
- [x] T03 (FR-002-15) `IFileStorage` on the local filesystem, with tests for AC-002-12
- [x] T04 (FR-002-07, 08) File signatures, image inspection and limits, with tests for AC-002-05
- [x] T05 (FR-002-06) Natural ordering, with tests
- [x] T06 (FR-002-02, 08, 10) Archive reader, with tests for AC-002-02, 06 and 08
- [x] T07 (FR-002-03, 14) PDF reader, with tests for AC-002-03
- [x] T08 (FR-002-01, 04, 05, 19, 20) Upload endpoint, with tests for AC-002-01, 04 and 15
- [x] T09 (FR-002-09, 11, 12, 13) Import use case in Application, run by the worker, and file deletion, with tests for AC-002-07, 09 and 10
- [x] T10 (FR-002-14, 16, 18) List, detail and image endpoints, with tests for AC-002-11 and 13
- [x] T11 (FR-002-17) Delete endpoint, with tests for AC-002-14
- [x] T12 Describe the endpoints in `docs/api/openapi.yaml` and check the running API against it
- [x] T13 Update `traceability.md`, the feature table, `architecture.md` and the README
- [x] T15 (FR-002-22) Worker heartbeat and readiness report, with tests for AC-002-16
- [ ] T14 (FR-002-21) Web screens, in phase 6. Check file sizes before sending: a browser may report a refused oversized upload only as a broken connection
