FROM node:24-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend
WORKDIR /src/backend
COPY backend/RepyPharma.csproj ./
RUN dotnet restore RepyPharma.csproj
COPY backend/ ./
RUN dotnet publish RepyPharma.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=backend /app/publish/ ./
COPY --from=frontend /src/frontend/dist/ ./wwwroot/
USER app
ENTRYPOINT ["dotnet", "RepyPharma.dll"]
