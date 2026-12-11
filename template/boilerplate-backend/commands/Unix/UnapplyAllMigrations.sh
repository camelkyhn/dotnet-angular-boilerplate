#!/bin/sh
set -eu
dotnet ef database update 0 --project Boilerplate.Storage --startup-project Boilerplate.WebAPI