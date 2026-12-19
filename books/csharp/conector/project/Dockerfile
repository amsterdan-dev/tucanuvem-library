FROM openapitools/openapi-generator-cli:v7.18.0 AS contratos
COPY contratos /entradas
RUN java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v1.json -g go --additional-properties=packageName=antigo -o /gerados/antigo && \
    java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v2.json -g typescript-fetch --additional-properties=supportsES6=true -o /gerados/novo

FROM golang:1.27.5-bookworm AS caixa
WORKDIR /caixa
COPY --from=contratos /gerados/antigo .
COPY clientes/caixa.go programa/main.go
RUN go mod edit -module=conector.local/antigo && CGO_ENABLED=0 GOPROXY=off go build -o /cliente ./programa

FROM node:26-bookworm-slim AS painel
WORKDIR /painel
RUN npm install --global --ignore-scripts --no-fund --no-audit typescript@5.9.3
COPY --from=contratos /gerados/novo sdk
COPY clientes/painel.ts .
RUN tsc painel.ts --strict --target ES2022 --module commonjs --outDir /js

FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app
COPY --from=caixa /cliente /usr/local/bin/caixa
COPY --from=painel /usr/local/bin/node /usr/local/bin/node
COPY --from=painel /js /js
COPY --from=contratos /gerados /gerados
USER app
WORKDIR /home/app
COPY --chown=app:app Conector.csproj packages.lock.json ./
RUN dotnet restore --locked-mode && node --version
WORKDIR /livro
