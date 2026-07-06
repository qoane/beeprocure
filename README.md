# BeeProcure — E-Procurement Platform (Demo Scaffold, Phase 1)

Clean Architecture / DDD scaffold for the LCA E-Procurement demo.
Stack: .NET 10, ASP.NET Core controllers, EF Core + SQL Server (production),
React client (phase 2), Shesha-style configuration-first design.

## What is configuration (data), not code
| Concern | Where it lives | Demo moment |
|---|---|---|
| Screens / forms | `FormDefinition.Markup` (JSON component tree) | Add a "District" field, refresh portal, it appears |
| Approval routing | `ApprovalRule` rows (field, operator, threshold, role, order, escalation) | Lower CFO threshold M50k → M30k, resubmit, CFO step appears |
| Notification wording | `NotificationTemplate` rows with `{{token}}` placeholders | Edit SMS text live, publish tender, phone buzzes with new wording |
| Sealed bids | AES-256 payloads; peek attempts are 403 + audit-logged; opening gated by closing time + role | The trust moment |

## Projects
- `BeeProcure.Domain` — lean entities, no dependencies
- `BeeProcure.Application` — engines (RuleEngine, WorkflowEngine, NotificationService) + services
- `BeeProcure.Infrastructure` — EF Core (SQL Server) **and** InMemory persistence, SMTP/HTTP-SMS senders, seeding
- `BeeProcure.Api` — controllers, provider switching, demo identity shim

## Run (developer machine, full stack)
```bash
dotnet restore                       # pulls EF Core 10 + Swashbuckle
dotnet run --project src/BeeProcure.Api
# Browse http://localhost:5000/ -> redirects to Swagger UI (/swagger).
# Set X-Demo-User / X-Demo-Role for role-gated calls via Swagger's Authorize button.
# For SQL Server: set Persistence:Provider=SqlServer + ConnectionStrings:Default,
# then: dotnet ef migrations add Init -p src/BeeProcure.Infrastructure -s src/BeeProcure.Api
#       dotnet ef database update  -p src/BeeProcure.Infrastructure -s src/BeeProcure.Api
```

## Run (no NuGet access / instant demo)
```bash
dotnet build -p:UseEfCore=false -p:UseSwagger=false
dotnet run --project src/BeeProcure.Api -p:UseEfCore=false -p:UseSwagger=false --urls http://localhost:5000
./scripts/demo.sh    # drives the full demo storyline end-to-end
```
InMemory mode uses identical repository interfaces — engines and services are byte-for-byte the same code paths as production.

## Notifications
`appsettings.json → Notifications`. Defaults log to console.
- Email: set `Email:Provider=Smtp` + SMTP settings.
- SMS: set `Sms:Provider=Http` + your aggregator URL/API key (generic JSON POST; adjust `HttpSmsSender` payload to your gateway's contract).
Every send (or failure) lands in `/api/notifications` — show this log in the demo.

## Identity (demo shim — replace before production)
Actor comes from `X-Demo-User` / `X-Demo-Role` headers so role-based workflow,
bid-opening authorization and audit attribution can be demonstrated without an IdP.
Swap `HeaderCurrentUser` for OIDC (Entra ID / Keycloak) to get real SSO + MFA;
nothing else changes because everything consumes `ICurrentUser`.

## Key endpoints
```
GET  /api/forms/{name}                        dynamic form markup (form engine feed)
PUT  /api/admin/forms/{name}                  change a screen live (versioned)
GET/POST/PUT /api/admin/rules                 approval thresholds (live routing change)
GET/PUT /api/admin/templates                  notification wording
POST /api/requisitions  /{id}/submit          rules → approval chain → workflow
GET  /api/requisitions/tasks                  role work queue (X-Demo-Role)
POST /api/requisitions/{id}/tasks/{t}/approve|reject
POST /api/suppliers/register  /{id}/verify    duplicate detection + verification
POST /api/tenders  /{id}/publish              fan-out email+SMS to active suppliers
POST /api/tenders/{id}/bids                   sealed (AES-256) submission
GET  /api/tenders/{id}/bids                   403 + audit entry until opened
POST /api/tenders/{id}/open                   controlled opening (time + role gated)
GET  /api/audit    /api/notifications         auditor persona
```

## Phase 2 (next)
React client (dynamic FormRenderer consuming /api/forms), work-queue and admin
screens, tender/bid portal, dashboards; then evaluation scorecards, PO generation,
annual procurement plan, SignalR live task alerts, real OIDC.
