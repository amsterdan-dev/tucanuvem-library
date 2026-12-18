FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS sdk
FROM mcr.microsoft.com/playwright:v1.66.0-noble
COPY --from=sdk /usr/share/dotnet /usr/share/dotnet
ENV PATH="/usr/share/dotnet:${PATH}" DOTNET_ROOT=/usr/share/dotnet \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 \
    NODE_PATH=/opt/sonda/node_modules HOME=/tmp
RUN npm install --prefix /opt/sonda --no-audit --no-fund playwright@1.66.0 \
 && apt-get update \
 && apt-get install -y --no-install-recommends iproute2 bind9-dnsutils bind9 python3 \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /work
USER 1000:1000
