# Stage 1: Build & Publish (includes Blazor WASM static files)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY SmartParking.Server/SmartParking.Server.csproj SmartParking.Server/
COPY SmartParking.Client/SmartParking.Client.csproj SmartParking.Client/
RUN dotnet restore SmartParking.Server/SmartParking.Server.csproj

COPY . .
RUN dotnet publish SmartParking.Server/SmartParking.Server.csproj -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

RUN mkdir -p /app/data
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SmartParking.Server.dll"]
