FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Freight/*.csproj src/Freight/
COPY src/Desk/*.csproj src/Desk/
RUN dotnet restore src/Desk
COPY src/Freight/*.cs src/Freight/
COPY src/Desk/*.cs src/Desk/
RUN dotnet publish src/Desk --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Desk.dll"]
