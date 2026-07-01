# LibraryVS (temporary access: https://libraryvs.runasp.net/)

## Project purpose
LibraryVS is an experimental library management web app built with ASP.NET Core and Razor Pages + MVC. It is designed to manage a small library catalog, track physical copies, and support circulation flows (checkout/return) with role-based access.

## Features
- Authentication and authorization with ASP.NET Core Identity
- Role model:
  - `Librarian`
  - `Patron`
- Default registration flow assigns new users to `Patron`
- Configurable seed users (admin + patron)
- Book catalog with search by title, author, ISBN, category, and publisher
- RAG-assisted semantic ranking for book search queries
- Copy-level circulation tracking (each physical copy tracked individually)
- Checkout and return workflows
- Soft-delete for books, copies, and users
- User management pages for librarians:
  - Users list with paging/search
  - Edit profile + role
  - Soft delete + restore
- Admin audit trail for user edit/delete/restore actions

## Tech stack
- .NET 10
- ASP.NET Core (Razor Pages + MVC)
- ASP.NET Core Identity
- Entity Framework Core 10
- SQLite
- OpenRouter embeddings API for semantic RAG ranking
- Bootstrap (UI)

## How to run
### Prerequisites
- .NET SDK 10

### Run locally
1. Restore and build:
   - `dotnet restore`
   - `dotnet build`
2. Run the app:
   - `dotnet run --project LibraryValsoft.csproj`
3. Open the URL shown in the console.

The app applies EF Core migrations on startup.

## How to seed
There are two seed paths:

1. **Catalog seed** (books/copies)
   - Always runs on startup via `BookSeedData.SeedAsync(...)`.

2. **Identity seed** (roles + demo users)
   - Controlled by either:
     - `SeedAdmin:Enabled=true` in configuration, or
     - environment variable `SEED_ADMIN=true`

### Seeded roles
- `Librarian`
- `Patron`

### Seeded users (default values)
- Librarian: `admin@library.local` / `Pass123`
- Patron: `user@library.local` / `Pass123`

> Update credentials before sharing environments.

## Email status (experimental)
This project is experimental and does **not** have a real email sender configured yet. Identity pages surface confirmation links directly in the UI during registration flows.

## RAG feature
### What it does
When a query is provided on `/Books/Index`, the app:
1. Gets normal text matches (title/author/ISBN/category/publisher).
2. Builds semantic documents from book metadata.
3. Calls OpenRouter embeddings API.
4. Ranks books by cosine similarity to the query.
5. Merges semantic ranking with text matches.

If OpenRouter config is missing or unavailable, the app falls back to regular search and shows a warning.

### Configuration
Configure `OpenRouter` settings (`ApiKey`, `EmbeddingModel`) via configuration or user secrets.

Example (user secrets):
- `dotnet user-secrets set "OpenRouter:ApiKey" "<your-api-key>"`
- `dotnet user-secrets set "OpenRouter:EmbeddingModel" "nvidia/llama-nemotron-embed-vl-1b-v2:free"`

### How to use (examples)
Open the Books page and search with natural language in the `q` parameter:
- `/Books/Index?q=books about clean code in csharp`
- `/Books/Index?q=beginner friendly database design`
- `/Books/Index?q=practical software architecture patterns`

You can also combine filters:
- `/Books/Index?q=machine learning&author=Andrew Ng`
- `/Books/Index?q=distributed systems&category=Computer Science`

## User roles and capacities
### Librarian
- Access librarian dashboard metrics (books, copies, active loans)
- Add/edit/manage books
- Soft-delete and restore books/copies (with active-loan safeguards)
- View full copy and loan details
- Manage users (list, search, edit profile/role, soft-delete, restore)
- View all circulation activity

### Patron
- Register and sign in
- Search the catalog (with semantic RAG ranking when enabled)
- View book details and availability
- Check out available copies
- Return their own active loans
- View only their own active loans and patron dashboard summaries

## Troubleshooting
### Database file or migration issues
- Symptom: startup fails, missing tables, or unexpected empty data.
- Checks:
  - Verify `ConnectionStrings:DefaultConnection` in `appsettings.json`.
  - Ensure the app has write access to the workspace folder for `libraryvalsoft.db`.
  - Delete local DB files (`libraryvalsoft.db`, `*.db-shm`, `*.db-wal`) only if you want a clean reset.
- Fix:
  - Run `dotnet build` and start the app again so migrations apply on startup.

### Seed users or roles not appearing
- Symptom: `Librarian`/`Patron` roles or demo users are missing.
- Checks:
  - Confirm `SeedAdmin:Enabled` is `true` in config, or set `SEED_ADMIN=true`.
  - Confirm app startup completed without migration errors.
- Fix:
  - Restart the app after enabling seed settings.

### Cannot sign in with seeded credentials
- Symptom: login fails for seeded admin/patron.
- Checks:
  - Use the configured values under `SeedAdmin` (email + password).
  - Ensure you are using the seeded email as login.
- Fix:
  - Restart once with seeding enabled to re-apply seeded password setup.

### RAG semantic search not active
- Symptom: warning banner appears and only regular search is used.
- Checks:
  - Set valid `OpenRouter:ApiKey`.
  - Set `OpenRouter:EmbeddingModel` to an embeddings model (not a chat-only model).
- Fix:
  - Configure values via user secrets, then restart app.

### Registration email confirmation confusion
- Symptom: no real email is received.
- Cause:
  - This project is experimental and does not use a real SMTP/email sender.
- Expected behavior:
  - Confirmation links are shown in the UI flow during registration/confirmation pages.
