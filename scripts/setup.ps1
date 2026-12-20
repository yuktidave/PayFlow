# One-time setup for PayFlow (Windows PowerShell). Run from the repository root.
$ErrorActionPreference = "Stop"

Write-Host "Checking tools..." -ForegroundColor Cyan
dotnet --version
node --version
npm --version

Write-Host "Installing the EF Core CLI tool (safe to repeat)..." -ForegroundColor Cyan
dotnet tool update --global dotnet-ef 2>$null
if ($LASTEXITCODE -ne 0) { dotnet tool install --global dotnet-ef }

Write-Host "Creating solution..." -ForegroundColor Cyan
if (-not (Test-Path "PayFlow.sln") -and -not (Test-Path "PayFlow.slnx")) {
  dotnet new sln -n PayFlow
  dotnet sln add src/PayFlow.Api/PayFlow.Api.csproj tests/PayFlow.Tests/PayFlow.Tests.csproj
}

Write-Host "Restoring and building backend..." -ForegroundColor Cyan
dotnet build

if (-not (Test-Path "src/PayFlow.Api/Migrations")) {
  Write-Host "Creating the initial EF Core migration..." -ForegroundColor Cyan
  dotnet ef migrations add InitialCreate --project src/PayFlow.Api
}

Write-Host "Running backend tests..." -ForegroundColor Cyan
dotnet test

Write-Host "Installing frontend packages..." -ForegroundColor Cyan
Push-Location payflow-client
npm install
Pop-Location

Write-Host "`nSetup complete. Start the API with:  dotnet run --project src/PayFlow.Api" -ForegroundColor Green
Write-Host "Start the frontend with:             cd payflow-client; npm start" -ForegroundColor Green
