# HaaF Architecture — Initial Baseline (Provisional)

## Responsibilities

HaaF serves public exploration and community participation. HaaS remains the authoritative historical model. HaaF owns users, profiles, user-generated discussion, proposed historical improvements, contributor credits, and achievements. Vestigia may use a future interoperable achievement interface.

## Initial deployment hypothesis

Start with a modular ASP.NET Core application and Blazor front end. Keep boundaries explicit rather than introducing separate microservices before usage justifies them. The web process initially uses a read-only HaaS integration client and separate HaaF persistence. HaaS writes, direct shared-database access, and public exposure of HaaS administrative endpoints are prohibited.

## Data separation

Historical entities use HaaS IDs as references, without HaaF copying HaaS entity ownership. User contributions and attribution are append-oriented and auditable. Accepted updates must link to stable contribution identifiers and evidence, with HaaS controlling acceptance.

## Deferred decisions

Authentication provider, hosting plan, community moderation workflow, data store, HaaS API surface, privacy policy, shared achievements with Vestigia, caching, and event-stream design must each be reviewed before implementation. No production data or external service is wired in during this scaffold.

## Local start

Install the .NET 10 SDK. Run `dotnet restore HaaF.sln`, `dotnet build HaaF.sln`, `dotnet test HaaF.sln`, and `dotnet run --project src/HaaF.Web`. The home page is intentionally a placeholder.
