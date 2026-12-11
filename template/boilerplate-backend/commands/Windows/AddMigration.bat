set /p migrationName=Please enter a migration name: 
dotnet ef migrations add %migrationName% --project Boilerplate.Storage --startup-project Boilerplate.WebAPI