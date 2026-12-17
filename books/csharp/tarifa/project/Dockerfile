FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Tarifa/*.csproj src/Tarifa/
COPY src/Booth/*.csproj src/Booth/
RUN dotnet restore src/Booth
COPY src/Tarifa/*.cs src/Tarifa/
COPY src/Booth/*.cs src/Booth/
RUN dotnet publish src/Booth --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Booth.dll"]
