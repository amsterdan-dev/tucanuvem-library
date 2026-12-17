FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Provedor -c Release -o /out/api \
    && dotnet publish src/Central -c Release -o /out/central

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS base
WORKDIR /app
RUN mkdir /dados && chown "$APP_UID" /dados
ENV ArquivoAvisos=/dados/ensaio.db

FROM base AS client
RUN apt-get update && apt-get install -y --no-install-recommends curl jq \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/central .
COPY scripts/rede.sh .
USER $APP_UID
ENTRYPOINT ["bash", "rede.sh"]

FROM base AS api
COPY --from=build /out/api .
USER $APP_UID
ENTRYPOINT ["dotnet", "Provedor.dll"]
