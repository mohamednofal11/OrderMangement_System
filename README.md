# Order Management System API

ASP.NET Core 9 Web API for managing products, customers, orders and invoices.
Authentication is JWT + ASP.NET Core Identity, data access is EF Core (SQL Server).

## Features

- **Products** - public read, Admin-only create/update (validated: price > 0, stock >= 0).
- **Orders** - the customer comes from the JWT; the client only sends product ids, quantities and a payment method.
  The server loads the prices, applies the tiered discount, checks stock, deducts it, creates the invoice and
  saves everything in **one** `SaveChanges` (atomic: if anything fails nothing is stored).
- **Tiered discount** - subtotal `> 200` gets 10 %, `> 100` gets 5 %, otherwise 0 %.
  `decimal` everywhere, rounded to 2 places with `MidpointRounding.AwayFromZero`
  (100.00 -> 100.00, 100.01 -> 95.01, 200.00 -> 190.00, 200.01 -> 180.01, 250.00 -> 225.00).
  The order discount is split over the lines in whole cents so line totals add up exactly to the order total.
- **Stock safety** - duplicate product lines are aggregated before the stock check; `Stock` is an EF concurrency
  token, so two simultaneous orders cannot both take the last items (the loser gets `409`).
- **Invoices** - created automatically with the order (exactly one per order, unique index); Admin-only read.
- **Payments** - strategy pattern: `CashOnDelivery`, `CreditCard`, `Wallet` (simulated, no card data is collected).
- **Order status** - `pending -> Delivered` or `pending -> Cancelled`; the customer is e-mailed only after a
  real, saved change (no e-mail for a no-op or a failed change).
- **Security** - roles `Admin` / `Customer` are created at startup; public registration can only create a
  Customer (with a linked customer profile); ownership checks on orders and order history;
  JWT issuer, audience, lifetime and signature are all validated.
- **Errors** - one RFC 7807 `application/problem+json` format for every error.

## Requirements

- .NET 9 SDK
- SQL Server (LocalDB / Express / full) for running the API (tests use in-memory SQLite and need no server)

## Configuration

Secrets are **not** stored in the repository. Set them with user-secrets (development) or environment
variables (deployment; `__` replaces `:`).

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string (default in `appsettings.json` uses local SQL Server with Windows auth) |
| `Jwt:Key` | **Required.** Random signing key, at least 32 characters |
| `Jwt:Issuer` / `Jwt:Audience` / `Jwt:DurationInMinutes` | Token settings (defaults in `appsettings.json`) |
| `Admin:Email` / `Admin:Password` | Optional. Creates the first Admin at startup if the e-mail does not exist yet |
| `Email:Host`, `Port`, `UseSsl`, `User`, `Password`, `From` | SMTP settings. Empty `Host` = e-mails are only logged |
| `Google:ClientId` | Optional Google sign-in |

```bash
cd Order_Management_System
dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>"
dotnet user-secrets set "Admin:Email" "admin@example.com"
dotnet user-secrets set "Admin:Password" "<a strong password>"
```

The application refuses to start if `Jwt:Key` is missing or shorter than 32 bytes.

## Run

```bash
dotnet restore Order_Management_System.slnx
dotnet build Order_Management_System.slnx
dotnet ef database update --project Order_Management_System   # optional: the app also migrates at startup
dotnet run --project Order_Management_System
```

Roles, the optional admin and all migrations are applied automatically at startup, so a fresh clone works
against an empty database. Swagger UI is available in Development at `/swagger`
(it has no "Authorize" button - use the `Order_Management_System.http` file or curl with
`Authorization: Bearer <token>`).

## Migrations

The migration `OrderWorkflowAndMoney` (decimal money columns, `Quntatiy` -> `Quantity`, unique invoice index,
product name length) is included. After changing the model, create a new one with
`dotnet ef migrations add <Name> --project Order_Management_System` and check that the model and the migrations agree:

```bash
dotnet ef migrations has-pending-model-changes --project Order_Management_System
```

## Tests

```bash
dotnet test Order_Management_System.slnx
```

- **Unit tests** - discount tiers/rounding/allocation, order rules (empty items, invalid quantity, duplicates,
  insufficient stock, unsupported/failed payment), status transitions, e-mail rules, stock concurrency token.
- **Integration tests** (`WebApplicationFactory` + SQLite in memory + fake e-mail) - product POST->GET and PUT->GET,
  the whole order flow, 401/403/cross-user access, bad tokens (expired, wrong key/issuer/audience),
  registration/login, role seeding on a fresh database.

## API

| Method & route | Access | Notes |
|---|---|---|
| `POST /api/users/register` | public | Creates user + `Customer` role + customer profile |
| `POST /api/users/login` | public | Returns `{ message, token }` |
| `POST /api/users/google-login` | public | Google ID token |
| `POST /api/customers` | public | Same account workflow as register, with phone/address |
| `GET /api/customers/{id}/orders` | owner or Admin | Order history |
| `GET /api/products`, `GET /api/products/{id}` | public | |
| `POST /api/products`, `PUT /api/products/{id}` | Admin | Body: `product_name`, `product_price`, `stock` |
| `POST /api/orders` | Customer | Body below; returns the order with items, discount, total, invoice id |
| `GET /api/orders` | Admin | Summaries |
| `GET /api/orders/{id}` | owner or Admin | Details with items |
| `PUT /api/orders/{id}/status` | Admin | Body `{ "status": "Delivered" }` |
| `GET /api/invoices`, `GET /api/invoices/{id}` | Admin | |

Create order:

```json
{ "paymentMethod": "CreditCard", "items": [ { "productId": 1, "quantity": 5 } ] }
```

`paymentMethod`: `CashOnDelivery`, `CreditCard`, `Wallet`. Status values: `pending`, `Delivered`, `Cancelled`.

| Status | Meaning |
|---|---|
| 400 | Invalid input (negative price/stock, empty items, quantity <= 0, unknown payment method/status, malformed JSON, failed payment) |
| 401 | Missing, invalid or expired token |
| 403 | Authenticated but not allowed (wrong role, someone else's order) |
| 404 | Product, order, invoice or customer not found |
| 409 | Insufficient stock, concurrent change, invalid status transition, e-mail already registered |
| 500 | Unexpected error - generic problem details, no internal information |

Passwords follow the ASP.NET Core Identity default policy (at least 8 characters from the DTO, plus an upper-case
letter, a lower-case letter, a digit and a symbol).

## Design notes and limitations

- Cancelling an order does not return the stock (not required by the task; easy extension).
- Payment is simulated; there is no real gateway.
- E-mail is sent in the request after the status is saved; a failing SMTP server is logged and does not undo the
  change (a transactional outbox would be the next step).
- Property/column names keep the original naming style to avoid breaking the API and the database.

## If you ever leaked a secret

A JWT signing key was previously committed in `appsettings.json`. Treat that key as compromised: use a new random
key (it invalidates all old tokens) and remove the old value from the Git history
(`git filter-repo` or BFG), then force-push.
