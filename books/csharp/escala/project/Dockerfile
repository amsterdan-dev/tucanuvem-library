FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Escala/Escala.csproj Escala/
RUN dotnet restore Escala
COPY db/ db/
COPY Escala/ Escala/
RUN dotnet publish Escala -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet","Escala.dll","api"]
