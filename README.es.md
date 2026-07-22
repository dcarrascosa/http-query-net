# http-query-net

[![CI](https://github.com/dcarrascosa/http-query-net/actions/workflows/ci.yml/badge.svg)](https://github.com/dcarrascosa/http-query-net/actions/workflows/ci.yml)

**Idioma:** [English](README.md) · **Español**

![HTTP QUERY — el verbo que le faltaba a HTTP: lecturas con body, sin renunciar a nada. Seguro, idempotente, cacheable y con body.](docs/og-image.png)

> Un recorrido práctico y **ejecutable** por el método HTTP **`QUERY`** en
> **.NET 10** — servidor, cliente tipado, un playground interactivo en el
> navegador, tests de integración y orquestación con **.NET Aspire** en un solo
> comando.
>
> Está hecho para *leerse* tanto como para *ejecutarse*: cada commit es un
> capítulo, así que `git log --reverse` te guía desde una carpeta vacía hasta un
> sistema funcionando.

---

## Por qué existe `QUERY`

Necesitas lanzar una **búsqueda rica de solo lectura** — muchos ids, varias
facetas, un rango de precios, ordenación, paginación. Tienes dos opciones
clásicas, y ambas son malas:

| Enfoque | El problema |
| --- | --- |
| **`GET` con query string** | Los criterios complejos inflan la URL. Chocas con los [límites de longitud de URL](https://en.wikipedia.org/wiki/Query_string#Limitations), peleas con la codificación de arrays/objetos, y filtras valores de búsqueda a logs e historial del navegador. Un body en `GET` no tiene semántica definida. |
| **`POST` con body** | Espacio para cualquier consulta — pero `POST` **no es seguro, ni idempotente, ni cacheable**. Acabas de decirle a cada caché, proxy y lector que esta lectura *cambia estado*. Reintentar se vuelve arriesgado; cachear, imposible. |

`QUERY` ([RFC 10008](https://datatracker.ietf.org/doc/rfc10008/), junio 2026) es
el verbo diseñado exactamente para ese hueco:

| Método HTTP | Seguro | Idempotente | Cacheable | Body en la petición |
| --- | :---: | :---: | :---: | :---: |
| `GET` | ✅ | ✅ | ✅ | ❌ (indefinido) |
| `POST` | ❌ | ❌ | ⚠️ rara vez | ✅ |
| **`QUERY`** | ✅ | ✅ | ✅ | ✅ |

> **QUERY es "un `GET` al que se le permite llevar body".** Las mismas
> garantías de solo lectura, sin límites de URL.

La inmersión a fondo está en **[docs/http-query.es.md](docs/http-query.es.md)**.

---

## Qué hay en este repo

```
src/
  HttpQueryDemo.Contracts/       DTOs compartidos (ProductQuery, ProductQueryResult, Product)
  HttpQueryDemo.Api/             Minimal API: endpoint QUERY + playground interactivo
  HttpQueryDemo.Client/          App de consola: HttpMethod.Query vía HttpClient tipado
  HttpQueryDemo.ServiceDefaults/ Defaults compartidos de Aspire (telemetría, health, discovery)
  HttpQueryDemo.AppHost/         Orquestador Aspire (un comando lo levanta todo)
tests/
  HttpQueryDemo.Tests/           Tests de integración xUnit sobre el endpoint QUERY
docs/
  http-query.es.md               Los conceptos, a fondo, más un checklist de producción
```

---

## Requisitos

- [SDK de .NET 10](https://dotnet.microsoft.com/download) (`dotnet --version` → `10.0.x`)
- Para la experiencia Aspire, confía una vez en el certificado de desarrollo local:
  ```bash
  dotnet dev-certs https --trust
  ```

---

## Ejecútalo

### Opción A — todo a la vez (.NET Aspire) 🚀

```bash
dotnet run --project src/HttpQueryDemo.AppHost
```

Abre el **dashboard de Aspire**. Verás dos recursos: `catalog-api` y
`catalog-client`. El cliente espera a que la API esté sana y entonces ejecuta
sus escenarios QUERY una vez — observa los logs y trazas fluir por el
dashboard. Abre la URL del recurso de la API para llegar al playground.

### Opción B — API + playground en el navegador

```bash
dotnet run --project src/HttpQueryDemo.Api
```

Después abre **http://localhost:5011**. Construye una consulta, pulsa
**Send QUERY**, y mira cómo el navegador lanza una petición `QUERY` real (sí,
`fetch` envía verbos personalizados). La página muestra la línea de petición en
crudo, la respuesta JSON y los resultados renderizados.

### Opción C — solo el cliente de consola

Con la API ya corriendo (Opción B), en otra terminal:

```bash
dotnet run --project src/HttpQueryDemo.Client
```

### Ejecutar los tests

```bash
dotnet test
```

---

## Cómo funciona

### Servidor — `HttpMethods.Query` + `MapMethods`

ASP.NET Core 10 incluye la constante de primera clase `HttpMethods.Query` (y
`HttpMethods.IsQuery(...)`), así que registras el verbo sin strings mágicos:

```csharp
app.MapMethods("/products/query", [HttpMethods.Query],
    (ProductCatalog catalog, [FromBody] ProductQuery query) =>
        Results.Ok(catalog.Query(query)));
```

El `ProductQuery` se enlaza directamente desde el body JSON — las minimal APIs
tratan un body QUERY exactamente igual que uno de POST, sin manejo especial.
→ [`ProductQueryEndpoints.cs`](src/HttpQueryDemo.Api/Endpoints/ProductQueryEndpoints.cs)

### Cliente — `HttpMethod.Query`

.NET 10 añade la propiedad estática `HttpMethod.Query`:

```csharp
using var request = new HttpRequestMessage(HttpMethod.Query, "products/query")
{
    Content = JsonContent.Create(query),
};
var response = await http.SendAsync(request);
```

Como QUERY es **idempotente**, el cliente añade reintentos con el handler de
resiliencia estándar — algo que nunca deberías hacer a ciegas con `POST`.
→ [`CatalogClient.cs`](src/HttpQueryDemo.Client/CatalogClient.cs)

> ¿Antes de .NET 10? La misma petición en el cable es `new HttpMethod("QUERY")`.

### Navegador — `fetch({ method: "QUERY" })`

La Fetch API envía sin problema cualquier método válido, así que el navegador
es un cliente QUERY de primera clase sin polyfill:

```js
await fetch("/products/query", {
  method: "QUERY",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify(query),
});
```

→ [`wwwroot/index.html`](src/HttpQueryDemo.Api/wwwroot/index.html)

---

## Soporte en .NET de un vistazo

| Pieza | Dónde | Desde |
| --- | --- | --- |
| `HttpMethod.Query` | `System.Net.Http` (cliente) | .NET 10 |
| `HttpMethods.Query` / `HttpMethods.IsQuery` | `Microsoft.AspNetCore.Http` | ASP.NET Core 10 |
| Registrar el endpoint | `MapMethods(ruta, [HttpMethods.Query], …)` | funciona hoy |

El ecosistema (tooling OpenAPI, CDNs, WAFs, algunas UIs de desarrollo) aún se
está poniendo al día — mira el [checklist de producción](docs/http-query.es.md#checklist-de-producción).

---

## El tour commit a commit

La historia de este repo es el tutorial. Léela en orden:

```bash
git log --reverse --oneline
```

Cada commit compila y añade exactamente una idea — scaffold → contratos → el
endpoint QUERY → el playground → el cliente → Aspire → tests → esta
documentación.

---

## Lecturas adicionales

- [RFC 10008 — The HTTP QUERY Method](https://datatracker.ietf.org/doc/rfc10008/)
- [Referencia de API de `HttpMethod.Query`](https://learn.microsoft.com/dotnet/api/system.net.http.httpmethod.query?view=net-10.0)
- [Referencia de API de `HttpMethods.Query`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.httpmethods.query?view=aspnetcore-10.0)
- [Soporte HTTP en .NET](https://learn.microsoft.com/dotnet/fundamentals/networking/http/http-overview)

## Licencia

MIT — mira [LICENSE](LICENSE).
