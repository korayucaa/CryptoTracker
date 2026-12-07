
# Build aşaması
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Solution ve proje dosyalarını kopyala
COPY . .

# API projesini yayınla
RUN dotnet publish CryptoTracker.Api/CryptoTracker.Api.csproj -c Release -o /app/publish

# Runtime aşaması
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "CryptoTracker.Api.dll"]
