# Product Catalog API

A backend Web API for managing products and categories, built as a take-home
assignment to demonstrate: C#, OOP, common design patterns, EF Core (Code
First + migrations), and ASP.NET Core Web API.

If you're reading this to learn *how* it was built and *why* it looks the
way it does, see [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) — this
README is the "what" and "how to run it"; that file is the "why".

## Tech stack

| Concern              | Choice                                   |
|-----------------------|-------------------------------------------|
| Language / runtime     | C# 13 / .NET 9                            |
| Web framework          | ASP.NET Core Web API (controllers)        |
| ORM                    | EF Core 9, Code First, migrations         |
| Database               | SQLite (file-based, zero setup)           |
| API docs               | Swagger / OpenAPI (Swashbuckle)           |
| Testing                | xUnit + EF Core InMemory provider         |
| Mapping                | Manual, via extension methods (no AutoMapper) |

## Project structure

```
ProductCatalog.sln
├── src/
│   ├── ProductCatalog.Service/       # class library: entities, DbContext, DTOs, services
│   │   ├── Entities/                 # EF Core entities (Product, ProductCategory)
│   │   ├── Data/                     # AppDbContext, seed data, migrations
│   │   ├── Dtos/                     # request/response DTOs, query-parameter objects
│   │   ├── Mapping/                  # entity <-> DTO extension methods
│   │   ├── Services/                 # ICategoryService/CategoryService, IProductService/ProductService
│   │   └── Exceptions/               # NotFoundException, ConflictException
│   └── ProductCatalog.WebApi/        # ASP.NET Core Web API (the HTTP layer)
│       ├── Controllers/              # CategoriesController, ProductsController
│       ├── Middleware/               # ExceptionHandlingMiddleware
│       └── Program.cs                # DI container wiring, pipeline, Swagger
├── tests/
│   └── ProductCatalog.Service.Tests/ # xUnit tests for the service layer
└── docs/
    └── LEARNING_NOTES.md             # deep-dive explanations of the concepts used
```

## Running it

Prerequisites: [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/ProductCatalog.WebApi
```

On first run, the app applies pending EF Core migrations automatically
(`Database.MigrateAsync()` in `Program.cs`), which creates
`productcatalog.db` (SQLite) next to the WebApi project and seeds it with 3
categories and 6 products. No manual `dotnet ef database update` step needed.

Then open **https://localhost:{port}/swagger** (the exact port is printed in
the console, e.g. `https://localhost:7123/swagger`) to browse and try every
endpoint interactively.

### Running the tests

```bash
dotnet test
```

### Re-creating the database from scratch

Delete `src/ProductCatalog.WebApi/productcatalog.db` and run the app again —
it will be recreated with fresh seed data.

### Adding a new migration (if you change an entity)

```bash
dotnet tool install --global dotnet-ef   # once
dotnet ef migrations add <Name> \
  --project src/ProductCatalog.Service \
  --startup-project src/ProductCatalog.WebApi \
  --output-dir Data/Migrations
```

## API endpoints

### Categories

| Method | Route                  | Description                          |
|--------|-------------------------|---------------------------------------|
| GET    | `/api/categories`       | Paged list. Query: `search`, `sortBy`, `sortDescending`, `page`, `pageSize` |
| GET    | `/api/categories/{id}`  | Single category                       |
| POST   | `/api/categories`       | Create                                |
| PUT    | `/api/categories/{id}`  | Update                                |
| DELETE | `/api/categories/{id}`  | Delete (409 if it still has products) |

### Products

| Method | Route                | Description |
|--------|-----------------------|--------------|
| GET    | `/api/products`       | Paged, filtered, sorted list. Query: `categoryId`, `minPrice`, `maxPrice`, `isActive`, `inStock`, `sortBy` (`price`\|`name`\|`createdAt`), `sortDescending`, `page`, `pageSize` |
| GET    | `/api/products/{id}`  | Single product |
| POST   | `/api/products`       | Create (400 if body invalid, 404 if `categoryId` doesn't exist) |
| PUT    | `/api/products/{id}`  | Update |
| DELETE | `/api/products/{id}`  | Delete |

Example:

```
GET /api/products?categoryId=1&minPrice=100&maxPrice=500&isActive=true&sortBy=price&page=1&pageSize=10
```

### Response shapes

List endpoints return:

```json
{
  "items": [ ... ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 6,
  "totalPages": 1
}
```

Errors return `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Product with id 999 was not found.",
  "status": 404,
  "traceId": "..."
}
```

| Status | When |
|--------|------|
| 200 | Successful GET |
| 201 | Successful POST (with `Location` header) |
| 204 | Successful PUT/DELETE |
| 400 | Data Annotations validation failed |
| 404 | Entity (or referenced category) doesn't exist |
| 409 | Deleting a category that still has products |

## Key design decisions

- **Three-project split** (`Service` class library / `WebApi` / `Tests`):
  the business logic and data access don't depend on ASP.NET Core at all,
  which is what makes the service layer unit-testable without spinning up
  a web server.
- **Every service is exposed through an interface** (`ICategoryService`,
  `IProductService`) and registered in DI against that interface
  (`Program.cs`). Controllers depend on the interface, never the concrete
  class — this is what makes it possible to unit test controllers with a
  fake/mock service, even though this repo currently only unit-tests the
  service layer.
- **DTOs everywhere at the API boundary** — controllers never return EF
  entities. This avoids leaking EF change-tracking proxies, avoids
  accidentally exposing internal fields, and decouples the wire format from
  the database schema.
- **Manual mapping** (`Mapping/MappingExtensions.cs`) instead of AutoMapper:
  for six DTOs, explicit `ToDto()`/`ToEntity()` methods are easier to read,
  step through in a debugger, and reason about than a mapping-by-convention
  library.
- **`async`/`await` end to end**: every DB call and every service/controller
  method is asynchronous, so a request thread is released back to the pool
  while waiting on I/O instead of blocking it.
- **Price stored as `double`, not `decimal`**, in SQLite. Discovered this the
  hard way: EF Core's SQLite provider refuses to translate `ORDER BY` over a
  `decimal` column, because SQLite has no native decimal type and would sort
  it as text. See `AppDbContext.OnModelCreating` for the `HasConversion<double>()`
  call and the commit `fix: store Price as double...` in the git history.
- **Category delete is a business rule, not just a DB error**: deleting a
  category that still has products throws a typed `ConflictException`
  (mapped to HTTP 409 by the middleware) instead of letting a raw FK
  violation bubble up as a 500.

## Bonus items implemented

- [x] Swagger/OpenAPI documentation (with XML doc comments on every endpoint)
- [x] Unit tests (19 tests covering both services)
- [x] Global exception handling middleware
- [x] Seed data (3 categories, 6 products)
