# 0006: ASP.NET Core Identity with cookies

Status: Accepted
Date: 2026-12-30

## Context

The owner chose full accounts. The only client is our own browser application, which can share an origin with the API.

## Decision

Use ASP.NET Core Identity with an HttpOnly, SameSite cookie and antiforgery tokens.

## Alternatives considered

| Option | Why not |
|---|---|
| Tokens in browser storage | Readable by injected scripts, and needs refresh handling |
| Anonymous owner cookie | Offered as the simpler option; the owner chose accounts |
| External identity provider | Breaks the local principle |

## Consequences

- Images load in ordinary `<img>` tags with authorization, because the browser sends the cookie.
- There is no email service, so email confirmation and password reset by email are not in version 1.
