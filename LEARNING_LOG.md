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

## 2026-12-19 - Connecting to GitHub

### Concepts
- **Tunnel:** gives my laptop a public HTTPS address and forwards requests to
  localhost:5224, so GitHub can reach the API. Anyone can call that address, so
  the signature check matters.
- **GitHub App:** registered on my account and installed only on a test repo. It
  has permissions (pull requests read/write) and subscribes to events (pull
  request).
- **ping:** the test event GitHub sends when the app is registered.
- **Recent Deliveries:** shows each webhook, its response, and a Redeliver
  button. First place to look when a webhook seems to be missing.
- Result: opening a pull request logged `Accepted GitHub event pull_request`.

### Mistakes
- TLS error (`SEC_E_INVALID_TOKEN`) from curl. The likely cause was using
  `https://` with localhost:5224, which only speaks HTTP. The tunnel address
  worked.

### Quiz
1. **What stops a stranger from triggering a fake PR review?**
   - My answer: the private key.
   - Correction: the webhook secret. It proves requests come from GitHub to me;
     the private key proves my app's identity to GitHub.
2. **What do the pull request permission and event each do?**
   - My answer: ReviewPilot reads the changes in the pull request and writes
     comments or changes.
   - Correction: that's the permission (what the app may do). The event is how
     it finds out that a PR was opened. Pushing code changes would also need
     the Contents write permission, which the app doesn't have.

## 2026-12-19 - Hello from ReviewPilot

### Concepts
- **App JWT:** I create it and sign it with the private key (RS256). GitHub checks
  it with the public key, so the private key is never sent.
- **Installation token:** GitHub swaps the JWT for a 1-hour token limited to one
  installation. That token posts the comment.
- **Queue and BackgroundService:** the webhook returns 202 straight away and the
  worker does the job afterwards. So a 202 doesn't prove the comment was posted.
  The queue is in memory, so a restart loses waiting jobs.
- **Action:** one `pull_request` event covers many actions (opened, edited,
  labeled, closed). I wrote the handler that only comments on `opened`.
- **Vulnerable transitive package:** a package can bring in a vulnerable one.
  NuGet warned about it (NU1903), and pinning the patched version fixed it.
- Result: ReviewPilot posted its first comment on a real PR.

### Mistakes
- Asked for a review before the file was saved. Check the editor tab first.
- A running API locks its build files, so stop it before running the tests.

## 2026-12-19 - First LLM call

### Concepts
- **Tokens:** the chunks of text a model reads and writes. Limits and prices are
  counted in tokens.
- **Context window:** the most tokens one request can hold. The model remembers
  nothing between calls.
- **Temperature:** controls randomness. Current Gemini models ignore it.
- **System and user messages:** my rules and the input. Unlike SQL parameters,
  they don't fully separate instructions from data, so prompt injection is
  possible.
- **IChatClient:** the interface my code uses, so the model behind it can change.
- **Answers vary:** the same prompt said a change "will" break clients in one run
  and "could" in another. One good answer doesn't prove a prompt is good.
- **Read the error body:** the exception only said 400; the body said the API key
  was invalid.
- **Silent retries:** the OpenAI library retries by default, so a slow service
  looked like a hang. I now use a 90-second timeout and no retries in the sample.

### Mistakes
- Copying the command replaced the API key on the clipboard, so the command was
  saved as the key.

### Quiz
- Not answered yet.

## 2026-12-19 - Week 1 checkpoint: an LLM summary on a real PR

### Concepts
- **The full flow:** webhook, signature check, queue, worker, diff, Gemini,
  comment.
- **Polly:** retries 429 and 503, where waiting can help. A 400 is not retried,
  because it would fail again. A timeout is retried only once, because each one
  holds up the queue for 90 seconds.
- **Choosing a model is a trade-off:** gemini-3.5-flash-lite answered in about 1
  second and gemini-3.8-flash in 27, but the lite model made more mistakes.
- **LLMs can be confidently wrong:** the summary found the real bug (dividing by
  zero for an empty list), but said a null list throws NullReferenceException.
  `Sum()` on null throws ArgumentNullException.
- **Configuration:** changing the model was one setting, with no code change.

### Mistakes
- Got the diff and called Gemini before checking the action, so every label or
  edit would have used up quota. Check first, then do the expensive work.

## 2026-12-25 - Week 2 starts: Roslyn intro and the hunk parser

### Concepts
- **Roslyn:** the C# compiler as a library. It turns source into a tree of
  objects that I can inspect without running anything, like EF Core reading an
  `Expression<Func<...>>` to build SQL.
- **Syntax tree vs semantic model:** the syntax tree is what is written (fast,
  needs nothing else). The semantic model is what it means (types, overloads)
  and needs every referenced type. ReviewPilot only sees the changed files, so
  its semantic information will be partial.
- **Patch and hunks:** GitHub sends each file's change as a patch. Each hunk
  starts with `@@ -old,count +new,count @@`. Lines start with ` ` (unchanged),
  `+` (added) or `-` (removed). A removed line has no number in the new file.
- **One counter:** unchanged and added lines share the new file's numbering, so
  both move the same counter. Record an added line first, then move the counter.
- **Regex:** `\+([0-9]+)` captures the digits after a literal `+`. `\+?` would
  make the `+` optional and match the old-file number instead.
- **Tests first:** I wrote `PatchLines.ChangedLines` until 8 tests written in
  advance passed.

### Mistakes
- Put the `+` and space branches inside the `@@` block, so they never ran.
- Used two counters (one for unchanged lines, one for added), but the new file
  has one numbering.
- Moved the counter before recording the added line (off by one).
- Two of those bugs cancelled out, so 5 of 8 tests passed for the wrong reason.
  Passing tests only prove the code works for those inputs.
- Asked for a review before saving the file again. Check the editor tab first.

### Quiz
- Skipped.

## 2026-12-25 - Fetching the changed files at the head commit

### Concepts
- **SHA vs branch name:** a branch is a pointer that moves when someone pushes;
  a commit SHA is one fixed snapshot. Fetching by the PR's head SHA means the
  files match the patch, like an EF Core row version.
- **snake_case JSON:** `JsonSerializerOptions.Web` maps camelCase names, so
  GitHub's `pull_request` needs `[JsonPropertyName("pull_request")]`.
- **LINQ order matters:** `Where` then `Take(n)` gives the first n *matching*
  files; `Take` first would count files we then throw away.
- **`StringComparison.OrdinalIgnoreCase`:** the right comparison for file
  names, so `OLD.CS` counts as C#. `EndsWith(".cs")`, not `"cs"`, so
  `Index.cshtml` doesn't.
