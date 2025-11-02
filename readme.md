Here’s a **solid `README.md`** for your Quotes API—drop it in the repo root:
# Quotes API — .NET 9 Minimal API  
[![CI](https://github.com/harshitlakum/dotnet-quotes/actions/workflows/ci.yml/badge.svg)](https://github.com/harshitlakum/dotnet-quotes/actions)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![License](https://img.shields.io/badge/License-MIT-lightgrey)

A compact, free-to-run **.NET 9** Minimal API showcasing **Rate Limiting**, **Output Caching**, **ProblemDetails**, and **Swagger**, backed by a clean **in-memory** quotes service. Perfect as a portfolio sample: small surface area, modern .NET features, Docker & CI included.

---

## Features
- `/api/quotes` CRUD (in-memory) with simple validation
- **Rate limiting:** 5 requests / 10s per IP → returns **429** when exceeded
- **Output caching** on GET + **tag invalidation** on writes
- **ProblemDetails** (RFC 7807) for standardized errors
- **Swagger UI** at `/swagger` and a health probe at `/healthz`

---

## Quickstart (Local)
```bash
cd QuotesApi
dotnet run
# => Now listening on: http://localhost:5044
open http://localhost:5044/swagger
````

### cURL Smoke Test

```bash
# List (seeded examples)
curl -s http://localhost:5044/api/quotes/ | jq '.[0:2]' 2>/dev/null || curl -s http://localhost:5044/api/quotes/

# Create
curl -s -X POST http://localhost:5044/api/quotes/ \
  -H "Content-Type: application/json" \
  -d '{"text":"Simplicity is prerequisite for reliability.","author":"E. Dijkstra"}'

# Update
curl -s -X PUT http://localhost:5044/api/quotes/3 \
  -H "Content-Type: application/json" \
  -d '{"text":"Simplicity is a prerequisite for reliability.","author":"E. Dijkstra"}' -o /dev/null -w "%{http_code}\n"

# Delete
curl -s -X DELETE http://localhost:5044/api/quotes/3 -o /dev/null -w "%{http_code}\n"
```

---

## Docker

```bash
cd QuotesApi
docker build -t quotes-api:local .
# If 8080 is busy, map to 8081 on host:
docker run --rm -p 8081:8080 quotes-api:local
curl -s http://localhost:8081/healthz
```

---

## API Reference (Minimal)

* `GET /healthz` → `{ "ok": true }`
* `GET /api/quotes/` → list all (cached ~30s)
* `GET /api/quotes/{id}` → single quote or 404 (cached ~30s)
* `POST /api/quotes/` → create `{ text, author }`
* `PUT /api/quotes/{id}` → update `{ text, author }`
* `DELETE /api/quotes/{id}` → remove by id

**Validation (400 with ProblemDetails):**

* `text` required, max ~280 chars
* `author` required

---

## Rate Limiting Demo

```bash
for i in {1..7}; do curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5044/api/quotes/; done
# Last calls should return 429 within a 10s window
```

---

## CI

* Workflow: `.github/workflows/ci.yml` (restore → build → test)
* Badge is already wired to this repo

---

## Tech Stack

.NET 9 · Minimal APIs · Swashbuckle · Output Caching · Rate Limiting · ProblemDetails · Docker · GitHub Actions

## License

MIT © 2025 Harshit Lakum


