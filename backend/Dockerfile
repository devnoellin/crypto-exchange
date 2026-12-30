FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY CryptoExchange.sln ./
COPY src/CryptoExchange.Domain/CryptoExchange.Domain.csproj src/CryptoExchange.Domain/
COPY src/CryptoExchange.Application/CryptoExchange.Application.csproj src/CryptoExchange.Application/
COPY src/CryptoExchange.Infrastructure/CryptoExchange.Infrastructure.csproj src/CryptoExchange.Infrastructure/
COPY src/CryptoExchange.Api/CryptoExchange.Api.csproj src/CryptoExchange.Api/

RUN dotnet restore src/CryptoExchange.Api/CryptoExchange.Api.csproj

COPY src/ src/
RUN dotnet publish src/CryptoExchange.Api/CryptoExchange.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish ./
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=15s --retries=3 \
    CMD curl -fsS http://127.0.0.1:8080/api/v1/health || exit 1

ENTRYPOINT ["dotnet", "CryptoExchange.Api.dll"]
