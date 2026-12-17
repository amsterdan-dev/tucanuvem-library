FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Pauta.Api/*.csproj src/Pauta.Api/
RUN dotnet restore src/Pauta.Api
COPY src/ src/
RUN dotnet publish src/Pauta.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Pauta.Api.dll"]
