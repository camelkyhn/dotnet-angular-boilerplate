#!/bin/sh
set -eu
printf "Please enter a migration name to unapply: "
read -r migrationName
dotnet ef database update "$migrationName" --project Boilerplate.Storage --startup-project Boilerplate.WebAPI