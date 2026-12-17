FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Estoque/*.csproj src/Estoque/
RUN dotnet restore src/Estoque
COPY src/Estoque/*.cs src/Estoque/
COPY src/Estoque/Migrations/*.cs src/Estoque/Migrations/
RUN dotnet publish src/Estoque -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Estoque.dll"]
