# CryptoTracker

Kripto fiyatlarını Binance üzerinden periyodik çeken, PostgreSQL’de saklayan ve SignalR ile anlık yayınlayan bir ASP.NET Core Web API.

## Mimari

- `CryptoTracker.Domain` — entity’ler
- `CryptoTracker.Application` — servisler, DTO’lar, arayüzler
- `CryptoTracker.Infrastructure` — EF Core, Redis, Binance, JWT
- `CryptoTracker.Api` — HTTP, SignalR, middleware
- `CryptoTracker.Api.Tests` — xUnit

Liste endpoint’i (`GET /api/Coins`) **PostgreSQL** okur. Redis, arka plan işinin Binance’e aynı anda binmemesi içindir (cache + distributed lock + cache circuit breaker). Rate limiting ayrı bir circuit breaker kullanır; Redis düşerse API **fail-open** devam eder (503 dönmez).

## Gereksinimler

- .NET 10 SDK
- Docker Desktop (Postgres 18 + Redis 7)

## Yerel çalıştırma

```bash
cp .env.example .env
docker compose up -d cryptotracker-db redis
dotnet run --project CryptoTracker.Api
```

Varsayılan adres: `http://localhost:5167`  
Swagger: Development ortamında `/swagger`  
Health: `GET /health`

JWT anahtarı Development’ta `appsettings.Development.json` içindedir; üretimde yalnızca environment / secret kullanın.

Tüm stack:

```bash
cp .env.example .env
docker compose up --build
```

API: `http://localhost:8080` ve `http://localhost:8081`

## API özeti

| Metod | Yol | Auth |
|-------|-----|------|
| POST | `/api/Auth/register` | Hayır |
| POST | `/api/Auth/login` | Hayır |
| POST | `/api/Auth/refresh` | Hayır |
| POST | `/api/Auth/logout` | Hayır |
| GET | `/api/Users/me` | Bearer |
| GET | `/api/Users/admin` | Admin |
| GET | `/api/Coins` | Hayır |
| GET | `/api/Coins/{symbol}` | Hayır |
| GET | `/api/Coins/{symbol}/history` | Hayır |

SignalR hub: `/hubs/prices`  
Olay adı: `priceUpdated`

## Test

```bash
dotnet test
```

Redis gerektiren rate limit HTTP testleri için local Redis (`localhost:6379`) açık olmalıdır.

## CI

Push ve pull request’lerde GitHub Actions `dotnet test` çalıştırır (Redis servisi ile).
