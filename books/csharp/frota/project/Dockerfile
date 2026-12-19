FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS fonte
WORKDIR /src
COPY Frota.csproj packages.lock.json Program.cs ./
RUN dotnet restore --locked-mode && dotnet publish --no-restore -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS produto
COPY --from=fonte /app /app
FROM rancher/mirrored-pause:3.6@sha256:74c4244427b7312c5b901fe0f67cbc53683d06f4f24c6faee65d4182bf0fa893 AS pausa
FROM rancher/k3s:v1.36.7-k3s1@sha256:554a006738a9a290295ac4bcd3c14ec850e75da3bec7b112da4131d5f9ab202f AS k3s

FROM fonte AS imagens
ARG TARGETARCH
COPY --from=produto / /raiz/
COPY --from=pausa /pause /minimo/pause
COPY empacotar ./
RUN mkdir -p /imagens && \
    bash empacotar /raiz estudo/frota:1 '["/usr/bin/dotnet","/app/Frota.dll"]' 1654 && \
    bash empacotar /minimo rancher/mirrored-pause:3.6 '["/pause"]' 65535

FROM k3s AS estacao
COPY --from=imagens /imagens/ /var/lib/rancher/k3s/agent/images/

FROM fonte AS dev
COPY --from=k3s /bin/k3s /usr/local/bin/kubectl
ENV HOME=/home/app DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
USER app
WORKDIR /livro
