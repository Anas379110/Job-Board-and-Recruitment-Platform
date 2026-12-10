# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY JobBoard.sln .
COPY src/JobBoard.Api/JobBoard.Api.csproj src/JobBoard.Api/
COPY tests/JobBoard.Tests/JobBoard.Tests.csproj tests/JobBoard.Tests/
RUN dotnet restore
COPY . .
RUN dotnet publish src/JobBoard.Api/JobBoard.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "JobBoard.Api.dll"]
