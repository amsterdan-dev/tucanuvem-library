FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Patio.csproj packages.lock.json ./
RUN dotnet restore --locked-mode -p:NuGetAuditMode=all -warnaserror
COPY *.cs ./
RUN dotnet publish -c Release --no-restore -warnaserror -o /saida
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /saida .
ARG REVISAO=local
ENV REVISAO=$REVISAO
USER $APP_UID
ENTRYPOINT ["dotnet","Patio.dll"]