- **Byte order mark:** Visual Studio often starts files with an invisible
  `\uFEFF`; strip it after decoding the bytes.

### Mistakes
- Said "done" with only one of four rules written. Run the tests before asking
  for a review.

### Quiz
- Skipped.

## 2026-12-25 - Roslyn pipeline and my first analyzer (RP0001 empty catch)

### Concepts
- **DiagnosticAnalyzer:** register a callback for a node kind
  (`RegisterSyntaxNodeAction(..., SyntaxKind.CatchClause)`) and Roslyn calls it
  for every match, like `app.MapGet` calls a handler per request.
- **Diagnostic:** a rule (`DiagnosticDescriptor`, id `RP0001`) plus a location.
  `context.ReportDiagnostic(Diagnostic.Create(Rule, token.GetLocation()))`.
- **Trivia:** comments and whitespace aren't nodes; they're attached to the
  nearest token. A same-line comment is trailing trivia of `{`; a comment on its
  own line is leading trivia of `}`. `Block.DescendantTrivia()` sees both, and
  also a comment right after the closing `}`.
- **CompilationWithAnalyzers:** builds a compilation from the changed files
  against the runtime's assemblies and asks only for analyzer diagnostics, so
  "type not found" compiler errors are ignored. Nothing from the PR is run.
- **0-based vs 1-based lines:** Roslyn counts from 0, GitHub from 1.
- **AD0001:** Roslyn swallows analyzer exceptions; a crashing analyzer just
  reports nothing, so the pipeline logs AD0001.
- **RS warnings:** rules for analyzers shipped into the compiler. Ours run
  inside the app, so RS1036/RS1041/RS2008 are suppressed with a comment.

### Mistakes
- None in the tests: all 7 passed first time. Review notes: do the cheap check
  (statement count) before scanning trivia; clearer names (`block`,
  `hasStatements`).

### Quiz
- Skipped.

## 2026-12-25 - Built-in CA analyzers in the pipeline

