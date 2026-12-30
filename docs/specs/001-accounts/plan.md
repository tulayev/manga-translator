# 001: Accounts, technical plan

Spec: [spec.md](spec.md) · Decision: [0006](../../decisions/0006-cookie-authentication.md)

## Approach

ASP.NET Core Identity stores users through EF Core. The API signs users in with a cookie. Identity's own endpoints are not used, because they include token and email flows that this product does not have.

- `ApplicationUser` and Identity live in Infrastructure. Domain entities hold only an owner ID.
- Application defines `IAccountService`, and Infrastructure implements it. The API reads the user ID from the login and passes it to each use case explicitly, so no use case can forget whose data it works on.
- Every endpoint requires a login by default through a fallback policy. Registration, login, the antiforgery token and health checks opt out.

## Interfaces and contracts

| Method and path | Purpose | Success |
|---|---|---|
| `GET /api/auth/antiforgery` | Issue the antiforgery token | 204 |
| `POST /api/auth/register` | Create an account and log in | 201 |
| `POST /api/auth/login` | Log in | 200 |
| `POST /api/auth/logout` | Log out | 204 |
| `GET /api/auth/me` | Current user | 200 |
| `POST /api/auth/change-password` | Change the password | 204 |
| `POST /api/auth/delete-account` | Delete the account, with the password in the body | 204 |

Failures use Problem Details: 400 validation, 401 not logged in or wrong details, 409 email taken, 429 too many attempts. A locked account answers 401 with the same text as a wrong password, so that a lock does not reveal that the account exists. API requests never redirect to a login page.

## Data changes

Identity tables with `Guid` keys, without role tables. A unique index on the normalised email.

## Settings

- Cookie: `HttpOnly`, `SameSite=Lax`, secure on HTTPS, 14 days, sliding.
- The security stamp is checked every minute. Changing the password renews it, which ends other logins, and the current cookie is reissued.
- Antiforgery uses a readable `XSRF-TOKEN` cookie and an `X-XSRF-TOKEN` header, which Angular supports by default.
- Data-protection keys are kept in a configured folder outside the repository's tracked files, so a restart does not log everyone out.

## Failure handling

Account deletion removes the database rows in one transaction and then the files. If a file cannot be deleted, it is logged and retried by the storage cleanup described in feature 002.

## Test approach

| Criteria | Test |
|---|---|
| AC-001-01 to 06, 09, 10, 12 | Integration, with a controllable clock for the lock |
| AC-001-07, 11 | Integration, with a controllable clock |
| AC-001-08 | Integration, finished after feature 002 provides projects |
| FR-001-15 | Angular component tests in phase 6 |

## Risks

- Rate limiting by address treats people behind one router as one person. Acceptable at 10 attempts per minute.
- Behind a reverse proxy, the client address needs forwarded headers. This belongs to a later hosting feature.
