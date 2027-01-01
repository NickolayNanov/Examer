# Tailwind
FROM node:26-alpine AS css
WORKDIR /web
COPY src/OnlineExamer.Web/package.json src/OnlineExamer.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/OnlineExamer.Web/ ./
RUN npm run css:build

# .NET
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/OnlineExamer.Domain/*.csproj src/OnlineExamer.Domain/
COPY src/OnlineExamer.Application/*.csproj src/OnlineExamer.Application/
COPY src/OnlineExamer.Infrastructure/*.csproj src/OnlineExamer.Infrastructure/
COPY src/OnlineExamer.Web/*.csproj src/OnlineExamer.Web/
RUN dotnet restore src/OnlineExamer.Web
COPY src/ src/
COPY --from=css /web/wwwroot/app.css src/OnlineExamer.Web/wwwroot/app.css
RUN dotnet publish src/OnlineExamer.Web --no-restore -c Release -o /out -p:SkipTailwind=true

# The image that runs
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /out ./
# The keys that protect the sign-in cookies. The app must be able to write here without being root.
RUN mkdir /keys && chown "$APP_UID" /keys
ENV DataProtection__KeysPath=/keys
VOLUME /keys
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "OnlineExamer.Web.dll"]