### Concepts
- **Analyzer packages are just DLLs:** normally the compiler loads them during
  my own build (that's where CA warnings come from). ReviewPilot loads
  Microsoft.CodeAnalysis.NetAnalyzers itself and runs it on PR code.
  `IncludeAssets="none"` downloads the package without applying it to my build.
- **Severity config in code:** `WithSpecificDiagnosticOptions` is the code
  version of `.editorconfig`'s `dotnet_diagnostic.CA2201.severity = warning`.
  CA2201 and CA1849 are off by default.
- **Allowlist:** only 9 hand-picked rules (CA2200, CA2016, CA1806, CA2201,
  CA2208, CA1849, CA1854, CA2017, CA2254) plus RP0001 are reported.
- **Partial compilation limits:** CA2016 works for `Task.Delay` (a .NET type we
  reference) but misses `_repository.SaveAsync()` when the repository's file
  isn't in the PR. A test documents the gap.
- **ReflectionTypeLoadException:** the DLLs also hold code fixes that need
  Microsoft.CodeAnalysis.Workspaces. `ex.Types` still gives every type that
  loaded, so the analyzers work without that package.
- **Syntax still matters:** compiler errors are ignored, but a `try` directly
  inside a class isn't a try/catch at all, so analyzers find nothing.

### Mistakes
- Wrote the CA2200 snippet with `catch` (then `try`) directly inside the class.
  Statements must be inside a method.
- Counted the expected line before the snippet was final; recount after every
  change.

### Quiz
- Skipped.

## 2026-12-25 - Structured output: Gemini turns findings into review comments

### Concepts
- **Structured output:** `GetResponseAsync<ReviewResult>()` turns the C# record
  into a JSON schema, sends it, and deserialises the reply, like
  `GetFromJsonAsync<T>()`. But a model only *usually* follows the contract, so
  check `TryGetResult` and validate.
- **[Description] attributes** go into the schema, so they are instructions too.
  One source of truth: don't copy the JSON shape into the prompt as well.
- **Grounding:** Roslyn decides what is wrong; Gemini only explains it.
  `ReviewValidator.Keep` keeps a comment only if a finding has the same
  (Path, Line, RuleId) - a tuple key in a HashSet; `Remove` returning true
  means "matches and is the first one". Check the blank body before `Remove`.
- **`with` on records:** records are immutable; `result with { Comments = kept }`
  makes a copy with one property changed.
- **Prompt vs validator:** the prompt makes good output likely; the validator
  makes bad output harmless. Both are needed.
- **Evaluating a prompt with the real model:** the first real call showed the
  suggestion lost its indentation (GitHub replaces the whole line). After
  revising the prompt: indentation kept, input tokens 948 -> 739. One sample
  shows direction, not proof (Week 3: an evaluation set).
- **Mentions:** defuse "@" in summary and bodies, but not in code suggestions
  (`@"..."` is a C# verbatim string).
- **Package detail:** `GetResponseAsync<T>` is in Microsoft.Extensions.AI, not
  in .Abstractions.

### Mistakes
- Returned the original `result` instead of the filtered copy.
- `IsNullOrEmpty("   ")` is false: use `IsNullOrWhiteSpace` for "blank".
- Renamed `public const string Text` to `private const string text`: private
  hides it from other classes, and names are case-sensitive.
- Asked for a review before saving (again). Turn on auto-save.
- Claude's mistake: listing user-secrets with a line-based mask printed the
  multi-line GitHub App private key. Key rotated. Never print secrets, even
  "masked".

### Quiz
- Skipped.

## 2026-12-25 - Week 2 checkpoint: a Roslyn + Gemini review on a real PR

### Concepts
- **Issue comment vs review:** Week 1 posted on the PR conversation (issues
  API). A review is one bundle for one commit: a body plus comments pinned to
  file lines, posted at once.
- **Suggestion blocks:** a ```suggestion fence in a review comment becomes a
  "Commit suggestion" button; its content replaces the whole line, so never
  trim it. A suggestion containing ``` would close the fence, so leave it out.
- **When a library lags the API:** Octokit only supports the old diff
  `position`; GitHub recommends `line` + `side` ("RIGHT" = new file). We post
  through Octokit's `Connection` with a small request record, and a test checks
  the snake_case JSON with Octokit's own serializer.
- **"\n" not Environment.NewLine, and not raw """ strings** for exact output:
  raw strings take the source file's line endings (\r\n on Windows).
- **switch expressions** for 3+ cases ("no issues" / "1 issue" / "n issues").
- **The full flow:** webhook -> queue -> changed .cs files at head SHA -> Roslyn
  (RP0001 + 9 CA rules, changed lines only) -> one Gemini call (structured
  output) -> validator -> PR review with inline suggestions.
- **Dev tunnels:** the address only works while `devtunnel host` runs. The
  Week 1 tunnel was temporary and got deleted, so I made a persistent one
  (`devtunnel create <name> --allow-anonymous`, `port create -p 5224`,
  `host <name>`). `curl /health` locally vs through the tunnel shows which half
  is broken. Redeliver in Recent Deliveries replays an event without a new PR.
- **GitHub App permissions:** downloading files needs Contents: Read.
- **Device code login** (`devtunnel user login -g -d`) when the browser won't open.

### Mistakes
- Formatter: footer missing `</sub>`; wrapped both conditions in one `!( )`;
  raw strings without the blank lines and fences. Reading Expected vs Actual
  in the test output shows exactly what's missing.
- A second build while the API runs fails on locked files (again).

### Quiz
- Skipped.

## 2026-12-25 - Week 3 starts: an evaluation set for the review pipeline

### Concepts
- **Evaluation vs unit tests:** LLM output varies and has no single right
  answer, so run many cases and measure properties, then compare scorecards
  across prompts and models. A drop is a regression.
- **Deterministic checks first:** found (Roslyn finds what the case expects),
  covered (a comment per finding, ids exact), fixes (Roslyn grades Gemini:
  swap the suggestion in, re-run analysis, finding gone and no new syntax
  errors), concise (<= 3 sentences, doesn't repeat the rule message).
- **Test the test data:** a test runs every case through Roslyn without
  Gemini, so a wrong line number can't skew the scores.
- **DelegatingChatClient:** a decorator around IChatClient that counts tokens
  and time (like DelegatingHandler for HttpClient).
- **.NET 10 top-level statements** generate a *public* Program class; two of
  them clash in a test project, so the eval runner uses an explicit Main.
- **StringSplitOptions:** TrimEntries turns " " into ""; RemoveEmptyEntries
  drops "". Combine with `|`. Commas don't end sentences.
- **Goodhart's law:** first run scored 100%, but CA1854's suggestion only
  changed line 9 - the double lookup on line 11 is still there. "Finding
  disappeared" is not "bug fixed". Next: a stricter check or LLM-as-judge.
- Baseline (flash-lite, prompt 3c54ba4b): 10/10 found, covered and concise;
  9/9 suggestions "fix" (one false pass); ~950 tokens and ~2.5 s per case.

### Mistakes
- Split sentences on commas too; my tests had no commas, so they passed.
  Added the missing test case.
- TrimEntries alone keeps the empty piece after the last full stop.
- Left the API running, which locked the build again.

### Quiz
- Skipped.

## 2026-12-25 - Week 3: store every review in PostgreSQL with EF Core

### Concepts
- **Npgsql vs SQL Server:** same EF Core API (`UseNpgsql` instead of
  `UseSqlServer`). Differences: `timestamptz` takes UTC only (use
  `DateTimeOffset`), `jsonb` is real binary JSON, unquoted names are lower-case
  so we use snake_case (EFCore.NamingConventions). `text` = nvarchar(max),
  `GENERATED BY DEFAULT AS IDENTITY` = IDENTITY(1,1).
- **JSON columns:** `OwnsMany(r => r.Comments, c => c.ToJson())` stores a list
  inside the row instead of a child table. Without it EF treats the class as a
  table and demands a primary key - that one error broke the whole model.
- **Nullable reference types drive the schema:** `string` = NOT NULL,
  `string?` = NULL allowed. Initialise lists with `= [];`.
- **DbContext lifetime:** the worker is a singleton, so it uses
  `IDbContextFactory` and creates a short-lived context per review.
- **Save after posting:** if saving fails, the review is already on GitHub;
  log it, don't retry (no double posting).
- **Migrations:** `dotnet ef migrations add` / `database update`, with
  `dotnet-ef` pinned as a local tool. `-- --environment Development` so the
  app's user-secrets are loaded. Read the SQL with `migrations script`.
- **Testing a model without a database:** build the model and inspect it
  (table name, max lengths, index, jsonb). Real-database test uses a separate
  `_test` database, rebuilt from the migrations, and skips when no connection
  string exists.
- **Package versions:** EF Core 11 needs .NET 11 - pin 10.x. All EF packages on
  one version (10.0.15). EF Design brings Roslyn Workspaces 5.0, which clashed
  with our Roslyn 5.13 (NU1608 warnings, then a crash) - pinned to 5.13.

### Mistakes
- DbSet named `StoredReviews` / `reviews`: the table name comes from the DbSet
  name; C# properties are PascalCase.
- Forgot OwnsMany/ToJson -> "StoredComment requires a primary key".
- `Suggestion` as non-nullable `string = ""` - "no suggestion" must be NULL.
- Lists without `= []` start as null.
- Left `YOUR_PASSWORD` in the connection string.

### Quiz
- Skipped.

## 2026-12-26 - Week 3: read API for the dashboard

### Concepts
- **Route groups:** `MapGroup("/api/reviews")` shares a prefix and settings,
  like `[Route]` on a controller.
- **TypedResults + `Results<Ok<T>, NotFound>`:** like `ActionResult<T>`, but the
  compiler only allows the listed outcomes.
- **DTOs:** entities stay inside the API; `ReviewSummary.From` (counts, for the
  list) and `ReviewDetail.From` (full lists) are hand-written mappers.
- **Method group:** `Select(ReviewSummary.From)` = `Select(r => ReviewSummary.From(r))`.
- **Collection expression + spread:** `[.. items]` pours items into a new
  collection, like TypeScript's `[...items]`.
- **CORS:** the dashboard is on another origin, so the API must allow it;
  allowed origins come from configuration.

### Mistakes
- Forgot to pass the `cancellationToken` to `FirstOrDefaultAsync`: no test
  fails, but the query keeps running after the client disconnects.

### Quiz
- Skipped.

## 2026-12-26 - Week 3: React dashboard, first components

### Concepts
- **Component:** a function that returns JSX (HTML-like syntax). Angular needs
  a class, a decorator and a template for the same thing.
- **Props:** a component's inputs, like `@Input()`; read-only.
- **`{ }` in JSX:** prints a value, like Angular's `{{ }}`; text outside the
  braces is shown as it is.
- **Lists:** `items.map(x => <Row key={x.id} ... />)` - `map` is LINQ's `Select`.
- **`key`:** tells React which row is which, like `track` in `@for`. Use the id,
  not the position.
- **Exports:** `export default App` is imported without braces;
  `export function ReviewRow` is imported with braces.
- **Vite:** dev server and build tool. `VITE_` values are public: no secrets.

### Mistakes
- `export default App` missing from App.tsx, then also added to ReviewRow.tsx:
  both gave a blank page. F12 > Console shows the reason.
- Put the `#` in the findings cell instead of the pull request cell.
- Forgot the `key`, then checked before the file was saved.

## 2026-12-27 - Week 3: React dashboard, real data

### Concepts
- **Components inside components:** `App` -> `ReviewList` -> `ReviewRow`; data
  goes down through props.
- **`useState(initial)`:** remembers a value and redraws when it changes, like a
  `signal`. The initial value is only used on the first draw. Change the value
  only through its setter.
- **`useEffect(..., [])`:** runs after the component first appears, like
  `ngOnInit`. Without `[]` it runs after every redraw.
- **Conditional JSX:** `{busy && <p>Wait</p>}` is Angular's `@if`.
- **`fetch`:** a 404 or 500 is not an error by itself, unlike `HttpClient`;
  check `response.ok`.
- **Loading, failed and empty** are different states; the user needs a
  different message for each.
- **Faking `fetch` in tests:** `vi.stubGlobal` + `vi.fn`, like Moq.

### Mistakes
- Left an unused import behind: the page worked, but `npm run build` would fail.
- Called `useState` and `useEffect` outside the component. Hooks only work
  inside a component function.
- Used sample data as the initial state: fake rows would stay if the API failed.

## 2026-12-27 - Week 3: React dashboard, routing and the detail page

### Concepts
- **React Router:** `<Routes>` shows the `<Route>` that matches the URL, like
  `<router-outlet>` plus the routes array. `<Link to>` is `routerLink`.
- **`useParams()`:** reads `:id` from the URL, like `ActivatedRoute`. Always text.
- **`useEffect(..., [id])`:** runs at the start and again when `id` changes.
- **`null` and `undefined`:** `undefined` was never set, `null` is set to
  nothing. `===` treats them as different.
- **Early return:** `if (review === null) return ...` is a guard clause; after
  it, TypeScript knows the value isn't null.
- **Fragment `<>...</>`:** groups elements without adding one, like
  `<ng-container>`.
- **Keys without an id:** combine values, like a composite key.
- **Text from the LLM:** `{ }` shows it as plain text, so HTML in it can't run.

### Mistakes
- Wrote `reviews/id` instead of `reviews/:id`: it only matched the word "id".
- `useState<ReviewDetail>()` starts as `undefined`, so the `=== null` check
  never showed the loading message. `?.` hid the problem.
- Wrote `suggestion` instead of `{comment.suggestion}`: it showed the word.

## 2026-12-27 - Week 3: React dashboard, details and styling

### Concepts
- **`className`:** React's name for `class`, which is a JavaScript keyword.
- **`<a href>` or `<Link>`:** `<Link>` for pages in the app, `<a>` for other
  websites.
- **Formatting:** `toLocaleString()` follows the browser's settings (like
  `ToString("N0")`); `toFixed(1)` is `ToString("F1")`. JSON dates are text, so
  use `new Date(...)` first.

## 2026-12-27 - Week 3: list page banner and chart

### Concepts
- **Calculated values:** work them out from state while drawing, like a C#
  property with only a getter. Don't put them in `useState`.
- **`filter` and `reduce`:** LINQ's `Where` and `Sum`/`Aggregate`.
- **`style={{ height: ... }}`:** a style from a value, like `[style.height.%]`.
- **`toReversed()`** returns a copy. `reverse()` changes the original, and state
  must never be changed directly.
- **Sample data:** `npm run dev:sample` answers `/api` from a file, so the design
  can be built without fake rows in the database.

### Mistakes
- Put the banner under the list: components show in the order they're written.
- Named the file `FindingChart.tsx` but the component `FindingsChart`. Keep them
  the same, so imports are easy to guess.
- **`Array.from({ length: n }, (_, i) => ...)`** repeats an element n times, like
  `Enumerable.Range(0, n).Select(...)`.

## 2026-12-27 - Week 3: Docker

### Concepts
- **Image and container:** an image is the app plus everything it needs to run,
  read-only, like a class. A container is a running image, like an object.
- **Two stages:** the `sdk` image builds, the smaller `aspnet` image runs. The SDK
  and source code are not in the final image.
- **`restore`, `build`, `run`, `publish`:** download packages; compile; start the
  app; compile and collect everything to deploy in one folder.
- **Layers:** Docker reuses a step's saved result until something it depends on
  changes. Copying the `.csproj` before the code keeps the package download saved.
- **`.dockerignore`:** like `.gitignore`, for files Docker must not copy.
- **Settings:** environment variables; `Gemini__ApiKey` becomes `Gemini:ApiKey`.

### Mistakes
- Used `dotnet run` to build the image: it starts the app and never finishes.
- Used the `.slnx` as the entry point: it only lists projects. The compiled
  `ReviewPilot.Api.dll` is what runs.
- Named the file `DockerFile`: Windows doesn't mind, but Linux does.

### Quiz
- **Why two `FROM` lines?** One is for building and one for running. Correct.
- **Are packages downloaded again after changing `Program.cs`?** Didn't know. No:
  the `.csproj` didn't change, so Docker reuses the saved restore step.

### Real review in the container
- The container gave the same 4 findings on Linux as on my PC, and used at most
  352 MB of its 512 MB. That was one small file; a big PR needs more.
- **0 findings isn't proof:** the first PR was clean, so it couldn't show that the
  analyzers load on Linux. Test with a case that must find something.
- **Redelivering:** each delivery keeps its own response, so an old 202 can look
  new. Check the time and ID. Only `opened` events are reviewed.

## 2026-12-28 - Week 3: Neon and Render

### Concepts
- **Neon:** PostgreSQL hosted online. Only the connection string changes; the
  same `dotnet ef database update` creates the tables.
- **Render:** builds the `Dockerfile` from GitHub and runs the container.
  Secrets are environment variables, never files in the repo.
- **Commit email:** Git stores it in every commit, so check it (and search the
  history for secrets) before making a repo public.
- **Fail at startup:** `[Required]` only checks that a setting isn't empty. A
  broken connection string passed, then failed at the first database request.

### Mistakes
- Pasted a broken connection string into Render: `/health` was fine, but
  `/api/reviews` gave 500. The log named the exact problem.
- Copying a command replaced the connection string on the clipboard.

## 2026-12-28 - Week 3: Cloudflare Pages, CORS and CI

### Concepts
- **Build-time settings:** Vite copies `VITE_` values into the JavaScript when it
  builds, so a change needs a new build, and they can never be secrets.
- **CORS:** the API answered 200, but the browser hid the answer from the page until
  the API allowed the dashboard's address (`Dashboard__Origins__0` on Render).
- **Host for the API:** Render keeps the container running after the webhook's 202,
  so the background worker can finish. A function host like Vercel may pause it.
- **GitHub Actions:** a workflow has jobs, each on a fresh machine and running at
  the same time; steps run in order and stop at the first failure.
- **Service container:** a temporary PostgreSQL that exists only for the CI run.
- **Tests before deploy:** Render waits for CI; Cloudflare runs the tests in its
  build command, joined with `&&`.
- **Console errors:** check where one comes from. "message channel closed" is
  usually a browser extension, not the app.

### Checkpoint
- PR #11 was reviewed by the deployed app (CA2200 and RP0001) and saved. The eval
  scorecard matches the baseline: every check passed.

### Quiz
- **Without the connection string in `ci.yml`, is CI red or green?** Not sure. Green:
  the database tests are skipped, not failed, so CI looks fine without testing them.
- **`VITE_API_BASE_URL` changed but not rebuilt: which address is used?** Not sure.
  The old one: it was copied into the JavaScript when the site was built.

## 2026-12-29 - Week 4: AI suggestions, tried and not shipped

### What I built
- `AiSuggestionValidator`: a suggestion must quote a whole changed line exactly. This
  proves the code exists, not that the opinion is right.
- `EvalScorer.Caught`: were the planted design problems found, and what was extra?

### Results (Flash-Lite)
| Prompt | Fixes | Caught | Extra suggestions |
|---|---|---|---|
| Original (live) | 9/9 | - | - |
| Two jobs, numbered lines | 7/9 | 1/2 | 6 |
| + less noise, "always give the fix" | 8/9, 8/9 | 1/2, 1/2 | 2, 1 |
| + "one-line fix still counts" | 9/9, 8/9 | 1/2, 1/2 | 2, 2 |

Clean code never got a suggestion. I had set the bar before the last rounds (fixes 9/9,
clean code empty, extras mostly useful). It wasn't met, so it isn't shipped.

### Concepts
- **Test both directions:** planted problems and clean code. Otherwise a model that
  complains about everything gets a perfect score.
- **Don't leak the answer:** no hints in comments, file names or the prompt.
- **Let code do what code can:** numbering the diff lines beat asking for careful counting.
- **A bigger model isn't a fix for a prompt problem:** same result, about 10x slower.
- **Two jobs in one prompt** can make the first job worse.
- **Run it more than once:** the same prompt scored 9/9 and then 8/9.
- **A scorer has blind spots:** a missing fix showed as "-", "the warning is gone" isn't
  "the problem is fixed", and `Concise` counts the dots in `Task.Delay` as sentences.
- **`HashSet.Add`** returns false if the item was already there.

### Mistakes
- `&&` instead of `||`: "skip if either is blank" needs "or".
- Created the set inside the loop, so it forgot everything each time.
- Printed a list instead of its first item, and used `problems.Count` as the total.
- Ran the tests without saving the file, or while the build was failing.

## 2026-12-29 - Week 4: daily limit and install button

### Concepts
- **Count in the database:** `CountAsync` sends `SELECT count(*)`. `ToListAsync().Count`
  would download every row. A counter in memory would reset when Render restarts.
- **Midnight UTC:** Npgsql only accepts UTC times for this column type.
- **A component without state** is just a function that returns HTML. `<a>` for another
  website, `<Link>` inside the app.
- **Test what the user sees:** find "a link named Install on GitHub", not a CSS class.

### Mistakes
- `<=` instead of `>=`: it counted old reviews instead of today's. Later is bigger.
- `>` instead of `>=`: missed a review at exactly midnight. Check the first value of a range.
- Left the example's link and text in the component.

## 2026-12-29 - Week 4: Try again button and slow starts

### Concepts
- **Run an effect again:** change a value in its list. `[]` runs once, `[attempt]` runs
  again each time `attempt` changes.
- **`onClick={tryAgain}`** hands over the function; `tryAgain()` runs it while drawing.
- **Clean-up:** an effect can return a function that runs when the component disappears,
  like `ngOnDestroy` or `Dispose`. Here it cancels the timer.
- **A component's state goes when it does:** each new `LoadingMessage` starts its 5
  seconds again.
- **Fake clock in tests:** `vi.useFakeTimers()`, so nothing really waits.

### Mistakes
- `setTimeout(..., 5)` waits 5 milliseconds, not 5 seconds. It needs 5000.
- Left `____` in the code: the page crashed when it tried to show the error.
- Wrote the component but forgot to use it in the page. Its own tests couldn't notice.

## 2026-12-29 - Week 4: copy button

### Concepts
- **Clipboard:** `await navigator.clipboard.writeText(text)`. Say "Copied!" only after it
  has worked.
- **An effect that waits for something:** `if (!copied) return` with `[copied]` starts the
  timer only after a copy.
- **Name state as a yes/no question:** "should it say Copied! now?" makes `true` and
  `false` easier to get right.
- **Setting state to the value it already has** changes nothing, so React doesn't redraw.

### Mistakes
- Swapped `true` and `false`, so the button never changed.
- Wrote the component before using it in `CommentCard`, like `LoadingMessage`.

## 2026-12-29 - Week 4: reviews grouped by day

### Concepts
- **Grouping in one pass:** the reviews are already in date order, so only compare each one
  with the last group. `groups.at(-1)` is like `LastOrDefault()`.
- **`key`:** a name tag that is different for every item in the list and the same each
  time, like `track` in Angular's `@for`.
- **A `map` inside a `map`** is a nested `foreach`: days outside, reviews inside.
- **A table can have several `<tbody>` parts,** one per day here.

### Mistakes
- Made the list outside the function, so it kept the groups from earlier calls, like a
  `static` list. React calls the function every time it draws.

## 2026-12-29 - Week 4: detail page banner

### Concepts
- **Write a repeated piece once:** `Fact` shows one label and value, and the banner uses it
  seven times. Props are like method parameters.
- **`string | number`:** the value can be either type.
- **`<dl>`, `<dt>`, `<dd>`:** HTML for a list of labels and their values.
- **`slice(0, 7)`:** the first 7 characters, like `Substring(0, 7)`.

## 2026-12-29 - Week 4: findings list on the review page

### Concepts
- **`map(f => f.path)`** is `Select(f => f.Path)`, and **`filter`** is `Where`.
- **`[...new Set(list)]`** removes duplicates, like `Distinct().ToList()`.
- **`href="#abc"`** jumps to the element with `id="abc"`. The link and the comment both call
  `findingId`, so the names always match.
- **Test the pieces and the page:** the list's own tests can pass while the page never uses it.

### Mistakes
- Wrote `map(f => f)`, which keeps the whole finding, instead of `map(f => f.path)`.
  TypeScript said so: "Type 'FindingDto' is not assignable to type 'string'".

## 2026-12-29 - Week 4: sign-in step 1, one address

### Concepts
- **Reverse proxy:** the browser calls the dashboard's address, and a Cloudflare Worker passes
  `/api` on to Render (like YARP in .NET). Vite's `proxy` does the same locally.
- **Why:** browsers often block cookies between two sites. With one address, the sign-in
  cookie is accepted, and CORS is no longer needed.
- **`redirect: 'manual'`:** give a redirect to the browser instead of following it. Sign-in
  needs this, because the person has to go to GitHub, not the Worker.
- **Only pass on what is needed:** the Worker refuses everything outside `/api/`, so the
  webhook can't be reached through it.

## 2026-12-29 - Week 4: sign-in step 2, the API

### Concepts
- **OAuth code flow:** GitHub sends the person back with a one-time code; the API swaps the
  code and the client secret for a token, and uses it once to ask who they are.
- **Cookie vs JWT header:** the browser sends the cookie by itself, and `HttpOnly` keeps it
  away from JavaScript.
- **Claims:** facts about the signed-in person. `user.Identity?.Name` is the name claim.
- **401 vs 403:** "I don't know who you are" vs "I know, but you're not allowed".
- **Data Protection keys:** they protect the cookie. Kept in PostgreSQL, so people stay
  signed in when the API restarts. Stored unencrypted: fine for reviews of public code.
- **The redirect URI must match exactly,** so the code can't be sent to another site.

### Mistakes
- Opened `/api/me` on port 5224 (the API) instead of 5173 (the dashboard).
- A test caught `:443` in the redirect address, which GitHub would have refused.

## 2026-12-29 - Week 4: sign-in step 3, only your own reviews

### Concepts
- **IDOR (insecure direct object reference):** changing the number in an address shows someone
  else's data. Hiding it from the list is not enough: every endpoint must check.
- **One rule, one place:** the list and the detail endpoint both call `VisibleTo`.
- **404, not 403:** a 403 would tell a stranger that the review exists.
- **`IQueryable` + `Where`:** the filter becomes part of the SQL, so other people's reviews
  never leave the database.

### Mistakes
- Used the rule in the list but forgot the detail endpoint. The privacy test caught it.

## 2026-12-29 - Week 4: sign-in step 4, the button

### Concepts
- **Relative addresses:** `/api/me` uses the address the page is on, so the same code works
  locally and on the live site.
- **`onClick={signOut}`** gives React the function to run later; `signOut()` runs it at once.
- **`<a>` leaves the page, `<Link>` stays inside React.** Signing in has to leave the page.
- **Hiding a button is not security:** the API's `VisibleTo` rule does the protecting.

### Mistakes
- Called `/api/auth/login` (starts a sign-in) instead of `/api/me` (asks who is signed in).

## 2026-12-29 - Week 4: login page and logo

### Concepts
- **Lifting state up:** the top bar and the login page both need to know who is signed in, so
  `App` asks once (`useMe`) and passes the answer down as props. Angular: a shared service.
- **`<Navigate>`** sends people to another page while React is drawing.
- **`&&` in JSX:** show this only if everything before it is true.
- **Don't wait when you don't have to:** the login page shows at once, even if the API is asleep.
- **Many failing tests often have one cause.** Read the TypeScript error first.

### Mistakes
- Left a `____` in `App.tsx`: 15 tests failed, because `App` could not be drawn at all.

## 2026-12-29 - Week 4: new design

### Concepts
- **`children`:** whatever is between a component's tags, like `<ng-content>` in Angular.
- **Reuse small pieces:** `Fact` shows the review's details and now the list page's numbers.
- **Fonts must be loaded:** naming Geist in the CSS did nothing until the font was in the project.
- **Show the product:** the login page has a real example of a comment and its fix.
- **The eval numbers on the login page are typed in:** update them when the scorecard changes.

### Mistakes
- Used `totalFindings` for "Reviews" instead of `reviews.length`. The page still looked fine;
  only the test showed it was wrong.

## 2026-12-29 - Week 4: more rules

### Concepts
- **`async void`:** the caller can't `await` it or catch its exceptions, so an error can crash the
  app. Return `Task`. Event handlers are the exception: they have to return void.
- **A Roslyn rule** looks at one kind of syntax, leaves early when the code is fine, and reports
  what's left.
- **Choosing rules:** tried 33 on small bugs and on real code. A rule had to find its bug from the
  changed file alone. Style, speed-only and noisy rules were left out.
- **Check the check:** "no complaints" only means something once a planted bug is found.

### Mistakes
- The `Concise` scorer counted the dot in `Stream.Read` as the end of a sentence, so a good
  comment failed. A failing score can be the scorer's fault: read the output first.

## 2026-12-29 - Week 4: missed webhooks

### Concepts
- **GitHub never retries a webhook.** It gives up after 10 seconds, and Render needs longer than
  that to wake up. The app can list its deliveries and ask for a resend, for 3 days.
- **Idempotent:** doing something twice has the same result as doing it once. A resend can be a
  duplicate, so `HasReviewAsync` had to come before the resend feature.
- **`AnyAsync`** becomes SQL `EXISTS`: it answers yes or no without loading the review.
- **`GroupBy`, then `Where` on the group,** is like SQL `GROUP BY ... HAVING`. One event can have
  several attempts, so judge the group, not the row.
- **A pure function** (`MissedDeliveries.Select`) needs no GitHub, so its tests take milliseconds.
- **An exception that escapes a `BackgroundService`** stops the whole app: catch and log it.

### Live test
- PR #14, opened while Render was asleep, got one review after 52 seconds. The log also said
  "Skipped ... it already has a review", so the event arrived twice.
- Render probably held the first request and passed it on after waking (not confirmed in the
  logs). If so, the resend was only a safety net here, and the duplicate check did the real work.

### Mistakes
- Used `Any` instead of `AnyAsync`: it works, but blocks the thread, and the compiler says nothing.
- Grouped by `Id` (different for every attempt) instead of `Guid` (the same for one event).
- Wrote "any attempt succeeded" where the rule was "no attempt succeeded": a missing `!`.

### Quiz
- Not answered yet: what `Select` returns for a 504 followed by a 202, and when a PR would get
  two reviews without `HasReviewAsync`.

## 2026-12-29 - Week 4: severity

### Concepts
- **A fixed table, not the AI,** decides the severity: free, testable, and always the same answer.
- **Look it up, don't store it:** the level depends only on the rule id, so there was no migration
  and old reviews have a severity too.
- **`GetValueOrDefault(key, fallback)`** does one lookup and never throws. Without a fallback it
  returns the enum's first value, `Low`, which would make an unknown rule look harmless.
- **`JsonStringEnumConverter`** sends an enum as text. By default .NET sends a number.
- **Union type** (`'Low' | 'Medium' | ...`): like a C# enum, but the values are plain text.
- **`className={`severity ${severity}`}`:** the class is the same word as the data, so no `if`.
- **Changing a test is right** when the behaviour changed on purpose. Fix the code first, so the
  test doesn't end up expecting a mistake.

### Mistakes
- Typed `High` as fixed text in the label, so every finding said "High". Values need `{ }` in JSX.
- JSX drops a line break between two elements, so "CA2016 Medium" became "CA2016Medium": `{' '}`.

### Quiz
- Not answered yet.

## 2026-12-29 - Week 4: hardcoded secrets (RP0003)

### Concepts
- **Syntax nodes:** `var password = "x"` is a `VariableDeclarator` with an `Identifier` and an
  `Initializer`. A rule registers for the kinds of node it wants, like subscribing to an event.
- **One shared check, four shapes:** variable, property, assignment and connection string.
- **Never repeat the secret** in the message, or the review copies it into more places.
- **Deleting a secret isn't enough:** it stays in the Git history, so it has to be changed.
- **Try a rule on real code:** about 7,400 files from four projects gave 6 findings. 3 were fair,
  1 false alarm was fixed, and 2 were left, because a special case could hide real passwords.
- **Few false alarms doesn't mean nothing is missed.** Not found: secrets with spaces, default
  parameter values, strings joined together.

### Eval
- 15/15 found, 15/15 explained, 10/10 fixes, 15/15 short. Same prompt as before. For RP0003
  Gemini gave no made-up fix and didn't repeat the password (one case, one run).

Claude wrote this rule.

## 2026-12-29 - Week 4: 92 rules and checked fixes

### Concepts
- **Implicit usings:** modern projects don't write `using System;`, and we see only the changed
  files, so Roslyn didn't know `Task` or `Exception`. Many rules, even `throw ex;`, found nothing.
  The analysis now adds those lines itself. My tests had missed it, because they all had `using`.
- **Measure before adding:** every .NET rule ran on real code. Noisy ones stayed out (CA5394: every
  `Random`). The final 92 rules gave 56 findings in 1,756 files.
- **Compiler warnings are rules too:** CS4014 (missing `await`) or CS0665 (`if (a = b)`).
- **A base class** (`CustomRule`) holds what every rule needs, so each rule is only its own check.
- **A limit of 20:** too many comments hide the important ones.
- **Verify the AI's output:** Gemini's fix goes into the file, and Roslyn runs again. A fix that
  breaks the syntax or doesn't help is dropped, and the comment stays.
- **One check, used twice:** the app and the eval share `SuggestionChecker`.

### Eval
- 23 cases: 21/21 found, 21/21 explained, 14/15 fixes, 21/21 short. The failing fix was a correct
  line in the wrong place (RP0012). The score is for Gemini's own answer, before the app's check.

### Limits
- Wrong names in a fix aren't caught: they could be in a file we don't see.
- Not covered: missing authorization, missing tests, wrong business logic.

Claude wrote these rules.

## 2026-12-29 - Week 4: reviewing new pushes

### Concepts
- **`synchronize`** is GitHub's name for "new commits were pushed to the pull request".
- **Review only what's new:** a line counts if it changed since the last review and is part of the
  pull request. In LINQ: one `Intersect`. Without the second half, merging `main` would get other
  people's code reviewed.
- **`null` and empty are different answers:** no changed lines means "nothing changed", `null` means
  "I can't tell" (after a force push).
- **`Select` before `FirstOrDefaultAsync`:** the database sends one column, not the whole review.
- **`&&` comes before `||`,** so `A && (B || C)` needs its brackets.

### Mistakes
- Me: the query for the last review had no sort, so it returned the oldest one. "First" means
  nothing without `OrderBy`. The test caught it, because it saves the reviews out of order.
- Claude: the plan skipped force pushes, but then every later push would have been skipped too.
  Fixed by comparing with the event's `before` commit.

I wrote the query and the change to `MissedDeliveries`. Claude wrote the GitHub class and the handler.

## 2026-12-30 - Week 4: the daily limit message

### Concepts
- **Silence looks like a bug:** the first pushes on PR #20 got no review, and we searched for an error.
  It was only the daily limit. Now ReviewPilot says so on the pull request.
- **A hidden marker:** GitHub doesn't show `<!-- ... -->`, but the app can find it again. So it knows
  that the message is already there, without a database table.
- **A constant for a shared value:** the text that is posted and the text that is searched must be
  the same, so the marker is written once.
- **`try/catch` only where a failure doesn't matter:** a failed message is logged, a failed review
  still goes to the worker.

### Mistakes
- Me: `Body == LimitMarker` instead of `Body.Contains(LimitMarker)`. It was always false, so the
  message would have been posted after every push.
- Me: `.Date` ignores the time zone. `.UtcDateTime.Date` is the day in UTC, which is what the limit counts.
- Me: a missing `;`. Running `dotnet build` first shows such errors with the line number.
- Claude: guessed twice why PR #20 had no review (deploy too slow, then a missing permission) before
  checking the daily count. Check the simple, visible facts first.

I wrote `LimitBody` and `PostedToday`. Claude wrote the GitHub part and the handler.

## 2026-12-30 - Week 4: paging on the review list

### Concepts
- **Loading on a click:** `useEffect` runs when the page appears (like `ngOnInit`), a handler such as
  `showMore` runs when someone clicks (like `(click)`).
- **A new list for React:** React compares the old and new list. `push` keeps the same list, so nothing
  is drawn again. `[...shown, ...newOnes]` makes a new one.
- **`filter` and `some`** are `Where` and `Any`. They return a result and don't change the list.
- **One state, one question:** `loadingMore` answers "is the next page on its way?". The first load
  has its own `loading` and `failed`.
- **Pages can move:** a new review pushes everything down one place, so page 2 can repeat a review.
  `addPage` compares the ids.
- **Totals come from the database:** the page can't count reviews it hasn't loaded. EF Core counts
  inside the `jsonb` column.

### Mistakes
- Me: `fetch('/api/reviews')` without `?page=`, so the click loaded page 1 again.
- Me: called `addPage(...)` without using its result. It needs `setReviews(addPage(...))`.
- Me: `disabled={reviews.length == 0}` is never true there. The right question is `loadingMore`.
- Claude: showed the button while fewer reviews were loaded than exist. If a review arrives while
  you read, that never ends. The right question is "was that the last page?".
- Claude: the chart started at the oldest bars and hid the newest. The tests were green; only a
  picture showed it.

I wrote `addPage`, `showMore`, the button and its states. Claude wrote the totals, styles and sample data.

## 2026-12-30 - Week 4: faster tests

### Concepts
- **Measure first:** the test report has the time of every test. 18 of 475 tests took three quarters
  of the time.
- **The cause:** when the API starts, it loads the keys for the sign-in cookies from the database.
  Tests without a database waited about 10 seconds before the API gave up.
- **A fake:** `KeysInMemory` keeps the keys in a list. It's like a mock, but written by hand.
- **Fix the test setup, not the app:** the live app still needs its keys in the database, or every
  restart would sign everyone out.

### Result
- All tests: from 73 seconds to 23-28, with the same 475 tests.

Claude wrote this change.

## 2026-12-30 - Week 4: say what was fixed

### Concepts
- **Compare by counting:** lines move with every push, so "line 14" doesn't identify an issue. Per rule,
  reported minus found now is what is fixed.
- **`GroupBy` + `Sum`:** one group per rule, one number per group, then the total.
- **`Math.Max(0, x)`:** a rule found more often than before must not cancel the fix of another one.
- **`switch` expression:** the first line that fits wins, so the order matters. `{ Fixed: 0 }` compares a
  property with a fixed value; `when` is for everything else.
- **Say nothing when you can't be sure:** in a very large pull request some files aren't read, and an
  issue in one of them would look fixed.

### Limits
- "Fixed" means "no longer found". Deleting the code counts too.

Claude showed me `Compare` and filled in `FixedSentence`. Claude also wrote the handler and the GitHub part.

## 2026-12-31 - Week 4: a review without Gemini

### Concepts
- **Fallback:** a plan B. If Gemini fails after its retries, the pull request gets Roslyn's own messages
  instead of nothing. It's like returning cached data in a `catch`.
- **Retry first, then fall back:** Polly handles short problems (busy, slow). The fallback is for when
  that didn't help.
- **Where to catch:** in the handler, not in `GeminiReviewer`. The eval uses `GeminiReviewer` too, and
  it must see the failures, or the scores would be wrong.
- **`Select` for mapping:** one `Finding` in, one `ReviewComment` out, like entities to DTOs.

### Mistakes
- Claude: the `@octocat` test used the default text comparison, which ignores the invisible character
  after the "@". It would have failed with correct code. It needs `StringComparison.Ordinal`.

I wrote `FallbackReview.From`. Claude wrote the handler and the tests.

## 2026-12-31 - Week 4: show in the dashboard what is fixed

### Concepts
- **What isn't saved can't be shown:** the app said "3 of 3 fixed" on GitHub but didn't store it, so the
  dashboard still showed the old problems. I noticed this by asking how a fixed pull request looks.
- **`ExecuteUpdateAsync`:** one SQL `UPDATE` for many rows, without loading them first.
- **Nullable columns:** null means "not known", which is different from 0 fixed. Old rows need no value,
  so the migration is safe for existing data.
- **Database first, then code:** new code reads the new columns, so they must exist before the deploy.
  Old code doesn't mind extra columns.
- **`return null` in React:** the component draws nothing, like a false `@if` in Angular.
- **`!fixes`** is true for both `null` and `undefined`.

### Mistakes
- Claude: ran two halves of the tests at once, and both used the same test database, so good code looked
  broken. Tests that share a database must run one after the other.

I had the idea and wrote `FixLabel`. Claude wrote the database, handler, API and the rest of the dashboard.

## 2026-12-31 - Week 4: more fixes, and safer ones

### Concepts
- **A score only shows what it counts:** the eval said 14 of 15 fixes worked, but it never counted the
  fixes that were missing. I noticed those on a real pull request.
- **Make the test fail first:** the new "offered" check gave 14 of 18 before I changed the prompt.
- **An exception in a prompt is a way out:** "return null if ..." made Gemini give up on easy fixes. "Null for
  a hardcoded secret" also removed the fix for a logged password (0 of 5). Without the exception: 5 of 5.
- **The JSON schema is part of the prompt:** Gemini reads the `[Description]` of each field too.
- **Let the model write and let code decide:** a fixed list in C# is always the same, a prompt isn't.
- **Read the answers, not only the scores:** three wrong fixes passed every check, such as
  `Format("Order {0} for {1}", orderId, orderId)`.
- **Compare errors before and after:** unknown types are errors in both, so only new errors count.

### Result (gemini-3.5-flash-lite, 68 calls)
- Fix offered where one line is enough: from 14 of 17 to 17 of 17. All of them work.
- One run on small cases that were also used to improve the prompt, so real code will score lower.

I found the problem and added `Offered` with Claude's answer. Claude wrote the prompt, the list and the checks.

## 2026-12-31 - Week 4: hide secrets from Gemini

### Concepts
- **Send only what is needed:** Gemini got the changes of every file, also settings files with passwords.
  Now it gets only C# code, and just the names of the other files.
- **Hide first, then cut:** if a long diff is cut first, half a password can be left without its closing
  quote, and then it isn't recognised.
- **`Regex.Replace` with a function:** for each match, code decides what to put there.
- **Hiding data changes what the model believes:** Gemini saw `***` and called the real password a
  "placeholder" (3 of 3). One sentence that explains `***` fixed it (3 of 3).
- **Add a note only when it's needed:** all other reviews send the same text as before, so their
  eval results still count.
- **Hidden text must not come back:** a suggested fix with `***` in it would overwrite the real code.

### Limits
- A secret is recognised by its name or in a connection string. A key in a variable called `x` is still sent.
- The code still passes through Render, so this alone doesn't make the app ready for private company code.

I asked how a company could use the app without leaking code, and wrote `ShouldHide`. Claude wrote the rest.

## 2026-12-31 - Week 4: "Learn more" links

### Concepts
- **RAG:** find the right text first, then give it to the AI. We don't need it to find problems: Roslyn does
  that with fixed rules, and 79 of the 92 come from Microsoft.
- **Links come from code, not from the AI:** a model can invent a link that looks real.
- **Check links by opening them:** CS8509 has no page of its own, and the guessed page for CS0251 was about
  something else.
- **`value && (...)` in React:** show this only if there is a value, like `@if` in Angular.
- **`aria-label`:** what a screen reader says. "Learn more about CA2200" is clearer than only "Learn more".
- **Show the running version (`/health`):** two live tests were done by the old version, because a deploy
  takes some minutes after CI.

I asked where the rules come from, and wrote the link in `CommentCard`. Claude wrote the rest.
