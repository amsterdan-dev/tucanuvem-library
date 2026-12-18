FROM mcr.microsoft.com/playwright:v1.66.0-noble
RUN npm install --prefix /opt/capas --no-audit --no-fund playwright@1.66.0 @fontsource-variable/manrope@5.3.2
ENV NODE_PATH=/opt/capas/node_modules HOME=/tmp
WORKDIR /acervo
USER 1000:1000
ENTRYPOINT ["node", "docs/capas/compor.cjs"]
