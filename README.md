# aspnetcore-mvc-blog

[![CI](https://github.com/Audacity01/aspnetcore-mvc-blog/actions/workflows/ci.yml/badge.svg)](https://github.com/Audacity01/aspnetcore-mvc-blog/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)

A small ASP.NET Core MVC blog (posts, tags, comments, likes, three roles) that I hardened and made ready for Azure:
every security fix comes with a test, and a CI-validated Bicep template hosts it on App Service with managed identity
and no stored passwords.

> **Status and provenance.** Started in March 2024 as a take-home task (the "Aracan blog website" task), built by
> following Sameer Raina's "Bloggie" ASP.NET Core MVC tutorial. Reworked in December 2026: .NET 10, a security pass
> with tests for each fix, Docker, OpenTelemetry and Bicep. The original design (MVC controllers, repositories, a
> separate Identity context) is kept on purpose, so the changes stay easy to compare.

## What it does

| Home page | Post with likes and comments |
|---|---|
| ![Home page with three posts](docs/images/home.webp) | ![A post with its like button and a comment](docs/images/post.webp) |

| Post editor (Quill, image upload) | User management (SuperAdmin only) |
|---|---|
| ![The post editor](docs/images/editor.webp) | ![The users page](docs/images/admin-users.webp) |

- Readers browse published posts; registered users comment and like (and unlike).
- Admins write posts in a rich-text editor, upload images, manage tags and hide drafts.
- The SuperAdmin creates and deletes accounts and decides who is an Admin.
- Images live on local disk or in a private Azure Blob container and are served through the app.
- Traces, metrics and logs go to the Aspire dashboard locally and to Application Insights on Azure.

## Quick start

Needs Docker only. Copy the example settings, choose the two passwords in `.env`, then start the stack:

```bash
cp .env.example .env        # set MSSQL_SA_PASSWORD and SUPERADMIN_PASSWORD
docker compose up --build
```

Open <http://localhost:8080> and log in with `SUPERADMIN_EMAIL` and `SUPERADMIN_PASSWORD`. Traces are at
<http://localhost:18888>. CI runs the same `docker compose up` and waits for `/health/ready`.

To run the app from source against the same SQL Server container (.NET 10 SDK):

```bash
docker compose up -d sqlserver aspire-dashboard
dotnet user-secrets --project src/MvcBlog.Web set "ConnectionStrings:BlogDb" "Server=127.0.0.1,14330;Database=MvcBlog;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=true"
dotnet user-secrets --project src/MvcBlog.Web set "Seed:SuperAdmin:Email" "admin@example.com"
dotnet user-secrets --project src/MvcBlog.Web set "Seed:SuperAdmin:Password" "<a password>"
dotnet run --project src/MvcBlog.Web --launch-profile http    # http://localhost:5080, migrates on start
```

The launch profile sends telemetry to the dashboard's OTLP port (`127.0.0.1:4317`), so traces show up at
<http://localhost:18888> here too.

## Roles and permissions

| Action | Anonymous | User | Admin | SuperAdmin |
|---|:-:|:-:|:-:|:-:|
| Read published posts | yes | yes | yes | yes |
| Read hidden (draft) posts | | | yes | yes |
| Comment, like and unlike | | yes | yes | yes |
| Write, edit and delete posts and tags, upload images | | | yes | yes |
| Create and delete accounts, grant the Admin role | | | | yes |

Registering gives the User role. The SuperAdmin is created at startup from configuration (there is no built-in
account) and holds all three roles. Admin pages use the `ManageContent` policy; user management uses `ManageUsers`.

## Architecture

```mermaid
flowchart LR
    browser["Browser"] -->|"HTTPS, cookie auth, antiforgery"| app["ASP.NET Core MVC app<br/>App Service or container"]
    app -->|"EF Core: BlogDbContext, AuthDbContext"| sql[("SQL Server 2022 / Azure SQL")]
    app -->|"IImageStorage"| store["LocalDisk (default)<br/>or Azure Blob via managed identity"]
    app -->|"OTLP"| dashboard["Aspire dashboard (local)"]
    app -->|"Azure Monitor exporter"| insights["Application Insights (Azure)"]
    vault["Key Vault"] -.->|"Key Vault reference"| app
```

One page view in the Aspire dashboard (compose stack): the request and the SQL queries behind it.

![A request trace in the Aspire dashboard with its SQL spans](docs/images/aspire-trace.webp)

```mermaid
erDiagram
    BlogPost ||--o{ BlogPostComment : has
    BlogPost ||--o{ BlogPostLike : has
    BlogPost }o--o{ Tag : "BlogPostTags"
    AspNetUsers ||..o{ BlogPostComment : "writes (no FK, separate context)"
    AspNetUsers ||..o{ BlogPostLike : "gives (no FK, separate context)"
    BlogPost {
        guid Id PK
        string UrlHandle UK
        string Heading
        string Content "sanitized HTML"
        bool Visible
        datetime PublishedDate
    }
    BlogPostLike {
        guid Id PK
        guid BlogPostId FK "unique with UserId"
        guid UserId
    }
    BlogPostComment {
        guid Id PK
        guid BlogPostId FK
        guid UserId
        string Description
        datetime DateAdded "UTC"
    }
    Tag {
        guid Id PK
        string Name UK
        string DisplayName
    }
```

Code map: `src/MvcBlog.Web` (controllers, repositories, `Storage/`, `Observability/`, `Security/`),
`tests/MvcBlog.Web.Tests` (unit, no Docker), `tests/MvcBlog.Web.IntegrationTests` (the real app against SQL Server
in Testcontainers), `infra/` (Bicep).

## Security hardening (2026)

Each row is a problem in the 2024 code, the fix, and the tests that fail without the fix.

| 2024 problem | Fix | Tests |
|---|---|---|
| Connection string, Cloudinary key and secret, and the SuperAdmin password committed | Settings from user-secrets, environment variables or Key Vault, validated at startup; admin seeded only from configuration, and an account someone registered with the seed e-mail is not promoted | `OptionsValidationTests`, `AccountTests.The_super_admin_is_seeded_from_configuration_with_every_role`, `...A_registered_account_with_the_seed_email_is_not_made_super_admin` |
| Image upload open to anyone, any file type | `ManageContent` policy, type from the file signature (no SVG), size limit, generated file names | `SecurityTests.Anonymous_users_cannot_upload_images`, `SecurityTests.Readers_cannot_open_admin_pages_or_upload`, `UploadTests`, `ImageUploadValidatorTests` |
| Likes accepted from anonymous users, user id taken from the request body, no unlike, duplicates possible | `[Authorize]`, user id from the auth cookie, `DELETE` to unlike, unique index on (post, user) | `LikeAndCommentTests.A_user_likes_a_post_once_and_can_unlike_it`, `...whatever_the_body_says`, `...one_like_per_user_and_post` |
| Open redirect after login (`Redirect(returnUrl)`) | `Url.IsLocalUrl` and `LocalRedirect` | `SecurityTests.Login_ignores_return_urls_that_leave_the_site` (3 cases) |
| No CSRF protection; logout and deletes reachable by GET | Global `AutoValidateAntiforgeryToken`, `X-CSRF-TOKEN` header for `fetch()`, POST-only logout and delete | `SecurityTests.Form_posts_without_an_antiforgery_token_are_rejected`, `...Api_calls_without_the_antiforgery_header...`, `...Delete_and_logout_do_not_accept_get` |
| Any Admin could create accounts and, with a crafted form, other Admins | User management needs the SuperAdmin-only `ManageUsers` policy; SuperAdmin accounts cannot be deleted | `SecurityTests.Admins_cannot_manage_users_but_the_super_admin_can`, `UserManagementTests` |
| Stored XSS: post HTML rendered as-is | HtmlSanitizer allow-list (tags, schemes, Quill classes) before saving | `PostTests.Post_content_is_sanitized_before_it_is_stored`, `PostContentSanitizerTests` |
| Unlicensed editor loaded from a CDN `@latest` URL | Quill 2.0.3, pinned, loaded with Subresource Integrity; Content-Security-Policy and other headers | `SecurityTests.Pages_send_security_headers` |
| The `Visible` flag was ignored | Hidden posts return 404 except to admins and are left out of lists and likes | `PostTests.Hidden_posts_are_visible_only_to_admins`, `LikeAndCommentTests.Hidden_posts_cannot_be_liked` |
| No validation; one user lookup per comment | DataAnnotations and `ModelState` everywhere, Identity errors shown in forms, unique URL handles and tag names; one query for all comment authors | `AccountTests`, `PostTests.Url_handles_must_be_unique`, `PostTests.Tag_names_must_be_unique_but_a_tag_can_keep_its_own_name`, `LikeAndCommentTests.Empty_comments_are_rejected` |
| (new endpoint) serving stored images | Only names the app generated are served, so no path traversal | `UploadTests.Media_only_serves_stored_images`, `ImageNamesTests` |

## Design decisions

- **Fix the tutorial design, don't replace it.** Keeping MVC, the repositories and the separate Identity context makes
  the security work easy to review. The cost: comments and likes have no foreign key to users, so author names come
  from one batched query, and deleted users show as "[deleted user]".
- **Images go through the app, not public blob URLs.** The container stays private and the app reads it with its
  managed identity; no SAS tokens to manage. The trade-off is bandwidth through the app; a CDN would be the next step.
- **Fail at startup, not at the first request.** Options are validated with `ValidateOnStart` and there are no
  credential defaults, so a missing connection string or a half-set admin seed stops the app with a clear message.
- **Integration tests on real SQL Server.** Unique indexes, cascades and migrations are SQL Server behaviour, so the
  tests use Testcontainers instead of an in-memory provider. It needs Docker and takes a minute or two.
- **Azure without a running bill.** Managed identity for SQL and Blob, Key Vault references for the one secret,
  serverless SQL that can pause (Always On is off so nothing keeps it awake). The template is validated in CI;
  I don't keep a live deployment.

## Testing and quality

```bash
dotnet test --solution MvcBlog.slnx               # all tests; the integration tests need Docker
dotnet test --project tests/MvcBlog.Web.Tests     # unit tests only, no Docker
dotnet format MvcBlog.slnx --verify-no-changes    # formatting and code style
```

135 tests: 70 unit tests and 65 integration tests that run the real `Program.cs` through `WebApplicationFactory`
against SQL Server 2022 in a container. Coverage is collected with coverlet and summarised on every CI run.

CI ([ci.yml](.github/workflows/ci.yml)) runs on pushes to `main` and on pull requests and fails on: tracked build
output, formatting or code-style drift, any compiler or analyzer warning (`TreatWarningsAsErrors`,
`AnalysisLevel latest-recommended`), known-vulnerable NuGet packages (including transitive ones), failing tests,
Bicep build or lint errors and warnings, and a compose stack that does not become ready or runs as root.
Dependabot keeps NuGet packages, actions and images current; CodeQL runs through GitHub's default setup.

## Configuration

`appsettings.json` holds no secrets. Locally use user-secrets or `.env` (compose); on Azure, app settings and Key
Vault references. Environment variable names use `__` for nesting.

| Setting | Purpose | Default |
|---|---|---|
| `ConnectionStrings__BlogDb` | SQL Server or Azure SQL. On Azure it uses `Authentication=Active Directory Default` (no password). | required |
| `Database__MigrateOnStartup` | Apply EF Core migrations at startup | `false` (`true` in Development and compose) |
| `Seed__SuperAdmin__Email`, `Seed__SuperAdmin__Password` | First SuperAdmin, created if missing; the password is required when the e-mail is set | not set: no account |
| `Storage__Provider` | `LocalDisk` or `AzureBlob` | `LocalDisk` |
| `Storage__MaxUploadBytes` | Upload limit (ceiling 10 MB) | `2097152` |
| `Storage__LocalDisk__RootPath` | Upload folder, relative to the content root | `App_Data/uploads` |
| `Storage__AzureBlob__ServiceUri` | Blob endpoint, used with `DefaultAzureCredential` (managed identity, or your `az login` locally) | not set |
| `Storage__AzureBlob__ConnectionString` | Alternative for a local emulator or a test account | not set |
| `Storage__AzureBlob__ContainerName` | Blob container | `images` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Turns on the OTLP exporter (the Aspire dashboard in compose) | off |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Turns on the Azure Monitor exporter | off |

## Run on Azure (validated, not continuously deployed)

[`infra/main.bicep`](infra/main.bicep) creates a Linux App Service plan (B1) and Web App with a system-assigned
managed identity, Azure SQL serverless with Microsoft Entra-only authentication, a Storage account (shared keys and
public access off) with a private `images` container, Key Vault (RBAC), and Log Analytics with Application Insights.
The identity gets Storage Blob Data Contributor on the container and Key Vault Secrets User on the vault, nothing
more. CI builds and lints the template on every run; it has not been deployed from this repository.

```bash
az group create --name rg-mvcblog --location westeurope
az deployment group create --resource-group rg-mvcblog --parameters infra/main.bicepparam \
  --parameters sqlAdminLogin='<Entra group name>' sqlAdminObjectId='<group object id>'
```

Then, once per environment:

1. As the Entra SQL admin, let the app's identity in (the deployment outputs `webAppName`):
   `CREATE USER [<webAppName>] FROM EXTERNAL PROVIDER;` and add it to `db_datareader`, `db_datawriter` and
   `db_ddladmin` (the last one because the app applies migrations at startup).
2. Store the first SuperAdmin password: `az keyvault secret set --vault-name <keyVaultName> --name seed-superadmin-password --value '<password>'`
   (this needs the Key Vault Secrets Officer role), then redeploy with `superAdminEmail='<you@example.com>'`.
3. Publish: `dotnet publish src/MvcBlog.Web -c Release -o publish`, zip the folder and run
   `az webapp deploy --resource-group rg-mvcblog --name <webAppName> --src-path app.zip --type zip`.

Cost notes: the B1 plan is billed while it exists; the serverless database bills compute only while active and
pauses after an idle hour, so the first request after a pause is slow. Check the Azure pricing calculator for your
region.

## Limitations and roadmap

- No deployment pipeline: the Bicep template is validated, not deployed (an OIDC `workflow_dispatch` deploy is the
  natural next step).
- Data Protection keys are not persisted in the container, so a restarted container signs everyone out (App Service
  persists them).
- The 2024 migrations were squashed; a database created by the 2024 version has to be recreated.
- No pagination, search, e-mail confirmation or password reset; images are not resized.
- Registration is open and has no rate limit or CAPTCHA; sign-in is limited only by Identity's lockout (five failed
  attempts lock the account for five minutes).
- The SQL firewall allows Azure services; a private endpoint with VNet integration would be stricter.
- The Azure Blob provider is unit-tested against fakes of the Azure SDK clients; compose uses the local-disk provider.

## License and credits

[MIT](LICENSE) © 2026 Vaibhav Joshi.

- Built in 2024 by following Sameer Raina's "Bloggie" ASP.NET Core MVC tutorial, for the "Aracan blog website" task.
- Front-end libraries: Bootstrap and Bootstrap Icons (MIT), jQuery, jQuery Validation and jQuery Validation
  Unobtrusive (MIT), Quill (BSD-3-Clause). Server: HtmlSanitizer (MIT), OpenTelemetry .NET (Apache-2.0).
- Security issues: see [SECURITY.md](SECURITY.md). Contributing: see [CONTRIBUTING.md](CONTRIBUTING.md).
