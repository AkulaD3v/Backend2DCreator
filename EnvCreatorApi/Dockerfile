# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY EnvCreatorApi.csproj ./EnvCreatorApi/
RUN dotnet restore EnvCreatorApi/EnvCreatorApi.csproj

# Copy remaining files and build
COPY . ./EnvCreatorApi/
WORKDIR /src/EnvCreatorApi
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Expose port
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

# Run the application
ENTRYPOINT ["dotnet", "EnvCreatorApi.dll"]
