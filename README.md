# Ticketing

An event ticket booking platform, built from scratch **commit by commit** to show how a
production-grade .NET + Angular system is designed and grown.

This repo is a learning vehicle: every commit is one concept, builds, and passes its tests.
Read the history in order. Read the ADRs in `docs/adr/` to see *why* each decision was made.

[![CI](https://github.com/PrayatPradhan/Booking/actions/workflows/ci.yml/badge.svg)](https://github.com/PrayatPradhan/Booking/actions/workflows/ci.yml)

## Stack
- **Backend:** .NET 10, ASP.NET Core Minimal APIs, EF Core, PostgreSQL
- **Messaging:** RabbitMQ (introduced when it earns its place, see the roadmap)
- **Frontend:** Angular
- **Tests:** NUnit, FluentAssertions 7.x, Testcontainers
- **Observability:** Serilog, OpenTelemetry
- **Infra:** Docker, Docker Compose

## Continuous integration
`.github/workflows/ci.yml` runs on every push to `main` and every pull request: restore (with vulnerability audit),
format check, Release build (warnings are errors), tests. Test results are uploaded as an artifact.

One-time GitHub setting (a workflow file cannot do this for you): **Settings, Branches, add a rule for `main`**:
require a pull request, require the status check **`build-test`** to pass, and block force pushes.
Until that is on, CI reports problems but nothing stops a broken commit reaching `main`.

## Where to look
| Path | What |
|---|---|
| `docs/ROADMAP.md` | The full commit plan and current position |
| `docs/adr/` | Architecture Decision Records |
| `docs/design-philosophy.md` | How to think about designing a class: principles, questions, checklist |
| `CLAUDE.md` | Conventions and rules for AI-assisted work on this repo |

## Getting started
Prerequisites: .NET SDK 10 (pinned by `global.json`), Docker (from commit 12), Node (from commit 39).

```powershell
dotnet build      # warnings are errors
dotnet test       # unit + architecture tests
dotnet run --project src/Host/Ticketing.Host
```
