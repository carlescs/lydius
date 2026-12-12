# Background worker (OSV advisory sync). CI passes VERSION, see api.Dockerfile.
ARG VERSION=0.0.0-dev

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG VERSION
WORKDIR /src
COPY global.json Directory.Build.props Directory.Build.targets Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Lydius.Worker/Lydius.Worker.csproj -c Release -o /app -p:Version=$VERSION

FROM mcr.microsoft.com/dotnet/runtime:11.0
ARG VERSION
LABEL org.opencontainers.image.title="Lydius Worker" \
      org.opencontainers.image.description="Lydius background worker (OSV advisory sync)" \
      org.opencontainers.image.version="$VERSION"
# Pull in the patched glibc (libc-bin >= 2.43-2ubuntu2.8, OUTPUT_CHARSET privilege escalation advisory).
RUN apt-get update \
    && apt-get install -y --only-upgrade --no-install-recommends libc-bin libc6 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Lydius.Worker.dll"]
