#!/usr/bin/env bash
# One-time setup for PayFlow (macOS/Linux). Run from the repository root.
set -euo pipefail

dotnet --version && node --version && npm --version

dotnet tool update --global dotnet-ef 2>/dev/null || dotnet tool install --global dotnet-ef
export PATH="$PATH:$HOME/.dotnet/tools"

if [ ! -f PayFlow.sln ] && [ ! -f PayFlow.slnx ]; then
  dotnet new sln -n PayFlow
  dotnet sln add src/PayFlow.Api/PayFlow.Api.csproj tests/PayFlow.Tests/PayFlow.Tests.csproj
fi

dotnet build

if [ ! -d src/PayFlow.Api/Migrations ]; then
  dotnet ef migrations add InitialCreate --project src/PayFlow.Api
fi

dotnet test
(cd payflow-client && npm install)

echo
echo "Setup complete."
echo "Start the API:       dotnet run --project src/PayFlow.Api"
echo "Start the frontend:  cd payflow-client && npm start"
