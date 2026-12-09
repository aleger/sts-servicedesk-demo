# syntax=docker/dockerfile:1

FROM node:22-bookworm AS web
WORKDIR /src/web
COPY src/web/package.json src/web/package-lock.json ./
# Ignore lifecycle scripts so a dependency cannot run code during the image build.
RUN npm ci --ignore-scripts
COPY src/web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props StsServiceDesk.sln ./
COPY src/Domain/Domain.csproj src/Domain/
COPY src/Application/Application.csproj src/Application/
COPY src/Infrastructure/Infrastructure.csproj src/Infrastructure/
COPY src/Api/Api.csproj src/Api/
RUN dotnet restore src/Api/Api.csproj
COPY src/Domain/ src/Domain/
COPY src/Application/ src/Application/
COPY src/Infrastructure/ src/Infrastructure/
COPY src/Api/ src/Api/
RUN dotnet publish src/Api/Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
EXPOSE 8080
COPY --from=build /app/publish ./
COPY --from=web /src/web/dist ./wwwroot
# The ASP.NET base image defines APP_UID. The process does not need root to listen on 8080.
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
