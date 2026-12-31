# Stage 1: Build React 19 + Vite SPA
FROM node:24-alpine AS frontend-build
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# Stage 2: Build .NET 10 Modular Monolith
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /src/backend
COPY backend/StockResearch.slnx ./
COPY backend/src/StockResearch.Core/StockResearch.Core.csproj src/StockResearch.Core/
COPY backend/src/StockResearch.Modules.CompanyDesk/StockResearch.Modules.CompanyDesk.csproj src/StockResearch.Modules.CompanyDesk/
COPY backend/src/StockResearch.Api/StockResearch.Api.csproj src/StockResearch.Api/
RUN dotnet restore src/StockResearch.Api/StockResearch.Api.csproj

COPY backend/ ./
RUN dotnet publish src/StockResearch.Api/StockResearch.Api.csproj -c Release -o /app/publish --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=backend-build /app/publish ./
COPY --from=frontend-build /src/frontend/dist ./wwwroot

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:8080/healthz || exit 1

ENTRYPOINT ["dotnet", "StockResearch.Api.dll"]
