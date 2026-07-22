# http-query-net

> An educational, runnable demo of the **HTTP `QUERY`** method in **.NET 10** —
> server, client, an interactive browser playground, tests, and .NET Aspire
> orchestration. Built to be *read* as much as *run*: the git history walks you
> through it one chapter at a time.

## Why this repo exists

`GET` can't carry a body (well, it shouldn't), so complex searches hit URL-length
limits and awkward query-string encoding. `POST` has a body, but it's neither
safe, idempotent, nor cacheable — using it for reads lies about your intent to
every cache, proxy, and reader in between.

`QUERY` is the missing verb: **safe, idempotent, and cacheable — with a request
body.** It's exactly the tool for rich, bulk, read-only queries.

This repo shows how to use it *today* with .NET 10.

## Status

🚧 Work in progress — being built commit by commit as a guided tour.
See the `git log` for the story so far.

## License

MIT — see [LICENSE](LICENSE).
