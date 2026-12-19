# Learning log

## 2026-12-19 - Webhooks, GitHub App auth, project setup

### Concepts
- **Webhook:** GitHub sends an HTTP POST to my endpoint when something happens,
  so I don't have to poll. In ASP.NET Core it is an ordinary endpoint.
- **Signature check:** GitHub signs the raw body with a shared secret
  (HMAC-SHA256). I compute the same value over the raw bytes and compare them in
  constant time.
- **Reply quickly:** GitHub expects a response within 10 seconds, so queue the
  work and return 202.
- **GitHub App auth:** private key signs a short-lived app JWT (max 10 minutes),
  which is exchanged for an installation token (1 hour) used to call the API.
- **global.json:** pins the SDK. Without it, this machine would build with the
  .NET 11 release candidate.

### Mistakes
- None recorded yet.

### Quiz
- Not answered yet.
