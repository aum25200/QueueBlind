FROM node:26-alpine AS build
WORKDIR /app
COPY Frontend/queueblind-frontend/package*.json ./
RUN npm ci
COPY Frontend/queueblind-frontend/ ./
ARG API_URL=http://localhost:5000
ENV API_URL=$API_URL
RUN npm run build
FROM nginx:alpine
COPY Frontend/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/queueblind/browser /usr/share/nginx/html
EXPOSE 80
