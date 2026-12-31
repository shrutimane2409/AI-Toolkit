# Hosting QueryPilot for free

Ollama needs dedicated RAM/CPU that free hosting tiers don't give you, so the free-hosting
path swaps it for a free hosted AI API instead. `AIServiceFactory` supports four providers -
Ollama, OpenAI, **Groq**, and **Gemini** - switching is one config value, no code changes
needed to deploy.

**Groq vs Gemini, both free:** Groq is OpenAI-compatible, very fast (Llama models on custom
inference hardware), simple key setup. Gemini (Google AI Studio) is another hosted option. Check quotas and currently supported models before choosing. Pick one,
or set both keys and switch `AI__Provider` between them without touching code.

**Stack:**

| Piece | Service | Why |
|---|---|---|
| Postgres | [Neon](https://neon.tech) | Managed PostgreSQL; check current free-tier quotas and retention. |
| AI | [Groq](https://console.groq.com) or [Gemini](https://aistudio.google.com/apikey) | Free API key, no server to run |
| API | [Render](https://render.com) | Free Web Service, builds straight from your `Dockerfile` |
| Frontend | [Vercel](https://vercel.com) | Free, ideal for the Vite/React app in `frontend/` |

The services have offered free tiers, but quotas, model availability, costs and retention policies can change. Check the current provider terms before deploying. Render's Web Service free tier spins the
API container down after ~15 minutes idle, so the first request after a quiet period takes
~30-50s to wake up. That's normal for a free portfolio deployment.

---

## 1. Database - Neon (free Postgres)

Check your chosen database provider's current retention and quota policies.

1. Sign up at [neon.tech](https://neon.tech), create a project (any region close to you).
2. Neon gives you a connection string immediately, e.g.:
   `postgresql://querypilot_owner:YOUR_PASSWORD@ep-cool-name-12345.us-east-2.aws.neon.tech/querypilot?sslmode=require`
3. Convert it to Npgsql's keyword/value format (Neon's URL and Npgsql's format differ):
   ```
   Host=ep-cool-name-12345.us-east-2.aws.neon.tech;Port=5432;Database=querypilot;Username=querypilot_owner;Password=YOUR_PASSWORD;SSL Mode=VerifyFull
   ```
4. Apply your schema once, from your machine:
   ```bash
   psql "postgresql://querypilot_owner:YOUR_PASSWORD@ep-cool-name-12345.us-east-2.aws.neon.tech/querypilot?sslmode=require" -f database/schema.sql
   psql "postgresql://querypilot_owner:YOUR_PASSWORD@ep-cool-name-12345.us-east-2.aws.neon.tech/querypilot?sslmode=require" -f database/seed.sql   # optional demo data
   ```
   (No `psql` locally? Neon's dashboard has a SQL editor - paste the contents of
   `database/schema.sql` there instead.)

### Required before deploying the restricted-reader update

The memory store and generated-query execution must use distinct PostgreSQL logins. Do not copy the local demo role password or grant the reader access to all tables. In the hosted database, have the database administrator create a dedicated login using a deployment-specific secret, grant CONNECT and schema USAGE, and grant SELECT only on the intended synthetic demo tables or views (for this schema, customers and orders). Confirm the role has no write privileges, cannot read database_memory, and has no access inherited through PUBLIC or other roles that defeats these restrictions. See [database setup](database.md).

Set both connection strings in the hosting service's environment, not in Git. Before rolling out, verify the reader is configured and can read the expected demo dataset; the API will reject query execution if the reader is missing or uses the memory-store username. This is not a tenant isolation mechanism. Public memory endpoints are shared and unauthenticated; never store real data or secrets. Hosted production memory is read-only: POST and DELETE return 403. Keep ASPNETCORE_ENVIRONMENT out of Development on a public host; do not set it to Development to bypass this safeguard.

## 2. AI - Groq or Gemini (both free)

**Option A - Groq:**
1. Sign up at [console.groq.com](https://console.groq.com), go to **API Keys**, create one.
2. Check the current provider's quota and billing requirements.

**Option B - Gemini:**
1. Go to [aistudio.google.com/apikey](https://aistudio.google.com/apikey), sign in with a
   Google account, click **Create API key**.
2. Check the current provider's quota and billing requirements.

Pick whichever you prefer - the Render env vars below show both.

## 3. API - Render (free Web Service)

1. Push this repo to GitHub (you've already done this).
2. In Render: **New → Web Service → connect your repo**.
3. Render will detect the `Dockerfile` at the repo root automatically. If it asks:
   - **Root Directory**: leave blank (Dockerfile is at repo root)
   - **Instance Type**: Free
4. Add environment variables (Render dashboard → your service → Environment):

   | Key | Value |
   |---|---|
   | `AI__Provider` | `Groq` (or `Gemini`) |
   | `AI__Groq__ApiKey` | *(your Groq key, if using Groq)* |
   | `AI__Groq__Model` | *(currently supported Groq model ID)* |
   | `AI__Gemini__ApiKey` | *(your Gemini key, if using Gemini instead)* |
   | `AI__Gemini__Model` | *(currently supported Gemini model ID)* |
   | `Database__ConnectionString` | *(separate memory-store connection; secret)* |
   | `Database__ReadOnlyConnectionString` | *(restricted reader connection; distinct secret, required)* |
   | `Cors__AllowedOrigins__0` | `https://your-frontend.vercel.app` *(add after step 4 deploys)* |

   `__` (double underscore) is how .NET config maps environment variables onto the nested
   `appsettings.json` sections (`AI:Groq:ApiKey`, etc.) - this overrides the file, so no
   secrets need to live in git.
5. Deploy. Render builds the Docker image and starts the container; it reads the `PORT`
   env var Render injects automatically (Program.cs now binds to it dynamically).
6. Once live, check `https://your-service.onrender.com/health` and
   the frontend (Swagger availability depends on environment).

## 4. Frontend - Vercel (free)

1. In Vercel: **Add New → Project → import the same GitHub repo**.
2. Set **Root Directory** to `frontend`.
3. Framework preset: Vite (auto-detected).
4. Add an environment variable:

   | Key | Value |
   |---|---|
   | `VITE_API_URL` | `https://your-service.onrender.com` |

5. Deploy. Then go back to Render and set `Cors__AllowedOrigins__0` to your new Vercel URL
   (step 3.4) so the browser is actually allowed to call the API - redeploy the API after
   adding it.

---

## Verifying end to end (synthetic data only)

```bash
curl https://your-service.onrender.com/health

curl -X POST https://your-service.onrender.com/api/query/ask \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Show me all customers from Ireland"}'
```

Then open your Vercel URL and try the same prompt through the UI.

## Notes / gotchas

- **Cold starts**: Render's free tier sleeps after inactivity. First request after idle
  time will be slow (~30-50s) - mention this on your portfolio page so it doesn't look broken.
- **Neon connections**: Neon's free tier also auto-suspends compute after inactivity; the
  first query after idle has a similar brief cold-start delay, independent of Render's.
- **Switching back to Ollama later**: if you get a VM (or want to demo locally), just set
  `AI__Provider=Ollama` and `AI__Ollama__BaseUrl` to wherever it's running - nothing else
  changes, same as local dev.
- **docker-compose.yml** is for local development only (it runs Postgres + Ollama + the API
  together on your machine) - it isn't used by the Render/Neon/Groq/Vercel deployment above.

