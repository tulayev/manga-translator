# Traceability

Each requirement is linked to the test or manual check that proves it. Feature requirements are added together with their spec.

Statuses: Planned, Implemented, Verified.

| Requirement | Proven by | Phase | Status |
|---|---|---|---|
| NFR-01 | Manual: translate a page with networking disabled | 8 | Planned |
| NFR-02 | Manual: translate a page with Ollama limited to CPU | 3 | Planned |
| NFR-03 | Automated: image test on output dimensions | 3 | Verified |
| NFR-04 | Automated: image test comparing pixels outside the masks | 3 | Verified |
| NFR-05 | Automated: source checksum before and after processing | 3 | Verified |
| NFR-06 | Automated: cross-user access tests for every resource type | 2, then each phase that adds endpoints | Implemented |
| NFR-07 | Automated: start request returns while a fake pipeline is still blocked | 5 | Planned |
| NFR-08 | Automated: recovery test for interrupted jobs | 5 | Planned |
| NFR-09 | Automated: orchestration test with one failing page | 5 | Planned |
| NFR-10 | Automated: text-fit test with oversized text; manual check of the warning in the interface | 3, 7 | Implemented |
| NFR-11 | Automated: font glyph coverage test | 3 | Verified |
| NFR-12 | Automated: failure recording test | 5 | Planned |
| FR-001-01 | Automated: AC-001-01 | 2 | Verified |
| FR-001-02 | Automated: AC-001-02 | 2 | Verified |
| FR-001-03 | Automated: AC-001-03 | 2 | Verified |
| FR-001-04 | Automated: AC-001-01 | 2 | Verified |
| FR-001-05 | Automated: AC-001-04 | 2 | Verified |
| FR-001-06 | Automated: AC-001-05 | 2 | Verified |
| FR-001-07 | Automated: AC-001-11 | 2 | Verified |
| FR-001-08 | Automated: AC-001-06 | 2 | Verified |
| FR-001-09 | Automated: AC-001-07 | 2 | Verified |
| FR-001-10 | Automated: AC-001-08 | 2 | Verified |
| FR-001-11 | Automated: AC-001-06 | 2 | Verified |
| FR-001-12 | Automated: AC-001-09 | 2 | Verified |
| FR-001-13 | Automated: AC-001-10 | 2 | Verified |
| FR-001-14 | Automated: AC-001-12 | 2 | Verified |
| FR-001-15 | Automated: Angular component tests | 6 | Planned |
| FR-002-01 | Automated: AC-002-01 | 2 | Verified |
| FR-002-02 | Automated: AC-002-02 | 2 | Verified |
| FR-002-03 | Automated: AC-002-03 | 2 | Verified |
| FR-002-04 | Automated: AC-002-04 | 2 | Verified |
| FR-002-05 | Automated: AC-002-04 | 2 | Verified |
| FR-002-06 | Automated: AC-002-01, AC-002-02 | 2 | Verified |
| FR-002-07 | Automated: AC-002-05 | 2 | Verified |
| FR-002-08 | Automated: AC-002-06 | 2 | Verified |
| FR-002-09 | Automated: AC-002-07 | 2 | Verified |
| FR-002-10 | Automated: AC-002-08 | 2 | Verified |
| FR-002-11 | Automated: AC-002-09 | 2 | Verified |
| FR-002-12 | Automated: AC-002-09 | 2 | Verified |
| FR-002-13 | Automated: AC-002-10 | 2 | Verified |
| FR-002-14 | Automated: AC-002-03, AC-002-11 | 2 | Verified |
| FR-002-15 | Automated: AC-002-12 | 2 | Verified |
| FR-002-16 | Automated: AC-002-13 | 2 | Verified |
| FR-002-17 | Automated: AC-002-14 | 2 | Verified |
| FR-002-18 | Automated: AC-002-13 | 2 | Verified |
| FR-002-19 | Automated: AC-002-01 | 2 | Verified |
| FR-002-20 | Automated: AC-002-15 | 2 | Verified |
| FR-002-21 | Automated: Angular component tests | 6 | Planned |
| FR-002-22 | Automated: AC-002-16 | 2 | Verified |
| FR-003-01 | Automated: AC-003-01 | 3 | Verified |
| FR-003-02 | Automated: AC-003-01 | 3 | Verified |
| FR-003-03 | Automated: AC-003-02 | 3 | Verified |
| FR-003-04 | Automated: AC-003-03 | 3 | Verified |
| FR-003-05 | Automated: AC-003-03 | 3 | Verified |
| FR-003-06 | Automated: AC-003-01 | 3 | Verified |
| FR-003-07 | Automated: AC-003-04 | 3 | Verified |
| FR-003-08 | Automated: AC-003-05 | 3 | Verified |
| FR-003-09 | Automated: AC-003-06 | 3 | Verified |
| FR-003-10 | Automated: AC-003-07 | 3 | Verified |
| FR-003-11 | Automated: AC-003-08 | 4 | Planned |
| FR-003-12 | Automated: AC-003-09 | 4 | Planned |
| FR-003-13 | Automated: AC-003-10 | 3 | Verified |
| FR-004-01 | Automated: AC-004-01 | 3 | Verified |
| FR-004-02 | Manual: AC-004-07 | 3 | Planned |
| FR-004-03 | Automated: AC-004-02 | 3 | Verified |
| FR-004-04 | Automated: AC-004-02 | 3 | Verified |
| FR-004-05 | Automated: AC-004-03, AC-004-08 | 3 | Verified |
| FR-004-06 | Automated: AC-004-03 | 3 | Verified |
| FR-004-07 | Automated: AC-004-04 | 3 | Verified |
| FR-004-08 | Automated: AC-004-01 | 3 | Verified |
| FR-004-09 | Automated: AC-004-05, AC-004-10 | 3 | Verified |
| FR-004-10 | Automated: request test for fixed seed and temperature; manual: translate the same page twice | 3 | Implemented |
| FR-004-11 | Automated: AC-004-06 | 3 | Verified |
| FR-004-12 | Manual: licence of each default model checked at its source and recorded in a decision | 3 | Verified |
| FR-004-13 | Automated: AC-004-09 | 6 | Planned |
| FR-005-01 | Automated: AC-005-02 | 3 | Verified |
| FR-005-02 | Automated: AC-005-01 | 3 | Verified |
| FR-005-03 | Automated: AC-005-01 | 3 | Verified |
| FR-005-04 | Automated: AC-005-08 | 4 | Planned |
| FR-005-05 | Automated: AC-005-02 | 3 | Verified |
| FR-005-06 | Automated: AC-005-03 | 3 | Verified |
| FR-005-07 | Automated: AC-005-04 | 3 | Verified |
| FR-005-08 | Automated: AC-005-03 | 3 | Verified |
| FR-005-09 | Automated: AC-005-05 | 3 | Verified |
| FR-005-10 | Automated: AC-005-05 | 3 | Verified |
| FR-005-11 | Automated: AC-005-06 | 3 | Verified |
| FR-005-12 | Automated: AC-005-06 | 3 | Verified |
| FR-005-13 | Automated: AC-005-09 | 4 | Planned |
| FR-005-14 | Automated: AC-005-08 | 4 | Planned |
| FR-005-15 | Automated: AC-005-07 | 3 | Verified |
| FR-005-16 | Automated: AC-005-10 | 3 | Verified |
| FR-005-17 | Automated: AC-005-07 | 3 | Verified |
