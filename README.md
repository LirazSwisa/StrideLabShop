# StrideLab

An online shop for running gear, built with ASP.NET Core MVC, EF Core and SQLite.

## Run

```
dotnet run
```

The database (`stridelab.db`) is created with demo data on the first run. The demo logins are shown on the Login page.

## AI Assistant

The assistant works without any setup: it answers in "Catalog Smart Mode", a keyword search over the live catalog.

For real AI answers ("Live AI"), add a Gemini API key. Never put the key in `appsettings.json`, because that file is committed to git.

```
# Option 1: user secrets (development only, stored outside the project folder)
dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_KEY"

# Option 2: environment variable (note the double underscore)
export AiAssistant__ApiKey="YOUR_KEY"
```

Restart the app afterwards. To use another OpenAI-compatible provider, change `Model` and `Endpoint` in `appsettings.json`.
With "Live AI", customers' questions are sent to that provider.
