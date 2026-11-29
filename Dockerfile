# ==========================================
# STAGE 1: BUILD REACT FRONTEND
# ==========================================

FROM node:22-bookworm-slim AS frontend-build

WORKDIR /frontend

COPY frontend/package*.json ./

RUN npm ci

COPY frontend/ ./

RUN npm run build

# ==========================================
# STAGE 2: BUILD ASP.NET CORE BACKEND
# ==========================================

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build

WORKDIR /src

COPY backend/*.csproj ./

RUN dotnet restore

COPY backend/ ./

RUN dotnet publish \
    -c Release \
    -o /app/publish \
    --no-restore

# Copy compiled React frontend
COPY --from=frontend-build \
    /frontend/dist/ \
    /app/publish/wwwroot/

# ==========================================
# STAGE 3: PRODUCTION CONTAINER
# ==========================================

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

COPY --from=backend-build /app/publish/ ./

ENV ASPNETCORE_URLS=http://0.0.0.0:8080

ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

USER app

ENTRYPOINT ["dotnet", "IrajeGuard.Api.dll"]