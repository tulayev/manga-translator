# 001: Accounts, tasks

Each task names the requirements it serves. Tests come before the code they cover.

- [ ] T01 (FR-001-01, 02, 14) Add Identity, `ApplicationUser` and the first migration; apply migrations in development and tests
- [ ] T02 (FR-001-11) Add the default login requirement, 401 instead of redirects, and `ICurrentUser`
- [ ] T03 (FR-001-12) Add antiforgery protection and its token endpoint
- [ ] T04 (FR-001-01, 02, 03) Registration, with tests for AC-001-01, 02, 03 and 12
- [ ] T05 (FR-001-04, 05, 06, 07, 08) Login and logout, with tests for AC-001-04, 05, 06 and 11
- [ ] T06 (FR-001-09) Password change, with tests for AC-001-07
- [ ] T07 (FR-001-13) Rate limits, with tests for AC-001-10
- [ ] T08 (FR-001-10) Account deletion, with tests for AC-001-08; needs feature 002, T03 and T09
- [ ] T09 Describe the endpoints in `docs/api/openapi.yaml` and check the running API against it
- [ ] T10 Update `traceability.md`, the feature table and the README
- [ ] T11 (FR-001-15) Web screens, in phase 6
