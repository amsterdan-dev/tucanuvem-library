FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS compilar
WORKDIR /src
COPY Virada/Virada.csproj Virada/packages.lock.json Virada/
RUN dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
COPY Virada/*.cs Virada/
ARG REVISAO
RUN test -n "$REVISAO" && dotnet publish Virada -c Release --no-restore \
    -warnaserror -p:InformationalVersion="$REVISAO" -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
ARG REVISAO
LABEL org.opencontainers.image.revision=$REVISAO
COPY --from=compilar /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Virada.dll"]
CMD ["servir"]
