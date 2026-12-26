# EntityFrameworkBundle Guide
**EntityFrameworkBundle** integrates **Entity Framework Core** into Orchestra using expressive mapping attributes (`[Entity]`, `[Id]`, `[GeneratedValue]`, `[Column]`), unit-of-work methods (`Persist`, `Remove`, `FlushAsync`, `GetRepository<T>`), automatic `[MapEntity]` route parameter resolution, migrations, and data fixtures.

## Table of Contents
- [Configuration](#configuration)
- [Defining Entities with Mapping Attributes](#defining-entities-with-mapping-attributes)
- [Persisting & Querying with OrchestraEntityManager](#persisting--querying-with-orchestraentitymanager)
- [Automatic Entity Route Resolution & MapEntity](#automatic-entity-route-resolution--mapentity)
- [Migrations](#migrations)
- [Data Fixtures](#data-fixtures)
- [Overriding OrchestraEntityManager](#overriding-orchestraentitymanager)

---

## Configuration
Enable `EntityFrameworkBundle` in `config/bundles.yaml`:
```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
  Orchestra.Bundle.EntityFrameworkBundle.EntityFrameworkBundle: [all]
```
Configure the connection URL in `config/packages/entity_framework.yaml`:
```yaml
entity_framework:
  dbal:
    url: '%env(DATABASE_URL)%'   # Defaults to "sqlite:///var/data.db"
```
Relative `sqlite:///` paths are automatically resolved against `%kernel.project_dir%`, and the parent directory is created if it does not yet exist.

## Defining Entities with Mapping Attributes

Decorate entity classes and properties with `[Entity]`, `[Id]`, `[GeneratedValue]`, and `[Column]`. `OrchestraEntityManager` scans your application assembly and builds the EF Core model automatically:
```csharp
using Orchestra.Bridge.EntityFrameworkCore;

namespace App.Entity;

[Entity("products")]
public sealed class Product
{
    [Id]
    [GeneratedValue]
    public int Id { get; set; }

    [Column(length: 120)]
    public string Name { get; set; } = string.Empty;

    [Column(length: 160, unique: true)]
    public string Slug { get; set; } = string.Empty;

    [Column(nullable: true)]
    public string? Description { get; set; }

    [Column]
    public decimal Price { get; set; }
}
```

## Supported Mapping Attributes

| Attribute             | Target   | Options                                | Description                                                       |
|-----------------------|----------|----------------------------------------|-------------------------------------------------------------------|
| `[Entity(tableName)]` | Class    | `tableName` (optional)                 | Marks a class as a mapped entity and sets its SQL table name      |
| `[Id]`                | Property |                                        | Marks one or more properties as the primary key                   |
| `[GeneratedValue]`    | Property |                                        | Marks an `[Id]` property as database-generated on insert          |
| `[Column(...)]`       | Property | `name`, `length`, `nullable`, `unique` | Configures column name, max length, nullability, and unique index |

## Persisting & Querying with `OrchestraEntityManager`
Inject `OrchestraEntityManager` into any controller or service and use Doctrine-style `Persist()`, `Remove()`, `FlushAsync()`, and `GetRepository<T>()`:
```csharp
using App.Entity;
using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;

namespace App.Controller;

[Route("/products")]
public sealed class ProductController(OrchestraEntityManager em) : AbstractController
{
    [Route("", Name = "product_index", Methods = ["GET"])]
    public async Task<Response> Index(CancellationToken ct)
    {
        var products = await em.GetRepository<Product>().ToListAsync(ct);
        return Json(products);
    }

    [Route("", Name = "product_create", Methods = ["POST"])]
    public async Task<Response> Create(CancellationToken ct)
    {
        var product = new Product { Name = "Starter Kit", Slug = "starter-kit", Price = 29.99m };
        em.Persist(product);
        await em.FlushAsync(ct);

        return Json(product, statusCode: 201);
    }
}
```

## Automatic Entity Route Resolution & MapEntity
`EntityValueResolver` automatically resolves entity arguments in controller actions:
* **By Primary Key (default)**: Matches route parameter `{id}` (or `{entityName}Id`).
* **By Custom Column (`[MapEntity("column")]`)**: Matches any unique/indexed property such as {slug}.
* **Nullable Parameters**: Returns `null` when the parameter is nullable (`Product?`) instead of throwing `ResourceNotFoundException` (`404`).
```csharp
// Resolves Product by {id} -> returns 404 if not found
[Route("/{id}", Name = "product_show", Methods = ["GET"], Requirements = ["id=\\d+"])]
public Response Show(Product product) => Json(product);

// Resolves Product by {slug} using [MapEntity]
[Route("/by-slug/{slug}", Name = "product_by_slug", Methods = ["GET"])]
public Response ShowBySlug([MapEntity("slug")] Product product) => Json(product);
```

## Migrations
Extend AbstractMigration and queue SQL statements in `Up()` and `Down()` using `AddSql(...)`:
```csharp
using Orchestra.Bridge.EntityFrameworkCore;

namespace App.Migrations;

public sealed class Version20261226120000 : AbstractMigration
{
    public override string Description => "Create products table";

    public override void Up()
    {
        AddSql("""
            CREATE TABLE products (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Slug TEXT NOT NULL UNIQUE,
                Description TEXT NULL,
                Price TEXT NOT NULL
            );
            """);
    }

    public override void Down()
    {
        AddSql("DROP TABLE IF EXISTS products;");
    }
}
```

## Migration CLI Commands
```bash
# Generate a Version*.cs migration from your [Entity] models
dotnet run -- ef:migrations:diff

# Check executed vs. pending migrations
dotnet run -- ef:migrations:status

# Apply all pending migrations
dotnet run -- ef:migrations:migrate

# Roll back the last executed migration
dotnet run -- ef:migrations:rollback
```

## Data Fixtures
Extend `AbstractFixture` (or implement `IFixture`) to seed your database. Fixtures are registered in the DI container automatically, so you can inject any application or framework service directly into their constructors, and override `Order` or `GetDependencies()` to control execution order:
```csharp
using App.Entity;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Contracts.Clock;

namespace App.DataFixtures;

public sealed class ProductFixtures(IClock clock) : AbstractFixture
{
    public override int Order => 10;

    public override Task LoadAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default)
    {
        em.Persist(new Product
        {
            Name = \$"Starter Kit ({clock.Now:yyyy-MM-dd})",
            Slug = "starter-kit",
            Price = 29.99m
        });
        em.Persist(new Product
        {
            Name = "Pro License",
            Slug = "pro-license",
            Price = 99.00m
        });
        return Task.CompletedTask;
    }
}
```
Run fixtures from the CLI (pass `--purge` to clear tables before loading):
```bash
dotnet run -- ef:fixtures:load --purge
```

## Overriding `OrchestraEntityManager`
To switch providers (such as PostgreSQL or SQL Server) or customize `DbContextOptions`, override `OrchestraEntityManager` in `ConfigureServices(...)`:
```csharp
kernel.ConfigureServices(container =>
{
    container.Register<OrchestraEntityManager>().Factory = _ =>
    {
        var options = new DbContextOptionsBuilder<OrchestraEntityManager>()
            .UseNpgsql(Environment.GetEnvironmentVariable("DATABASE_URL"))
            .Options;

        return new OrchestraEntityManager(options, typeof(Program).Assembly);
    };
});
```
