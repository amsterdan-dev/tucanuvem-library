FROM node:26-alpine
WORKDIR /lab
RUN apk add --no-cache chromium && npm install --no-audit --no-fund \
    openid-client@6.9.1 playwright-core@1.66.0
COPY *.mjs .
USER node
CMD ["node", "matrix.mjs"]
