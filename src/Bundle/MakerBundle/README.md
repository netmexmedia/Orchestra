# MakerBundle

Symfony-inspired code generation bundle for **Orchestra**—scaffolding console commands, controllers, `[Entity]` classes with `EntityRepository<T>`, CRUD controllers with Fluid HTML templates, security voters, custom authenticators, Messenger messages/handlers, and DataAnnotations validators.

## Directory Structure

```text
MakerBundle/
├── Command/
│   ├── MakeAuthenticatorCommand.cs
│   ├── MakeCommandCommand.cs
│   ├── MakeControllerCommand.cs
│   ├── MakeCrudCommand.cs
│   ├── MakeEntityCommand.cs
│   ├── MakeMessageCommand.cs
│   ├── MakeValidatorCommand.cs
│   └── MakeVoterCommand.cs
├── DependencyInjection/
│   ├── MakerConfiguration.cs
│   ├── MakerExtension.cs
│   └── MakerParameters.cs
├── Generator/
│   ├── AuthenticatorGenerator.cs
│   ├── CommandGenerator.cs
│   ├── ControllerGenerator.cs
│   ├── CrudGenerator.cs
│   ├── EntityGenerator.cs
│   ├── GeneratorResult.cs
│   ├── MakerHelper.cs
│   ├── MessageGenerator.cs
│   ├── PropertyDefinition.cs
│   ├── ValidatorGenerator.cs
│   └── VoterGenerator.cs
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
* `make:command [name]` : Creates a new Symfony-style console command class in `Command/`.
* `make:controller [name]` : Creates a new `AbstractController` class in `Controller/`.
* `make:entity [name] [--no-interaction]` : Interactively generates a Doctrine-style `[Entity]` class in `Entity/` and its matching `EntityRepository<T>` in `Repository/`.
* `make:crud [entity]` : Generates a full HTML + JSON CRUD controller and Fluid views (`index.html`, `new.html`) for an existing entity.
* `make:voter [name] [subject]` : Creates a new `Voter<TSubject>` class in `Security/Voter/`.
* `make:authenticator [name]` : Creates a custom `IAuthenticator` class in `Security/`.
* `make:message [name] [--sync]` : Creates a Messenger message record in `Message/` and its `[AsMessageHandler]` handler in `MessageHandler/`.
* `make:validator [name]` : Creates a custom `ValidationAttribute` class in `Validator/`.