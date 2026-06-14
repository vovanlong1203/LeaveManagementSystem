# Stage 1: Build & publish
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src


# Copy the project file and restore dependencies
COPY . .
RUN dotnet publish LeaveManagementSystem.csproj -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime (image nhỏ hơn SDK)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app

# .NET 8+ trong container mặc định lắng nghe port 8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "LeaveManagementSystem.dll"]


# Chạy full stack (db + web + nginx) : docker compose up -d --build
# Truy cập app                      : http://localhost
# Xem log                           : docker compose logs -f
# Dừng stack                        : docker compose down

