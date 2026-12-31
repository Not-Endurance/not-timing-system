# NoTiming

NoTiming hosts three things on one port:

- the REST API under `/api`
- the SignalR hubs under `/event-bus/judge` and `/event-bus/witness`
- the Ui under `/ui/` (the root redirects there)

## Run locally

To run the Shell from Docker instead, see [Debug](../../README.md#debug) in the repository README. Both use port 11337, so stop that container first: `docker compose -f docker/compose.yaml stop notiming-shell`.

Start MongoDB from the repository root:

```bash
docker compose -f docker/compose.yaml up -d mongodb
```

Then run the `Development` launch profile from Visual Studio, or run `dotnet run` in this directory. The profile:

- listens on port 11337
- serves the Ui from a Debug build copy
- opens `http://app.localhost:11337/ui/` in Visual Studio; `dotnet run` opens no browser

Use the `app.localhost` address. Sign-in accepts requests only from `Authentication:AppOrigin`, so in Development a page opened on `localhost:11337` redirects there. Sign-in codes appear as a toast in the web app and in Judge, and in the Shell's console.

## Connection string

`Development` reads `MONGO_CONNECTION_STRING` from its launch profile. `IS_LOCALHOST=true` also loads the `nts-warp-development` user secrets, which take precedence. Deployed services don't set it, so they never read secrets from a developer's machine. If the connection string is missing, NoTiming exits at startup with `MongoDB connection string is missing`.
