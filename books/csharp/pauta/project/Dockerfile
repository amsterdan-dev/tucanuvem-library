FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Pauta.Api/*.csproj src/Pauta.Api/
RUN dotnet restore src/Pauta.Api
COPY src/Pauta.Api/*.cs src/Pauta.Api/
RUN dotnet publish src/Pauta.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Pauta.Api.dll"]
