# MakerBundle

Symfony-inspired code generation bundle for **Orchestra**—scaffolding console commands, controllers, `[Entity]` classes, and full CRUD controllers with Fluid HTML templates.

## Directory Structure

```text
MakerBundle/
├── Command/
│   ├── MakeCommandCommand.cs
│   ├── MakeControllerCommand.cs
│   ├── MakeCrudCommand.cs
│   └── MakeEntityCommand.cs
├── DependencyInjection/
│   ├── MakerExtension.cs
│   └── MakerParameters.cs
├── Generator/
│   ├── CommandGenerator.cs
│   ├── ControllerGenerator.cs
│   ├── CrudGenerator.cs
│   ├── EntityGenerator.cs
│   ├── GeneratorResult.cs
│   ├── MakerHelper.cs
│   └── PropertyDefinition.cs
├── Resources/
│   └── config/
│       └── maker.yaml
├── MakerBundle.cs
└── MakerOptions.cs
```

## Configuration
Configure target namespaces and output directories in `config/packages/maker.yaml`:
```yaml
maker:
  root_namespace: App
  src_dir: src
  templates_dir: templates
  migrations_dir: Migrations
```

## Registered Services

| Service / Contract | Implementation   | Description                                                                                                        |
|--------------------|------------------|--------------------------------------------------------------------------------------------------------------------|
| **MakerOptions**   | **MakerOptions** | Holds resolved root namespace and output directories (`SrcDirectory`, `TemplatesDirectory`, `MigrationsDirectory`) |


## Console Commands
* make:command [name] : Creates a new Symfony-style console command class in `Command/`.
* make:controller [name] : Creates a new `AbstractController` class in `Controller/`.
* make:entity [name] : Interactively generates an EntityFramework-style `[Entity]` class in `Entity/`.
* make:crud [entity] : Generates a full HTML + JSON CRUD controller and Fluid views (`index.html`, `new.html`) for an existing entity