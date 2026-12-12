# One image for the API and the Angular dashboard: the API serves the built UI from wwwroot.
# CI passes VERSION (the release version, or 0.0.0-edge.N+sha for builds of main).
ARG VERSION=0.0.0-dev

FROM node:22-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY web/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG VERSION
WORKDIR /src
COPY global.json Directory.Build.props Directory.Build.targets Directory.Packages.props .editorconfig ./
COPY build/ build/
COPY src/ src/
RUN dotnet publish src/Lydius.Api/Lydius.Api.csproj -c Release -o /app -p:Version=$VERSION

FROM mcr.microsoft.com/dotnet/aspnet:11.0
ARG VERSION
LABEL org.opencontainers.image.title="Lydius" \
      org.opencontainers.image.description="Lydius API and dashboard" \
      org.opencontainers.image.version="$VERSION"
# Pull in the patched glibc (libc-bin >= 2.43-2ubuntu2.8, OUTPUT_CHARSET privilege escalation advisory).
RUN apt-get update \
    && apt-get install -y --only-upgrade --no-install-recommends libc-bin libc6 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
COPY --from=web /web/dist/lydius-web/browser ./wwwroot
USER $APP_UID
ENTRYPOINT ["dotnet", "Lydius.Api.dll"]
