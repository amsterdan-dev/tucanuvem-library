FROM mcr.microsoft.com/playwright:v1.66.0-noble
WORKDIR /prova
COPY package*.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY navegador.mjs ./
ENTRYPOINT ["node", "/prova/navegador.mjs"]
