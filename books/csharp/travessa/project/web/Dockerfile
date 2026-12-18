FROM node:26.14.0-alpine AS build
WORKDIR /web
COPY package*.json ./
RUN npm ci --no-audit --no-fund
COPY . .
RUN npm run build && npm run check
FROM node:26.14.0-alpine
WORKDIR /app
COPY --from=build /web/.output ./.output
ARG REVISAO=local
ENV REVISAO=$REVISAO NODE_ENV=production HOST=0.0.0.0 PORT=3000
USER node
CMD ["node",".output/server/index.mjs"]
