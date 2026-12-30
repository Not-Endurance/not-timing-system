## Authentication - sign-in by code, over a session cookie
The sign-in and registration pages are `/authentication` and `/register`. A one-time code is sent by email, and the host sets an HttpOnly session cookie when it is entered correctly.

The browser keeps no token and no sign-in state in storage. The signed-in state comes from `api/me/profile`, which answers 401 when there is no session. Anonymous visitors use the public pages as before.

Passkey sign-in and enrolment are served by the host; their browser page is not built yet.

Environment configuration files are loaded from:
- `wwwroot/appsettings.json`
- `wwwroot/appsettings.Development.json`
- `wwwroot/appsettings.Staging.json`
- `wwwroot/appsettings.Production.json`

Settings for the standalone dev server are loaded when the Ui is served from the root of localhost:
- `localhostsettings.Development.json`
- `localhostsettings.Staging.json`
- `localhostsettings.Production.json`

They point at a NoTiming instance, because the dev server hosts no API. The `Development`, `Staging`, and `Production`
launch profiles pass `?environment=...` to choose between them. Signing in needs the Ui that NoTiming serves, because
NoTiming accepts sign-in requests only from its own origin.

When NoTiming serves the Ui, it writes its `ASPNETCORE_ENVIRONMENT` into `index.html` as a `client-environment` meta tag,
and the page starts Blazor in that environment. A published client ignores the `Blazor-Environment` response header since
.NET 10. The Ui then calls the origin it is served from, on localhost too, so the `appsettings.*.json` files do not set
`RpcSettings.Host` or `NHttpSettings.Url`.
