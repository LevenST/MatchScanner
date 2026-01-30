@echo off
cd CLI
dotnet restore "MatchScanner.csproj"
dotnet build "MatchScanner.csproj"
dotnet run --project "MatchScanner.csproj" --test --auto
