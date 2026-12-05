# Identity service

## Structure

- `Identity.API` — ASP.NET Identity + JWT API
- `Identity.API.Tests` — xUnit / WebApplicationFactory tests

## Run API

```powershell
cd Identity.API
dotnet run --launch-profile http
```

## Run tests

```powershell
dotnet test Identity.API.Tests/Identity.API.Tests.csproj
```

## Profile provisioning

Registration writes a profile-provisioning command to Identity's outbox in the
same database transaction as the account and role. RabbitMQ delivery is retried
until accepted; Profile creates the candidate or company profile and publishes a
completion event through its own outbox. Identity marks the account profile-ready
only after that event arrives. While provisioning is pending, registration
returns `202 Accepted` and login returns `409 Conflict`; existing accounts are
treated as ready by the migration.

The Docker Compose configuration enables this flow for both Identity and
Profile. Both services refuse to start outside the Testing environment if the
provisioning path is disabled (or Profile outbox publishing is off), so the
system cannot silently accept accounts without a corresponding profile.
