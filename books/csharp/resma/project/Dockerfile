FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS oficina
WORKDIR /work
COPY . .
RUN test -s src/Resma.Web/packages.lock.json && \
    test -s tests/Resma.Tests/packages.lock.json && \
    test -s tests/Resma.Avaliacao/packages.lock.json && \
    dotnet restore Resma.slnx --locked-mode
RUN dotnet build Resma.slnx -c Release --no-restore
RUN dotnet run -c Release --no-build --project tests/Resma.Tests
RUN dotnet publish src/Resma.Web -c Release --no-build -o /saida

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS final
ARG REVISAO=local
LABEL org.opencontainers.image.revision=$REVISAO
ENV ASPNETCORE_ENVIRONMENT=Production
WORKDIR /app
COPY --from=oficina /saida/ ./
RUN touch /app/entrega && mkdir /chaves && chown app:app /chaves
USER app
ENTRYPOINT ["dotnet","Resma.Web.dll"]
