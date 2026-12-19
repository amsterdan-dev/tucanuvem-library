FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Api -c Release -o /out/api \
    && dotnet publish src/Lote -c Release -o /out/lote

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS base
WORKDIR /app
RUN mkdir /dados && chown "$APP_UID" /dados
ENV ArquivoReembolsos=/dados/ensaio.db

FROM base AS client
RUN apt-get update && apt-get install -y --no-install-recommends curl jq sqlite3 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/lote .
COPY scripts/rede.sh .
USER $APP_UID
ENTRYPOINT ["bash", "rede.sh"]

FROM base AS api
COPY --from=build /out/api .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
