# syntax=docker/dockerfile:1.6

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json ./
COPY LinkShortener.sln ./
COPY src/LinkShortener.Domain/LinkShortener.Domain.csproj          src/LinkShortener.Domain/
COPY src/LinkShortener.Application/LinkShortener.Application.csproj src/LinkShortener.Application/
COPY src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj src/LinkShortener.Infrastructure/
COPY src/LinkShortener.API/LinkShortener.API.csproj                 src/LinkShortener.API/
COPY src/LinkShortener.Tests/LinkShortener.Tests.csproj             src/LinkShortener.Tests/

RUN dotnet restore src/LinkShortener.API/LinkShortener.API.csproj

COPY src/ ./src/

RUN dotnet publish src/LinkShortener.API/LinkShortener.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true

USER app

ENTRYPOINT ["dotnet", "LinkShortener.API.dll"]
