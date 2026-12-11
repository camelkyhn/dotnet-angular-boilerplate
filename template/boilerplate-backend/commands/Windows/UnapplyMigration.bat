set /p migrationName=Please enter a migration name to unapply: 
dotnet ef database update %migrationName% --project Boilerplate.Storage --startup-project Boilerplate.WebAPI