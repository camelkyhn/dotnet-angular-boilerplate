#!/bin/sh
set -eu
dotnet ef database update --project Boilerplate.Storage --startup-project Boilerplate.WebAPI