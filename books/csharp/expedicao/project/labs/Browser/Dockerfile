FROM node:26-alpine
WORKDIR /lab
RUN apk add --no-cache chromium && npm install --no-audit --no-fund playwright-core@1.66.0
COPY journey.mjs .
USER node
CMD ["node", "journey.mjs"]
