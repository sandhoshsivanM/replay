FROM node:22-alpine AS web-build
WORKDIR /web
COPY src/Replay.Web/package.json src/Replay.Web/package-lock.json ./
RUN npm ci
COPY src/Replay.Web/ ./
ARG VITE_API_URL=
ENV VITE_API_URL=${VITE_API_URL}
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src
COPY src/Replay.Api/Replay.Api.csproj ./Replay.Api/
RUN dotnet restore ./Replay.Api/Replay.Api.csproj
COPY src/Replay.Api/ ./Replay.Api/
RUN dotnet publish ./Replay.Api/Replay.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api-build /out .
COPY --from=web-build /web/dist ./wwwroot
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "dotnet Replay.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
