# StrideLab Shop

An online store for running gear, built as an academic project. Prices are in Israeli shekels (₪).

## Features

- **Catalog:** search, filters, sorting, live prices, discounts and stock
- **Accounts:** registration, login and two roles (Customer and Admin)
- **Cart:** kept in the session for guests, in the database for logged-in users, and merged on login
- **Checkout:** simulated payment, stock updated in a database transaction, protection against duplicate orders
- **My Orders:** each customer sees only their own orders
- **Admin panel:** dashboard, products, stock, discounts and order status
- **AI Assistant:** recommends products from the live catalog

## Tech stack

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core with SQLite
- Cookie authentication and session
- Bootstrap 5 and vanilla JavaScript
- AI Product Assistant: "Live AI" (Gemini, optional) with a local "Catalog Smart Mode" fallback

## Run the project

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Open a terminal in the project folder (the one with `StrideLabShop.csproj`).
2. The first time only, trust the local HTTPS certificate:
   ```
   dotnet dev-certs https --trust
   ```
3. Build and run:
   ```
   dotnet build
   dotnet run --launch-profile https
   ```
4. Open <https://localhost:7168>.

The database (`stridelab.db`) is created with demo data on the first run. To start fresh, stop the app, delete that file and run again.

## Demo accounts

| Role     | Email                  | Password    |
|----------|------------------------|-------------|
| Admin    | `admin@stridelab.com`  | `Admin123!` |
| Customer | `noa.levi@example.com` | `User123!`  |

## Simulated checkout

No real payment is made and card details are never stored. Use any name, a future expiry date and any 3-digit CVV.

| Card number           | Result   |
|-----------------------|----------|
| `4242 4242 4242 4242` | Approved |
| `4242 4242 4242 0000` | Declined |

Any 16-digit number is approved unless it ends in `0000`.

## AI Assistant (optional API key)

The assistant works without any setup, in Catalog Smart Mode. For Live AI, add your own Gemini API key:

```
dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_KEY"
```

Then restart the app. **No API key is stored in this repository.** User secrets are saved outside the project folder, and `ApiKey` in `appsettings.json` must stay empty.

If the AI service fails or takes longer than 15 seconds, the assistant switches to Catalog Smart Mode automatically.
