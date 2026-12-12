# Contributing

Prerequisites: the .NET 10 SDK and Docker (the integration tests and the compose stack use it).

```bash
dotnet build MvcBlog.slnx                          # warnings are errors
dotnet test --solution MvcBlog.slnx                # unit and integration tests
dotnet format MvcBlog.slnx                         # fix formatting before you commit
dotnet tool restore && dotnet ef migrations add <Name> --project src/MvcBlog.Web --context BlogDbContext --output-dir Migrations/Blog
```

Commits follow [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`,
`refactor:`, `build:`, `ci:`, `chore:`, with `!` for breaking changes). Pull requests are squash-merged.

Before opening a pull request:

- [ ] `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes` pass locally.
- [ ] A security or behaviour change comes with a test that fails without it.
- [ ] No secrets, connection strings or personal data in code, config or test data.
- [ ] README updated if commands, settings or behaviour changed.
