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

- **HMAC:** a hash mixed with a secret key, so only someone with the key can
  produce the right value. I wrote `WebhookSignature.IsValid` myself.
- **Constant-time compare:** `FixedTimeEquals` doesn't reveal through timing how
  much of a guess was right.

### Mistakes
- Prefix check was backwards (missing `!`), so it rejected genuine headers.
- Split the constant `"sha256="` instead of the header, so the hex was always
  empty.
- Used the received signature as the HMAC key instead of the shared secret. The
  key must be something only GitHub and I know.
- Lesson: 10 of 11 tests passed while the method always returned false. The
  valid-signature test was the one that proved it worked.

### Quiz
1. **Why check the signature against the raw body?**
   - My answer: the deserialized one might have a different signature.
   - Correction: right idea. GitHub's signature stays the same; it's the bytes
     that can change (spacing, escaping, dropped unknown fields), so the HMAC
     I compute would no longer match.
2. **Who proves what to whom?**
   - My answer: the webhook secret verifies GitHub, and the private key verifies
     me to GitHub.
   - Correction: correct. More precisely, the private key identifies the app, not
     my user account. The secret is shared by both sides; the private key is
     never sent, only used to sign the JWT.
3. **Why refuse to start without a webhook secret?**
   - My answer: without it we can't know whether it is GitHub calling us.
   - Correction: that's why we need the secret. We check at startup to fail fast:
     I see the problem while deploying, not when a real PR is missed. Also, an
     empty HMAC key still works, so anyone could forge a valid signature.
4. **Does `IsValid` accept a genuine webhook that is sent again?**
   - My answer: yes, and the X-GitHub-Delivery header helps.
   - Correction: correct for ordinary duplicates. But the signature covers only
     the body, so an attacker could change that header. Against deliberate
     replays, use signed data too, such as the PR number and head commit SHA.
