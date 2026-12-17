FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Shipping/*.csproj src/Shipping/
RUN dotnet restore src/Shipping
COPY src/Shipping/*.cs src/Shipping/
RUN dotnet publish src/Shipping -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Shipping.dll"]
