# Build from the repository root: docker build -f src/Dockerfile .

# ===== Build stage =====
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar los proyectos primero (para cache de capas)
COPY src/FulboUY.API/FulboUY.API.csproj FulboUY.API/
COPY src/FulboUY.Application/FulboUY.Application.csproj FulboUY.Application/
COPY src/FulboUY.Domain/FulboUY.Domain.csproj FulboUY.Domain/
COPY src/FulboUY.Infrastructure/FulboUY.Infrastructure.csproj FulboUY.Infrastructure/

RUN dotnet restore FulboUY.API/FulboUY.API.csproj

# Copiar todo el código fuente
COPY src/ .

# Publicar en modo Release
RUN dotnet publish FulboUY.API/FulboUY.API.csproj -c Release -o /app/publish

# ===== Migrations =====
FROM build AS migrations-build
RUN dotnet tool install --tool-path /tools dotnet-ef --version 10.0.16
# The tool starts the API to find the DbContext, and the API needs these two values.
# They are only used while building; nothing connects to them.
RUN ConnectionStrings__DefaultConnection="Server=unused" \
    Jwt__Secret="$(head -c 48 /dev/urandom | base64 -w 0)" \
    /tools/dotnet-ef migrations bundle \
      --project FulboUY.Infrastructure --startup-project FulboUY.API \
      --configuration Release --output /app/migrate

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrations
WORKDIR /app
COPY --from=migrations-build /app/migrate .
USER $APP_UID
ENTRYPOINT ["./migrate"]

# ===== Runtime stage =====
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "FulboUY.API.dll"]
