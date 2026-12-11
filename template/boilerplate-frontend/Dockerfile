FROM node:24.23.0-alpine AS build
ARG BUILD_CONFIGURATION=production
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci --ignore-scripts
COPY . .
RUN node scripts/tabler-icons.mjs --check && npx ng build --configuration $BUILD_CONFIGURATION
RUN find dist/browser -type f \( -name '*.js' -o -name '*.css' -o -name '*.html' -o -name '*.svg' -o -name '*.ico' -o -name '*.json' \) ! -name 'app-config.json' -exec gzip -9 -k {} +

FROM nginx:1.31.0-alpine AS final
ENV API_ORIGIN=https://boilerplate.com
ENV API_WEBSOCKET_ORIGIN=wss://boilerplate.com
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --chmod=755 nginx/40-app-config.sh /docker-entrypoint.d/40-app-config.sh
COPY --from=build /src/dist/browser /usr/share/nginx/html
EXPOSE 80