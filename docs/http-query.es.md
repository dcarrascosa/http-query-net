# El método HTTP `QUERY`, a fondo

**Idioma:** [English](http-query.md) · **Español**

Un acompañante del código de este repo. Si ya has ojeado el
[README](../README.es.md), esto es el "porqué" de cada decisión de diseño.

## El hueco que llena `QUERY`

Cada método HTTP se define por tres propiedades ([RFC 9110 §9.2](https://www.rfc-editor.org/rfc/rfc9110.html)):

- **Seguro** — la petición es de solo lectura; no cambia el estado del servidor.
- **Idempotente** — enviarla una o muchas veces tiene el mismo efecto, así que
  puede reintentarse automáticamente.
- **Cacheable** — la respuesta puede almacenarse y reutilizarse.

`GET` es las tres cosas, pero [no tiene semántica definida para un body](https://www.rfc-editor.org/rfc/rfc9110.html#name-get).
`POST` puede llevar body pero no es ninguna de las tres. Para una **lectura**
que necesita body, estabas obligado a renunciar a algo.

```mermaid
flowchart TD
    A[Necesito una lectura con criterios complejos] --> B{¿Cabe en una URL?}
    B -->|Sí| C[GET con query string]
    B -->|No| D{¿Qué verbo?}
    D -->|POST| E["❌ ni seguro / idempotente / cacheable<br/>miente sobre la intención"]
    D -->|QUERY| F["✅ seguro + idempotente + cacheable<br/>criterios en el body"]
```

`QUERY` ([RFC 10008](https://datatracker.ietf.org/doc/rfc10008/), Proposed
Standard, junio 2026) se define como seguro e idempotente, con los criterios de
consulta transportados en el contenido de la petición en lugar de la URI.

## Los tres verbos frente a frente

| | `GET` | `POST` | `QUERY` |
| --- | :---: | :---: | :---: |
| Seguro (solo lectura) | ✅ | ❌ | ✅ |
| Idempotente (reintentos seguros) | ✅ | ❌ | ✅ |
| Cacheable | ✅ | ⚠️ rara vez | ✅ |
| Body en la petición | ❌ indefinido | ✅ | ✅ |
| Criterios visibles en la URL | ✅ (un problema para datos sensibles) | ❌ | ❌ |
| Límite de longitud | ⚠️ límites de URL | ✅ ninguno | ✅ ninguno |

## ¿Cuándo debería usar `QUERY` de verdad?

**Recurre a él cuando una lectura necesita body:**

- Búsquedas masivas por id — "dame estos 300 ids".
- Búsqueda facetada / estructurada — filtros anidados, rangos, ordenaciones.
- Consultas con términos sensibles que prefieres mantener fuera de URLs y logs.
- Endpoints estilo GraphQL o con DSL de búsqueda que hoy (mal)usan `POST`.

**No te molestes cuando:**

- Los criterios caben cómodamente en una query string — un `GET` normal es más
  simple y está soportado universalmente.
- La operación realmente escribe — eso es `POST` / `PUT` / `PATCH`.

## Cómo demuestra este repo cada garantía

- **Seguro e idempotente** — `ProductCatalog.Query` es una función pura de su
  entrada. El test de integración `Query_is_idempotent` envía el mismo body dos
  veces y comprueba respuestas idénticas byte a byte.
- **Reintentos seguros en la práctica** — el cliente añade el handler de
  resiliencia estándar (reintentos + circuit breaker). Reintentar solo es
  correcto *porque* QUERY es idempotente.
- **Criterios en el body** — tanto el servidor (`[FromBody] ProductQuery`) como
  el cliente (`JsonContent.Create(query)`) mueven toda la consulta por el body.

## Notas sobre caché

Las respuestas QUERY son cacheables, pero una clave de caché derivada solo de la
URL no basta — dos peticiones QUERY a la misma URL pueden diferir por completo
en el body. El RFC 10008 lo resuelve con un mecanismo que permite al origen
anunciar un `Content-Location` que identifica el resultado de la consulta como
un recurso, de modo que las cachés intermedias puedan usarlo como clave.

Esta demo implementa exactamente eso. Cada respuesta QUERY lleva:

```
Cache-Control: public, max-age=60
Content-Location: /products/query-results/{consulta-codificada-base64url}
```

La ruta anunciada es un **GET** normal que reproduce el mismo resultado byte a
byte, así que cualquier caché con clave por URL (CDN, proxy, navegador) puede
almacenarlo y servirlo. Los tests de integración
`Query_response_advertises_cacheability` y
`Content_location_resolves_to_the_same_result_via_get` fijan este comportamiento.

> En producción normalmente persistirías un id o hash de la consulta en lugar de
> codificarla entera en la ruta — la demo la codifica para mantenerse sin estado.

## Checklist de producción

El soporte en el runtime es real, pero el ecosistema alrededor aún se está
poniendo al día. Antes de desplegar QUERY en un edge público:

- [ ] **CDN / reverse proxy** — confirma que el método pasa a través y no se
      descarta. Muchas allow-lists por defecto aún no incluyen `QUERY`.
- [ ] **WAF** — algunos firewalls de aplicaciones web rechazan métodos
      desconocidos de plano; añade una regla explícita.
- [ ] **Balanceadores / API gateways** — revisa las allow-lists de métodos y
      cualquier regla de caché con clave basada solo en la URL.
- [ ] **CORS** — `QUERY` no es un [método CORS-safelisted](https://developer.mozilla.org/docs/Glossary/CORS-safelisted_request_header),
      así que las llamadas cross-origin disparan un preflight `OPTIONS`.
      Asegúrate de que tu política CORS lista `QUERY` entre los métodos
      permitidos. (Las llamadas same-origin, como el playground de este repo,
      no necesitan nada.)
- [ ] **OpenAPI / generadores de clientes** — la cobertura del tooling para
      QUERY es desigual; un endpoint con verbo personalizado puede no aparecer
      aún en specs/clientes generados.
- [ ] **Librerías cliente** — `HttpClient` (.NET 10) va perfecto; en stacks más
      antiguos usa `new HttpMethod("QUERY")`. Algunas herramientas GUI (Postman,
      UIs de desarrollo del navegador) pueden no exponer QUERY en sus menús.
- [ ] **Observabilidad** — verifica que tus logs/métricas no metan los métodos
      desconocidos en un cajón de sastre "other".

## Referencias

- [RFC 10008 — The HTTP QUERY Method](https://datatracker.ietf.org/doc/rfc10008/)
- [RFC 9110 — HTTP Semantics (seguro/idempotente/cacheable)](https://www.rfc-editor.org/rfc/rfc9110.html)
- [`HttpMethod.Query`](https://learn.microsoft.com/dotnet/api/system.net.http.httpmethod.query?view=net-10.0)
  · [`HttpMethods.Query`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.httpmethods.query?view=aspnetcore-10.0)
