# Learning notes

This file explains the *why* behind the code, concept by concept, with
pointers to the actual files. It's written for someone who's learning C#,
OOP, EF Core and ASP.NET Core Web API from close to zero — read it alongside
the code, not instead of it.

## 1. Why three projects instead of one?

```
ProductCatalog.Service    <- class library: entities, DbContext, DTOs, business logic
ProductCatalog.WebApi     <- ASP.NET Core app: controllers, HTTP pipeline, DI setup
ProductCatalog.Service.Tests <- xUnit tests, references only Service
```

This is **separation of concerns** at the project level. `Service` has no
reference to ASP.NET Core at all — it doesn't know what an HTTP request is.
That's deliberate: it means

1. You can unit-test all the business logic (filtering, sorting, validation
   rules like "can't delete a category with products") without starting a
   web server.
2. If you ever wanted a second front-end for this data — a CLI, a
   background job, a gRPC service — it could reuse `Service` as-is.

`WebApi` references `Service` (it needs the DbContext, DTOs and interfaces).
`Service.Tests` also references `Service` only — tests never touch the web
layer, because they're testing business logic, not HTTP plumbing.

## 2. OOP in this codebase

- **Encapsulation**: `Product` and `ProductCategory` (in `Entities/`) expose
  their state through auto-properties, and the *rules* about that state
  (e.g. "a product's price must be positive") live in the DTOs' validation
  attributes and in `ProductService`, not scattered across the codebase.
- **Abstraction**: `ICategoryService` and `IProductService` describe *what*
  the service layer can do, without saying *how*. Controllers only ever see
  the interface.
- **Polymorphism** (interface-based, the C# idiom, rather than inheritance):
  `CategoryService : ICategoryService` means anywhere the interface is
  expected, the concrete class can be substituted — including a test double
  in a unit test, or a different implementation entirely later.
- **Composition over inheritance**: there's no class hierarchy here (no
  `BaseEntity`, no `BaseService<T>`). For two entities this small, a shared
  base class would be an abstraction with no real payoff — don't design for
  hypothetical future entities that don't exist yet.

## 3. Dependency Injection / Inversion of Control

Two related ideas, often confused:

- **Inversion of Control**: a class doesn't create its own dependencies —
  something else ("the container") creates them and hands them in. Control
  over *object creation* is inverted, away from the class that uses the object.
- **Dependency Injection**: the specific technique of IoC used here —
  passing dependencies in through the **constructor**.

Concretely, `CategoriesController` (`src/ProductCatalog.WebApi/Controllers/CategoriesController.cs`)
takes an `ICategoryService` in its constructor:

```csharp
public CategoriesController(ICategoryService categoryService)
{
    _categoryService = categoryService;
}
```

It never calls `new CategoryService(...)` itself. Instead, `Program.cs`
registers the mapping once:

```csharp
builder.Services.AddScoped<ICategoryService, CategoryService>();
```

ASP.NET Core's built-in DI container then does the wiring automatically:
whenever *anything* asks for an `ICategoryService`, the container constructs
a `CategoryService` (and, recursively, whatever `CategoryService` itself
needs — here, an `AppDbContext`).

**Why this matters**: because the controller only knows about the
*interface*, a unit test could construct the controller with a fake
`ICategoryService` that returns canned data — no database, no web server.
This repo's own tests take that one level deeper: they test `CategoryService`
directly against a real (in-memory) `AppDbContext`, which is a pragmatic
middle ground — see §6.

