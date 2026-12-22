# Ingredient Checker - Web Admin

ASP.NET Core MVC (.NET 10) application using SQL Server and EF Core. The admin site and the existing health endpoint run in the same project. JWT authentication and Swagger are intentionally left for the later mobile/API integration phase.

## Database setup

1. Start SQL Server or LocalDB.
2. On a fresh database, open `ingredient_checker.sql` in SSMS and execute it once. It creates the 23 MVP tables and reference data; it is not a repeatable migration script. The current development LocalDB already has `IngredientCheckerDb` initialized, so do not execute it again here.
   If running the script with `sqlcmd.exe`, use UTF-8 input explicitly:

   ```powershell
   sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -i ".\ingredient_checker.sql"
   ```
3. If needed, override `ConnectionStrings:DefaultConnection` using .NET configuration or an environment variable:

   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Server=.;Database=IngredientCheckerDb;Trusted_Connection=True;TrustServerCertificate=True"
   ```

4. Configure bootstrap account credentials as environment variables before the first run. Passwords are BCrypt-hashed; existing accounts are never overwritten.

   ```powershell
   $securePassword = Read-Host "Initial admin password" -AsSecureString
   $plainPassword = [System.Net.NetworkCredential]::new("", $securePassword).Password
   $env:BootstrapUsers__AdminName = "Administrator"
   $env:BootstrapUsers__AdminEmail = "admin@example.local"
   $env:BootstrapUsers__AdminPassword = $plainPassword
   dotnet run
   ```

   To bootstrap an expert at the same time, set `BootstrapUsers__ExpertName`, `BootstrapUsers__ExpertEmail`, and `BootstrapUsers__ExpertPassword` too. Stop the app after the first bootstrap and clear the process environment variables with `Remove-Item Env:BootstrapUsers__AdminPassword, Env:BootstrapUsers__ExpertPassword -ErrorAction SilentlyContinue; $plainPassword = $null; $securePassword.Dispose()`. Do not put these credentials in source control or committed settings files.

   Bootstrap runs only when a configured email and password are present, and only inserts accounts that do not already exist. Remove the password variables after bootstrapping.

## Run

From the project directory:

```powershell
dotnet restore
dotnet run
```

Open the HTTPS URL printed by ASP.NET Core. Sign in at `/login`.

## Current admin features

- Cookie authentication, role authorization, antiforgery protection, and access-denied handling.
- Product and ingredient CRUD, category/allergy/warning-target catalogs, aliases, allergy-to-ingredient mappings, warning rules, and role-based account controls.
- Contribution review with private image serving from `App_Data/private_uploads`.
- Ingredient normalization, OCR text splitting, exact/fuzzy matching, cross-warning extraction, and an internal analysis page.
- SQL Server schema script with 23 tables and starter lookup data.
