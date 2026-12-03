# Custom ADO.NET Data Service with Caching and Web API

A ready-to-run ASP.NET Core Web API sample targeting **.NET 8** and SQL Server.

## Requirements
- .NET 8 SDK
- SQL Server or SQL Server Express / LocalDB
- Visual Studio 2022 or VS Code

## 1. Create the database
1. Open SQL Server Management Studio (SSMS).
2. Open `database.sql`.
3. Execute the complete script. It creates `AdoNetServiceDb`, tables and sample products.

If your SQL Server instance is not LocalDB, edit `ConnectionStrings:DefaultConnection` in `appsettings.json`.

## 2. Run the API
Open a terminal in this project folder and run:

```powershell
dotnet restore
dotnet build
dotnet run
```

Use the HTTPS/HTTP localhost address printed in the terminal.

## 3. API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/products` | List products; uses DataSet + memory cache |
| GET | `/api/products/1` | Get one product |
| POST | `/api/products` | Insert product |
| PUT | `/api/products/1` | Update product |
| DELETE | `/api/products/1` | Delete product |
| POST | `/api/orders` | Create order using SQL transaction |

### Example POST `/api/products`
```json
{
  "name": "Headphones",
  "price": 1299.00,
  "stock": 15
}
```

### Example PUT `/api/products/1`
```json
{
  "productId": 1,
  "name": "Mechanical Keyboard",
  "price": 1499.00,
  "stock": 20
}
```

### Example POST `/api/orders`
```json
{
  "customerName": "Aarav",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 1 }
  ]
}
```

If any item is invalid or stock is insufficient, the order and stock updates are rolled back.

## 4. Caching
`IMemoryCache` caches `GET /api/products`. Expiration is configurable in `appsettings.json`:

```json
"CacheSettings": {
  "ProductsExpirationMinutes": 5
}
```

The cache is invalidated after create, update or delete so stale product lists are not served.

## 5. Assignment requirement mapping
- **Connected ADO.NET:** `GetAllConnectedAsync`, `GetByIdAsync`, and CRUD use `SqlConnection`, `SqlCommand`, and `SqlDataReader`.
- **Disconnected ADO.NET:** `GetAllDisconnectedAsync` uses `SqlDataAdapter` and `DataSet`.
- **Parameterized queries:** all user-supplied SQL values are passed through SQL parameters.
- **Transactions:** `CreateOrderAsync` updates `Orders`, `OrderItems`, and product stock in one transaction with commit/rollback.
- **REST API + JSON:** `ProductsController` and `OrdersController` expose JSON endpoints.
- **Memory cache:** `IMemoryCache` with configurable expiration.

## Notes
- The project uses `Microsoft.Data.SqlClient`, the supported SQL Server client package for modern .NET.
- The default connection string uses Windows authentication with LocalDB. Change it to match your SQL Server setup.
- For production, add authentication, centralized exception handling, logging, and secrets management.