**`AddScoped` vs `AddSingleton` vs `AddTransient`**: `Scoped` means "one
instance per HTTP request." That matters here because `AppDbContext` is also
registered `Scoped` (that's what `AddDbContext` does by default) — a
`DbContext` is not thread-safe and is meant to be short-lived, so tying its
lifetime to a single request is the correct default.

## 4. async/await, "all the way"

Every I/O-bound method in this codebase is `async`: every EF Core call
(`ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`, ...), every
service method, every controller action.

Why it matters: when a thread hits `await someDbCall`, it's released back to
the thread pool to go handle *other* requests while the database does its
work. If everything were synchronous instead, that thread would sit idle,
blocked, doing nothing — under load, the server runs out of threads much
sooner. This is the standard reason ASP.NET Core apps are told to be
"async all the way": a single blocking (`.Result`, `.Wait()`, or a
synchronous EF Core call) anywhere in the chain undoes the benefit for that
request.

Look at `ProductService.GetProductsAsync` (`src/ProductCatalog.Service/Services/ProductService.cs`)
for a realistic example: it builds up an `IQueryable<Product>` through a
chain of `.Where(...)` calls (nothing hits the database yet — LINQ is lazy),
and only `await query.CountAsync()` / `await query....ToListAsync()`
actually executes SQL, asynchronously.

## 5. EF Core: Code First, migrations, and the "gotcha" we hit

**Code First** means: you write C# classes (`Product`, `ProductCategory` in
`Entities/`), and EF Core figures out the database schema from them, rather
than starting from an existing database and generating classes ("Database
First").

**Migrations** are versioned, incremental instructions for how to get the
database schema from one state to the next. `dotnet ef migrations add
InitialCreate` looked at the `AppDbContext` model and generated
`src/ProductCatalog.Service/Data/Migrations/*_InitialCreate.cs` — C# code
that creates the `Categories` and `Products` tables, the foreign key, and
inserts the seed rows. `Database.MigrateAsync()` (called once at startup in
`Program.cs`) applies any migrations that haven't run yet against whatever
database file exists.

**A real bug we hit and fixed** (see the `fix:` commit in git history):
after wiring up filtering and sorting, `GET /api/products?sortBy=price`
threw:

```
System.NotSupportedException: SQLite does not support expressions of type
'decimal' in ORDER BY clauses.
```

SQLite has no native `DECIMAL` type. EF Core's SQLite provider *could*
silently store decimals as text and sort them lexicographically, but that
would sort `"100"` before `"99"` (string comparison, not numeric) — so
instead it refuses to translate the query at all, and throws, rather than
give you a wrong answer. The fix, in `AppDbContext.OnModelCreating`:

```csharp
modelBuilder.Entity<Product>()
    .Property(p => p.Price)
    .HasConversion<double>();
```

This tells EF Core to store `Price` as a `double` in the database (SQLite's
`REAL` type sorts and compares correctly), while the C# code everywhere
else still works with `decimal` — the conversion happens transparently at
the mapping layer. This is a good example of why you actually run the code
and hit every endpoint rather than trusting that a build that compiles is a
build that works.

## 6. DTOs: why not just return the EF entities?

`ProductsController.GetProduct` returns a `ProductDto`, never a `Product`
entity, even though they look almost identical. Reasons:

1. **Decoupling**: the JSON shape sent to clients shouldn't be forced to
   change every time the database schema changes (or vice versa).
2. **No accidental exposure**: an entity might carry navigation properties
   (`Product.Category`) that, if serialized naively, could pull in far more
   data than intended, or even recurse (`Category.Products` -> each
   `Product.Category` -> ...).
3. **Different shapes for different operations**: `CreateProductDto` doesn't
   have an `Id` (the database assigns it) or `CreatedAt` (the server sets
   it) — fields the client shouldn't be able to set are simply absent from
   the type, which is a compile-time guarantee, not a runtime check.

The mapping between entity and DTO is manual, in
`src/ProductCatalog.Service/Mapping/MappingExtensions.cs`, as extension
methods (`product.ToDto()`, `dto.ToEntity()`). AutoMapper (or similar) is a
reasonable choice for a much larger model, but for six DTOs, writing the
mapping by hand is more transparent — there's no configuration to learn,
and "what does this field map to" is answered by reading one line of code.

## 7. Validation

`CreateProductDto` and `UpdateProductDto` carry **Data Annotations**
(`[Required]`, `[MaxLength]`, `[Range]`). ASP.NET Core's model binding
validates these automatically before a controller action even runs (thanks
to `[ApiController]` on the controllers, which enables automatic 400
responses on invalid `ModelState`) — the controller code never has to check
`ModelState.IsValid` manually.

Business rules that *can't* be expressed as a static attribute — "does this
`CategoryId` actually exist?", "does this category still have products?" —
live in the service layer instead (`ProductService.EnsureCategoryExistsAsync`,
`CategoryService.DeleteCategoryAsync`), and are surfaced via typed exceptions
(`NotFoundException`, `ConflictException` in `Service/Exceptions/`).

## 8. Turning exceptions into HTTP responses

`ExceptionHandlingMiddleware` (`src/ProductCatalog.WebApi/Middleware/ExceptionHandlingMiddleware.cs`)
is registered **first** in the pipeline (`app.UseMiddleware<ExceptionHandlingMiddleware>()`
in `Program.cs`, before Swagger/HTTPS-redirect/auth/routing), so it wraps
everything downstream and can catch anything they throw.

It's a simple `try`/`catch` around `await _next(context)` that pattern-matches
the exception type to a status code:

```csharp
var (statusCode, title) = ex switch
{
    NotFoundException => (HttpStatusCode.NotFound, ex.Message),
    ConflictException => (HttpStatusCode.Conflict, ex.Message),
    _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
};
```

This is the single place that decides "a `NotFoundException` from anywhere
in the app becomes a 404" — controllers themselves never need a `try/catch`
around service calls, which keeps them focused on HTTP concerns (status
codes, routes) rather than error-translation logic repeated in every action.
Anything unexpected still gets logged server-side (with the full stack
trace) but the client only ever sees a generic 500 — no internals leaked.

## 9. Testing strategy

`tests/ProductCatalog.Service.Tests` uses **EF Core's InMemory provider**
rather than mocking `AppDbContext` (which would mean mocking `DbSet<T>`,
`IQueryable`, and the entire LINQ translation — painful and not very
representative of real behavior). Each test gets its own uniquely-named
in-memory database (`TestDbContextFactory.Create()`), so tests never see
state left over from another test, even when run in parallel.

One nuance worth remembering: EF Core's `HasData` seed (in `SeedData.cs`)
is normally applied via migrations, but the InMemory provider has no
migration pipeline — so `TestDbContextFactory` calls
`context.Database.EnsureCreated()`, which is what actually triggers the
InMemory provider to materialize the seeded rows. Without it, every test
would start against a completely empty database (this repo hit that
exact failure while writing the first version of the tests — 11 of 19
tests failed with `TotalCount` off by the seed count, until
`EnsureCreated()` was added).

What's *not* tested here: the controllers and the middleware. They're thin
enough (bind a request -> call one service method -> return a status code)
that the value of mocking `ICategoryService`/`IProductService` to test them
in isolation is lower than the value of the manual end-to-end verification
described in the git log (every endpoint was exercised with `curl` against
a running instance before each commit). For a larger API, controller-level
tests (using `WebApplicationFactory`) would be a reasonable next step.
