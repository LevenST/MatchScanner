# Use .NET 8.0 SDK for development environment
FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy

# Install git for LibGit2Sharp dependency
RUN apt-get update && \
    apt-get install -y git && \
    rm -rf /var/lib/apt/lists/*

# Set working directory
WORKDIR /app

# Copy project files
COPY . .

# Restore NuGet packages to ensure all dependencies are available
RUN dotnet restore

# Default to bash shell for development
CMD ["/bin/bash"]