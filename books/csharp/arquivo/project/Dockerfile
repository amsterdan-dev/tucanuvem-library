FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Arquivo/*.csproj src/Arquivo/
RUN dotnet restore src/Arquivo
COPY src/Arquivo/*.cs src/Arquivo/
RUN dotnet publish src/Arquivo --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Arquivo.dll"]
