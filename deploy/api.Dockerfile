# One image for the API and the Angular dashboard: the API serves the built UI from wwwroot.

FROM node:22-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ .
RUN npx ng build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Lydius.Api/Lydius.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
COPY --from=web /web/dist/lydius-web/browser ./wwwroot
USER $APP_UID
ENTRYPOINT ["dotnet", "Lydius.Api.dll"]
