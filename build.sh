#!/usr/bin/env bash
set -euo pipefail
dotnet restore Angol.sln
dotnet build Angol.sln -c Release --no-restore
dotnet test tests/Angol.Tests -f net10.0 -c Release --no-build
dotnet run --project examples/ParseAndQuery -f net10.0 -c Release
