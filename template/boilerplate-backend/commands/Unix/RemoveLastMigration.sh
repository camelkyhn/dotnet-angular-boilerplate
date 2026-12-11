#!/bin/sh
set -eu
dotnet ef migrations remove --project Boilerplate.Storage --startup-project Boilerplate.WebAPI