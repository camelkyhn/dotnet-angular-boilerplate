#!/bin/sh
set -eu
printf "Please enter a migration name: "
read -r migrationName
dotnet ef migrations add "$migrationName" --project Boilerplate.Storage --startup-project Boilerplate.WebAPI