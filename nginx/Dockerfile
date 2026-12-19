FROM node:20-alpine AS frontend-build

WORKDIR /app

ARG VITE_API_URL=
ENV VITE_API_URL=$VITE_API_URL

COPY apps/desktop/package.json apps/desktop/package-lock.json ./
RUN npm ci --ignore-scripts

COPY apps/desktop/ ./
RUN npm run build

FROM nginx:alpine

RUN apk add --no-cache curl

COPY nginx/nginx.conf /etc/nginx/nginx.conf
COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY nginx/denylist.geo /etc/nginx/denylist.geo
COPY nginx/blocklist.geo /etc/nginx/blocklist.geo
COPY nginx/internal_token.inc /etc/nginx/internal_token.inc
COPY nginx/fetch-blocklist.sh /tmp/fetch-blocklist.sh
COPY nginx/docker-entrypoint.d/25-internal-token.sh /docker-entrypoint.d/25-internal-token.sh
COPY --from=frontend-build /app/dist /usr/share/nginx/html

RUN sed -i 's/\r$//' /tmp/fetch-blocklist.sh /docker-entrypoint.d/25-internal-token.sh \
    && chmod +x /tmp/fetch-blocklist.sh /docker-entrypoint.d/25-internal-token.sh \
    && sh /tmp/fetch-blocklist.sh /etc/nginx/blocklist.geo \
    || printf '255.255.255.255 0;\n' > /etc/nginx/blocklist.geo

EXPOSE 80
