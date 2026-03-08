# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy only the main project files (exclude tests)
COPY EnvCreatorApi/EnvCreatorApi.csproj ./EnvCreatorApi/
RUN dotnet restore EnvCreatorApi/EnvCreatorApi.csproj

# Copy only the main project files
COPY EnvCreatorApi/Controllers ./EnvCreatorApi/Controllers/
COPY EnvCreatorApi/Data ./EnvCreatorApi/Data/
COPY EnvCreatorApi/DTOs ./EnvCreatorApi/DTOs/
COPY EnvCreatorApi/Models ./EnvCreatorApi/Models/
COPY EnvCreatorApi/Migrations ./EnvCreatorApi/Migrations/
COPY EnvCreatorApi/Program.cs ./EnvCreatorApi/
COPY EnvCreatorApi/appsettings.json ./EnvCreatorApi/
COPY EnvCreatorApi/appsettings.Development.json ./EnvCreatorApi/

WORKDIR /src/EnvCreatorApi
RUN dotnet build EnvCreatorApi.csproj -c Release --no-restore
RUN dotnet publish EnvCreatorApi.csproj -c Release -o /app/publish --no-build

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Expose port
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

# Runtime environment variables for secrets (set these in Render dashboard)
ENV Jwt__Key=${Jwt__Key}
ENV ConnectionStrings__DefaultConnection=${ConnectionStrings__DefaultConnection}

# Run the application
ENTRYPOINT ["dotnet", "EnvCreatorApi.dll"]
