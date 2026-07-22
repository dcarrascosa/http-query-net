# The HTTP `QUERY` method, in depth

**Language:** **English** · [Español](http-query.es.md)

A companion to the code in this repo. If you've skimmed the [README](../README.md),
this is the "why" behind every design choice.

## The gap `QUERY` fills

Every HTTP method is defined by three properties ([RFC 9110 §9.2](https://www.rfc-editor.org/rfc/rfc9110.html)):

- **Safe** — the request is read-only; it doesn't change server state.
- **Idempotent** — sending it once or many times has the same effect, so it can
  be retried automatically.
- **Cacheable** — the response may be stored and reused.

`GET` is all three, but [it has no defined semantics for a request body](https://www.rfc-editor.org/rfc/rfc9110.html#name-get).
`POST` can carry a body but is none of the three. For a **read** that needs a
body, you were forced to give something up.

```mermaid
flowchart TD
    A[Need a read with complex criteria] --> B{Fits in a URL?}
    B -->|Yes| C[GET with query string]
    B -->|No| D{Which verb?}
    D -->|POST| E["❌ not safe / idempotent / cacheable<br/>lies about intent"]
    D -->|QUERY| F["✅ safe + idempotent + cacheable<br/>criteria in the body"]
```

`QUERY` ([RFC 10008](https://datatracker.ietf.org/doc/rfc10008/), Proposed
Standard, June 2026) is defined as safe and idempotent, with the query criteria
carried in the request content instead of the URI.

## The three verbs side by side

| | `GET` | `POST` | `QUERY` |
| --- | :---: | :---: | :---: |
| Safe (read-only) | ✅ | ❌ | ✅ |
| Idempotent (retry-safe) | ✅ | ❌ | ✅ |
| Cacheable | ✅ | ⚠️ rarely | ✅ |
| Request body | ❌ undefined | ✅ | ✅ |
| Criteria visible in URL | ✅ (a downside for secrets) | ❌ | ❌ |
| Length limit | ⚠️ URL limits | ✅ none | ✅ none |

## When should I actually use `QUERY`?

**Reach for it when a read needs a body:**

- Bulk lookups — "give me these 300 ids."
- Faceted / structured search — nested filters, ranges, sort specs.
- Queries with sensitive terms you'd rather keep out of URLs and logs.
- GraphQL-style or search-DSL endpoints that today (mis)use `POST`.

**Don't bother when:**

- The criteria comfortably fit a query string — plain `GET` is simpler and
  universally supported.
- The operation actually writes — that's `POST` / `PUT` / `PATCH`.

## How this repo demonstrates each guarantee

- **Safe & idempotent** — `ProductCatalog.Query` is a pure function of its input.
  The integration test `Query_is_idempotent` sends the same body twice and
  asserts byte-for-byte identical responses.
- **Retry-safe in practice** — the client attaches the standard resilience
  handler (retries + circuit breaker). Retrying is only correct *because* QUERY
  is idempotent.
- **Body-carried criteria** — both the server (`[FromBody] ProductQuery`) and the
  client (`JsonContent.Create(query)`) move the whole query through the body.

## Caching notes

QUERY responses are cacheable, but a cache key derived from a URL alone isn't
enough — two QUERY requests to the same URL can differ entirely by body. RFC
10008 addresses this with a mechanism that lets the origin advertise a
`Content-Location` identifying the query result as a resource, so downstream
caches can key on it.

This demo implements exactly that. Every QUERY response carries:

```
Cache-Control: public, max-age=60
Content-Location: /products/query-results/{base64url-encoded-query}
```

The advertised path is a plain **GET** route that reproduces the same result
byte for byte, so any URL-keyed cache (CDN, proxy, browser) can store and serve
it. The integration tests `Query_response_advertises_cacheability` and
`Content_location_resolves_to_the_same_result_via_get` pin this behaviour down.

> In production you'd typically persist a query id or hash instead of encoding
> the whole query into the path — the demo encodes it to stay stateless.

## Production checklist

Support is real in the runtime, but the surrounding ecosystem is still catching
up. Before shipping QUERY on a public edge:

- [ ] **CDN / reverse proxy** — confirm the method is passed through, not dropped.
      Many default allow-lists don't include `QUERY` yet.
- [ ] **WAF** — some web application firewalls reject unknown methods outright;
      add an explicit rule.
- [ ] **Load balancers / API gateways** — check method allow-lists and any
      caching rules keyed only on the URL.
- [ ] **CORS** — `QUERY` is not a [CORS-safelisted method](https://developer.mozilla.org/docs/Glossary/CORS-safelisted_request_header),
      so cross-origin calls trigger a preflight `OPTIONS`. Make sure your CORS
      policy lists `QUERY` under allowed methods. (Same-origin calls, like this
      repo's playground, need nothing.)
- [ ] **OpenAPI / client generators** — tooling coverage for QUERY is uneven; a
      custom-verb endpoint may not show up in generated specs/clients yet.
- [ ] **Client libraries** — `HttpClient` (.NET 10) is fine; for older stacks use
      `new HttpMethod("QUERY")`. Some GUI tools (Postman, browser dev UIs) may not
      expose QUERY in their dropdowns.
- [ ] **Observability** — verify your logging/metrics don't bucket unknown methods
      into an "other" catch-all.

## References

- [RFC 10008 — The HTTP QUERY Method](https://datatracker.ietf.org/doc/rfc10008/)
- [RFC 9110 — HTTP Semantics (safe/idempotent/cacheable)](https://www.rfc-editor.org/rfc/rfc9110.html)
- [`HttpMethod.Query`](https://learn.microsoft.com/dotnet/api/system.net.http.httpmethod.query?view=net-10.0)
  · [`HttpMethods.Query`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.httpmethods.query?view=aspnetcore-10.0)
