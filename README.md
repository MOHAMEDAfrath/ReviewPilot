# ReviewPilot

[![CI](https://github.com/MOHAMEDAfrath/ReviewPilot/actions/workflows/ci.yml/badge.svg)](https://github.com/MOHAMEDAfrath/ReviewPilot/actions/workflows/ci.yml)

ReviewPilot is a GitHub App that reviews C# pull requests. Roslyn, the .NET compiler platform,
finds the issues in the changed lines, and Gemini explains each one in plain English, with a
one-click fix where a single line is enough.

I built it to learn how to use an LLM in a product without having to trust everything it says.

- **Live demo:** [the dashboard, no sign-in needed](https://reviewpilot-dashboard.afrathismath.workers.dev/reviews)
- **See a real review:** [pull request #11 on the test repo](https://github.com/MOHAMEDAfrath/reviewpilot-test/pull/11)
- **Install it on your repo:** [GitHub App page](https://github.com/apps/reviewpilot-afrath/installations/new)

## How it works

```mermaid
flowchart LR
    PR[Pull request opened] -->|webhook| API[ASP.NET Core API]
    API -->|202, then a queue| Worker[Background worker]
    Worker --> Roslyn[Roslyn analyzers<br/>find the issues]
    Roslyn --> Gemini[Gemini<br/>explains them]
    Gemini --> Check[Validator<br/>drops anything Roslyn<br/>didn't find]
    Check --> Review[Review on GitHub]
    Check --> DB[(PostgreSQL)]
    DB --> Dashboard[React dashboard]
```

**Roslyn decides what is wrong; the AI only explains it.** Every comment must match a real
finding (same file, line and rule), or it is thrown away before it reaches GitHub. So the
model can word something badly, but it can't add a comment about an issue Roslyn didn't report.

It checks 26 rules: 24 built-in .NET ones and two custom ones.

| Rule | Finds |
|---|---|
| RP0001 (custom) | an empty `catch` block |
| RP0002 (custom) | an `async void` method that isn't an event handler |
| CA2100 | SQL built from text, which allows SQL injection |
| CA5350, CA5351 | weak or broken cryptography, such as SHA1 and MD5 |
| CA2200 | `throw ex;`, which loses the stack trace |
| CA2016 | a `CancellationToken` that isn't passed on |
| CA1849 | a blocking call in an async method |
| CA1806 | a result that is ignored |
| CA1854 | `ContainsKey` followed by a second lookup |
| CA2201 | throwing a general type such as `Exception` |
| CA2208 | a wrong parameter name in an `ArgumentException` |
| CA2017, CA2254 | mistakes in logging templates |
| CA2241 | `string.Format` with a missing value |
| CA2013, CA2021, CA2242, CA2245 | code that can't work, such as comparing with `NaN` or an impossible cast |
| CA2012, CA2247 | a `ValueTask` awaited twice, or the wrong `TaskCompletionSource` option |
| CA2022 | a `Stream.Read` that may return only part of the data |
| CA2014, CA2219 | `stackalloc` in a loop, or throwing inside `finally` |
| CA1001, CA1869 | a field that is never disposed, or new JSON options on every call |

## Measuring the AI

`eval/` holds small C# files with planted bugs, plus clean code that must get no comments. A
runner sends each one through Roslyn and Gemini, and code (not another model) does the scoring.

| Check on the prompt in use | Score |
|---|---|
| Planted bugs found by Roslyn | 14/14 |
| Every finding explained, with the exact file, line and rule | 14/14 |
| Suggested fix makes the finding go away when Roslyn runs again | 10/10 |
| Comment is short and in its own words | 14/14 |

**One feature I built, measured and left out:** letting Gemini add design suggestions of its own.
In the last two test runs it caught one of two planted design problems, most of its extra
suggestions weren't useful, and the Roslyn fixes became less reliable (9/9, then 8/9). The code
is on the [`ai-suggestions`](https://github.com/MOHAMEDAfrath/ReviewPilot/tree/ai-suggestions)
branch, and the results are in [LEARNING_LOG.md](LEARNING_LOG.md).

## Design decisions

- **Pull request code is never built or run.** It is untrusted, so Roslyn only analyses the text of the changed files.
- **Private repositories are skipped.** Google may use free-tier prompts, so only public code is sent to Gemini.
- **Text from a pull request is data, not instructions.** The prompt says so, and the validator limits what a trick could achieve.
- **It only comments.** It never approves or blocks a pull request.
- **You only see your own reviews.** The API checks this for every request, and answers 404 for anyone else's review.
- **The GitHub token is thrown away after sign-in.** It is used once, to ask who you are. After that, an `HttpOnly` cookie does the job.
- **One Gemini call per pull request,** repeated only if Gemini is busy or doesn't answer, to stay within the free quota.

## Good to know before you install it

- It reviews C# files when a pull request is **opened**, not on later pushes.
- Each account gets 10 reviews a day, and there are 50 a day for everyone together.
- It runs on free hosting that sleeps when idle, so the first pull request after a quiet period gets its review a little later. When the app wakes up, it asks GitHub to resend any webhook it missed, and it never reviews the same pull request twice.
- Sign in to the dashboard with GitHub to see the reviews of your own repos. Repos that belong to an organisation are reviewed too, but don't show in the dashboard yet.

## Built with

C# and ASP.NET Core (.NET 10), Roslyn, Microsoft.Extensions.AI with Gemini, Polly, Octokit,
EF Core and PostgreSQL, React and TypeScript (Vite), xUnit and Moq, Vitest, Docker and GitHub Actions.
The API runs on Render, the database on Neon and the dashboard on Cloudflare.

## Run it locally

**Just the dashboard, with made-up reviews** (needs Node 24):

```
cd dashboard
npm ci
npm run dev:sample
```

**Everything** (needs the .NET 10 SDK, PostgreSQL, a Gemini API key and your own GitHub App):

1. Create a GitHub App with *Contents: read* and *Pull requests: read and write*, subscribed to
   the *Pull request* event. Its webhook needs a public address that forwards to port 5224, such
   as a dev tunnel, followed by `/webhooks/github`. For sign-in, add the redirect URI (callback
   URL) `http://localhost:5173/api/auth/callback` and generate a client secret.
2. Store the settings outside the repo (PowerShell):

   ```
   cd src/ReviewPilot.Api
   dotnet user-secrets set "GitHub:ClientId" "..."
   dotnet user-secrets set "GitHub:ClientSecret" "..."
   dotnet user-secrets set "GitHub:WebhookSecret" "..."
   @{ "GitHub:PrivateKey" = [IO.File]::ReadAllText("C:\path\to\key.pem") } | ConvertTo-Json | dotnet user-secrets set
   dotnet user-secrets set "Gemini:ApiKey" "..."
   dotnet user-secrets set "ConnectionStrings:ReviewPilot" "Host=localhost;Database=reviewpilot;Username=...;Password=..."
   ```
3. From the repo root, create the tables and start the API:

   ```
   dotnet tool restore
   dotnet ef database update --project src/ReviewPilot.Api
   dotnet run --project src/ReviewPilot.Api --launch-profile http
   ```
4. In another terminal: `cd dashboard`, `npm ci`, `npm run dev`.

**Tests:** `dotnet test` in the repo root and `npm test` in `dashboard`. Tests that need
PostgreSQL are skipped if there is no connection string.

**Eval:** `dotnet run --project eval/ReviewPilot.Eval` (uses your Gemini quota).
