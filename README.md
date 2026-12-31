## Submission Details

- **Student:** Liraz Swisa
- **ID:** 211616024
- **Course:** Introduction to Computer Communications — MVC Website Project
- **Institution:** Sami Shamoon College of Engineering (SCE)

# StrideLab Shop

An online store for running gear, built with ASP.NET Core MVC. Prices are in Israeli shekels (₪).

## Features

- **Catalog:** search, filters (category, price range, availability, discounts), sorting (price, popularity), live prices, discounts and stock
- **Accounts:** registration, login, logout and two roles (`Customer` and `Admin`)
- **Cart:** stored in Session for guests, in the database for logged-in users, and merged on login
- **Checkout:** simulated payment, atomic stock update in a database transaction, protection against duplicate orders (`CheckoutToken`)
- **My Orders:** each customer sees only their own orders and statuses
- **Admin panel:** dashboard, product management (add, edit, hide, soft delete), stock, 7-day max discounts, and order status updates
- **AI Shopping Assistant:** server-side integration with an external AI API (Gemini), database-backed product verification (up to 3 in-stock products), and graceful error handling

## Tech stack

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core with SQLite
- Cookie authentication and Session
- Bootstrap 5 and vanilla JavaScript
- External AI API (Gemini via OpenAI-compatible endpoint)

## Run the project

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Open a terminal in the project folder (the one with `StrideLabShop.csproj`).
2. First time only, trust the local HTTPS certificate:
   ~~~bash
   dotnet dev-certs https --trust
   ~~~
3. Configure your Gemini API key locally using .NET User Secrets (never commit API keys to Git):
   ~~~bash
   dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_API_KEY"
   ~~~
4. Build and run:
   ~~~bash
   dotnet build
   dotnet run --launch-profile https
   ~~~
5. Open <https://localhost:7168>.

The SQLite database (`stridelab.db`) is created and seeded automatically on the first run. To reset to fresh demo data (including active discounts), stop the app, delete `stridelab.db`, and run again.

## Demo accounts

| Role     | Email                  | Password    |
|----------|------------------------|-------------|
| Admin    | `admin@stridelab.com`  | `Admin123!` |
| Customer | `noa.levi@example.com` | `User123!`  |

## Simulated checkout

No real payment is processed and card details are never stored. Use any name, a future expiry date, and any 3-digit CVV.

| Card number           | Result   |
|-----------------------|----------|
| `4242 4242 4242 4242` | Approved |
| `4242 4242 4242 0000` | Declined |

Any 16-digit card number is approved unless it ends in `0000`.

## AI Assistant & Error Simulation

- **API keys are kept strictly server-side** via .NET User Secrets; `AiAssistant:ApiKey` in `appsettings.json` stays empty.
- If the external AI API fails, times out (15 seconds), or is unavailable, an error message is shown in the chat while the rest of the shop continues working normally.
- To demonstrate an AI failure during defense without editing files, run:
  ~~~bash
  dotnet run --launch-profile https -- --AiAssistant:Endpoint="[https://invalid.localhost/fail](https://invalid.localhost/fail)"
  ~~~