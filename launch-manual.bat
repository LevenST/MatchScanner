@echo off
cd CLI
dotnet restore "MatchScanner.csproj"
dotnet build "MatchScanner.csproj"
set /p siteDataUrl="Enter the site data URL: "
dotnet run --project "MatchScanner.csproj" -- --site-data-url "%siteDataUrl%"
pause
