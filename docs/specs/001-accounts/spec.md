# 001: Accounts

Status: Draft, awaiting owner review

## Purpose

People can create an account and log in, so that each person's manga stays private to them.

## User stories

- As a reader, I want to register with an email and password, so that my projects are saved under my name.
- As a reader, I want to stay logged in on my own browser, so that I do not log in every day.
- As a reader, I want to delete my account, so that nothing of mine is left behind.

## Requirements

| ID | Requirement |
|---|---|
| FR-001-01 | A visitor can register with an email address and a password, and is logged in immediately. |
| FR-001-02 | An email address belongs to at most one account, ignoring letter case. |
| FR-001-03 | A password has at least 10 characters. No mix of character types is demanded. |
| FR-001-04 | A registered user can log in with their email and password. |
| FR-001-05 | A failed login gives the same answer whether the email or the password was wrong. |
| FR-001-06 | After 5 failed logins in a row, the account refuses logins for 5 minutes. |
| FR-001-07 | A login lasts 14 days and is extended while the user is active. |
| FR-001-08 | A user can log out, which ends the login in that browser. |
| FR-001-09 | A user can change their password by giving the current one. Logins in other browsers end within one minute. |
| FR-001-10 | A user can delete their account by giving their password. Their projects and image files are deleted with it. |
| FR-001-11 | Everything except registration, login and health checks requires a login. |
| FR-001-12 | A request that changes data is refused if it was triggered by another website. |
| FR-001-13 | Registration and login attempts are limited to 10 per minute from one network address. |
| FR-001-14 | Passwords are stored only as salted hashes and never appear in logs or responses. |
| FR-001-15 | The web app has register, login and account screens that show validation errors beside the field concerned. Built in phase 6. |

## Acceptance criteria

**AC-001-01** (FR-001-01, FR-001-04)
- Given an email address with no account
- When the visitor registers with it and a valid password
- Then the account exists, they are logged in, and they can log in again later with the same details

**AC-001-02** (FR-001-02)
- Given an account for `reader@example.com`
- When someone registers `Reader@Example.com`
- Then registration is refused and the first account is unchanged

**AC-001-03** (FR-001-03)
- When someone registers with a 9-character password
- Then registration is refused, and the error names the password field and the minimum length

**AC-001-04** (FR-001-05)
- When one login uses an unknown email and another uses a known email with a wrong password
- Then both responses have the same status and message

**AC-001-05** (FR-001-06)
- Given 5 failed logins in a row
- When the correct password is given straight away
- Then login is refused
- And it succeeds once 5 minutes have passed

**AC-001-06** (FR-001-08, FR-001-11)
- Given a logged-in user
- When they log out and then ask for their projects
- Then the request is refused as not logged in

**AC-001-07** (FR-001-09)
- Given one user logged in on two browsers
- When they change the password in the first
- Then the first stays logged in, and the second is logged out within one minute

**AC-001-08** (FR-001-10)
- Given a user with a project
- When they delete their account with the correct password
- Then the account, project records and image files no longer exist
- And with a wrong password, nothing is deleted

**AC-001-09** (FR-001-12)
- Given a logged-in user
- When a data-changing request arrives without a valid antiforgery token
- Then it is refused and nothing changes

**AC-001-10** (FR-001-13)
- When an 11th login attempt arrives from one address within a minute
- Then it is refused with a "try again later" response

**AC-001-11** (FR-001-07)
- Given a login that has been unused for more than 14 days
- When the user makes a request
- Then they are asked to log in again

**AC-001-12** (FR-001-14)
- Given a newly registered user
- Then the stored value differs from the password, and the password is absent from the response and the logs

## Edge cases

| Situation | Expected behaviour |
|---|---|
| Spaces around the email address | Removed before checking |
| Very long password | Accepted up to 128 characters, then refused with a clear error |
| Account deleted while another browser is logged in | That login stops working within one minute |
| Someone locks another person's account by guessing | Accepted risk; the lock is short and ends by itself |
| Registering reveals that an email is taken | Accepted risk; without email there is no other clear answer |

## Out of scope

- Email confirmation and password reset by email, because a local app has no email service. A forgotten password cannot be recovered in version 1.
- Login through Google or other providers
- Two-factor authentication
- Administrators and roles
