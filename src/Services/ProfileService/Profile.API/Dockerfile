# Build context: repository root (see docker-compose.yml)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
RUN mkdir -p /app/wwwroot /app/storage && chown $APP_UID /app/wwwroot /app/storage
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/BuildingBlocks/JobHub.Grpc.Contracts/JobHub.Grpc.Contracts.csproj", "src/BuildingBlocks/JobHub.Grpc.Contracts/"]
COPY ["src/BuildingBlocks/JobHub.Messaging.Contracts/JobHub.Messaging.Contracts.csproj", "src/BuildingBlocks/JobHub.Messaging.Contracts/"]
COPY ["src/Services/ProfileService/Profile.API/Profile.API.csproj", "src/Services/ProfileService/Profile.API/"]
RUN dotnet restore "src/Services/ProfileService/Profile.API/Profile.API.csproj"
COPY src/BuildingBlocks/JobHub.Grpc.Contracts/ src/BuildingBlocks/JobHub.Grpc.Contracts/
COPY src/BuildingBlocks/JobHub.Messaging.Contracts/ src/BuildingBlocks/JobHub.Messaging.Contracts/
COPY src/Services/ProfileService/Profile.API/ src/Services/ProfileService/Profile.API/
RUN dotnet publish "src/Services/ProfileService/Profile.API/Profile.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Profile.API.dll"]
