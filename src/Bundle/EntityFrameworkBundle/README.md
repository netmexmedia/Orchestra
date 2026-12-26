# EntityFrameworkBundle
Symfony-inspired database integration bundle for **Orchestra**, wrapping **Entity Framework Core** (`OrchestraEntityManager`) with EntityFramework-style attributes (`[Entity]`, `[Id]`, `[Column]`), `[MapEntity]` route argument resolution, migrations, data fixtures, and CLI commands.

## Directory Structure
```text
EntityFrameworkBundle/
├── DependencyInjection/
│   ├── Compiler/
│   │   └── RegisterEntityFrameworkToolsPass.cs
│   ├── ApplicationAssemblyResolver.cs
│   ├── EntityFrameworkExtension.cs
│   └── EntityFrameworkParameters.cs
├── Resources/
│   └── config/
│       └── entity_framework.yaml
└── EntityFrameworkBundle.cs
```

## Configuration
Configure the database connection in `config/packages/entity_framewor.yaml` (or via `DATABASE_URL`):
```yaml
ef:
  dbal:
    url: '%env(DATABASE_URL)%'   # Defaults to "sqlite:///var/data.db"
```

## Registered Services
| Service / Contract         | Implementation             | Description                                                                                                            |
|----------------------------|----------------------------|------------------------------------------------------------------------------------------------------------------------|
| **OrchestraEntityManager** | **OrchestraEntityManager** | EntityFramework-style EF Core `DbContext` with `Persist()`, `Remove()`, `FlushAsync()`, and `GetRepository<T>()`       |
| **DbContext**              | **OrchestraEntityManager** | Alias pointing to OrchestraEntityManager                                                                               |
| **EntityValueResolver**    | **EntityValueResolver**    | Resolves route parameters (by primary key or `[MapEntity]`) into entity instances                                      |
| **MigrationExecutor**      | **MigrationExecutor**      | Tracks and runs IMigration / AbstractMigration versions in `ef_migration_versions`                                     |
| **FixtureLoader**          | **FixtureLoader**          | Autowires via DI, orders (by `Order` & `GetDependencies()`), and loads **IFixture** / **AbstractFixture** seed classes |

## Service Tags
* `controller.argument_value_resolver` : Registers `EntityValueResolver` (priority `60`) to inject mapped entities directly into controller actions.

## Console Commands
* `ef:schema:create` : Creates the database schema for all mapped `[Entity]` classes.
* `ef:schema:drop` --force : Drops the database schema (requires `--force`).
* `ef:migrations:diff` : Generates a new `Version*.cs` migration from your `[Entity]` models.
* `ef:migrations:migrate` : Executes all pending database migrations.
* `ef:migrations:rollback` : Rolls back the most recently executed migration.
* `ef:migrations:status` : Displays the execution status of all migrations.
* `ef:fixtures:load` [--purge] : Loads data fixtures into your database (`--purge` clears tables first).
