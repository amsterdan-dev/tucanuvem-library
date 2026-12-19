FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS dev
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /livro
COPY --chown=app:app Cofre.csproj packages.lock.json /tmp/cache/
USER app
RUN dotnet restore --locked-mode /tmp/cache/Cofre.csproj
FROM dev AS build
COPY . .
RUN bash montar 10 && dotnet publish /tmp/cofre -o /tmp/saida --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS execucao
COPY --from=build /tmp/saida /app
WORKDIR /app
USER app
ENTRYPOINT ["dotnet", "Cofre.dll"]
