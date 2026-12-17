FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Orcamentos/*.csproj src/Orcamentos/
COPY src/Execucao/*.csproj src/Execucao/
COPY src/Aplicacao/*.csproj src/Aplicacao/
COPY src/Dados/*.csproj src/Dados/
COPY src/Api/*.csproj src/Api/
RUN dotnet restore src/Api
COPY src/Orcamentos/*.cs src/Orcamentos/
COPY src/Execucao/*.cs src/Execucao/
COPY src/Aplicacao/*.cs src/Aplicacao/
COPY src/Dados/*.cs src/Dados/
COPY src/Api/*.cs src/Api/
RUN dotnet publish src/Api --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
