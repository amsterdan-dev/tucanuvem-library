FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app PATH="/home/app/tools:${PATH}"
USER app
WORKDIR /home/app
RUN for tool in dotnet-counters dotnet-trace dotnet-dump; do dotnet tool install --tool-path /home/app/tools "$tool" --version 10.0.750501 || exit 1; done
COPY --chown=app:app Esteira.csproj packages.lock.json ./
RUN dotnet restore --locked-mode && mkdir -p /home/app/dados
WORKDIR /livro
