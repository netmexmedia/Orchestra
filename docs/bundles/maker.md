# MakerBundle Guide

**MakerBundle** accelerates development in Orchestra by generating boilerplate console commands, controllers, `[Entity]` models, and complete CRUD endpoints with Fluid views from the command line.

## Table of Contents

- [Configuration](#configuration)
- [Generating a Console Command (`make:command`)](#generating-a-console-command-makecommand)
- [Generating a Controller (`make:controller`)](#generating-a-controller-makecontroller)
- [Generating an Entity (`make:entity`)](#generating-an-entity-makeentity)
- [Generating Full CRUD (`make:crud`)](#generating-full-crud-makecrud)

---

## Configuration

Enable `MakerBundle` (typically in `dev` environments) in `config/bundles.yaml`:

```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
  Orchestra.Bundle.MakerBundle.MakerBundle: [dev]
```

Customize output paths and root namespace in `config/packages/maker.yaml`:
```yaml
maker:
  root_namespace: App
  src_dir: src
  templates_dir: templates
  migrations_dir: Migrations
```

## Generating a Console Command (`make:command`)
Generate a new `[AsCommand]` class in `{src_dir}/Command/`:
```bash
dotnet run -- make:command app:send-reports
```

## Generating a Controller (`make:controller`)
Generate a new `AbstractController` with a default JSON `Index()` route in `{src_dir}/Controller/`:
```bash
dotnet run -- make:controller CategoryController
```

## Generating an Entity (`make:entity`)
Interactively prompt for properties and generate an `[Entity]` class in `{src_dir}/Entity/`:
```bash
dotnet run -- make:entity Product
```
Pass `--no-interaction` to scaffold a default entity with `Id` and `Name` properties without interactive prompts:
```bash
dotnet run -- make:entity Product --no-interaction
```

## Generating Full CRUD (`make:crud`)
Once an `[Entity]` exists, generate a full CRUD controller (`Index`, `New`, `Create`) and Fluid templates (`index.html` and `new.html`):
```bash
dotnet run -- make:crud Product
```