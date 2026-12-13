# Cms module

CMS / Explore: exhibitions, galleries, gardens, home page, About ilmi, ilmi Updates content, CMS integration boundary (SRS UC009-UC011, UC018).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Cms.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Cms.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Cms.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Cms.Infrastructure` | EF Core (own schema `cms`), repositories, external services | own Application |
| `Ilmi.Modules.Cms.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer (all 11 tables, migration `InitialCms`). `cms.events` and `cms.event_translations` are tentative (Q2);
`update_categories.id` is an identity column and `source_id` is `varchar(100)` (proposed types).

## API

All endpoints are public and read only the local cache, so they keep working when the CMS is down. Unpublished rows are never
returned. Every text carries **both languages** (`{ "ar": ..., "en": ... }`, null where the CMS has no translation); the app picks one.

| Endpoint | Behaviour |
|---|---|
| `GET /api/pages/{pageKey}` | A static page (About, Terms, Privacy, FAQ...): the CMS JSON blocks as `ar` and `en`. 404 `cms.page_not_found` when no copy is published. |
| `GET /api/explore/nodes` | The exhibition tree (Wing, Gallery, Cluster) as a flat list with `parentId`, in sort order. |
| `GET /api/explore/exhibitions?nodeId=` | Exhibitions that have not ended (`availability_to` before today, UTC, are hidden; upcoming ones are listed with their dates), in sort order. |
| `GET /api/explore/exhibitions/trending` | The Home trending list: trending, not ended, by `trending_order`. |
| `GET /api/explore/exhibitions/{id}` | One published exhibition with every text, whatever its dates. 404 `cms.exhibition_not_found`. |
| `GET /api/updates/categories` | Update categories (filter chips). |
| `GET /api/updates?categoryId=&type=&page=1&pageSize=20` | News and announcements, newest first; `type` News or Announcement (any case); `pageSize` 1-100. |
| `GET /api/updates/{id}` | One update with its body. 404 `cms.update_not_found`. |
| `GET /api/events/upcoming?limit=20` | Published events not yet ended (an event without an end counts until it starts), soonest first; `limit` 1-100. Tentative (Q2). |
| `GET /api/onboarding/{deviceId}` | Whether the device finished onboarding (by anyone) and when (G12). |
| `POST /api/onboarding` | Body `{ "deviceId": "...", "platform": "iOS" or "Android" (optional) }`. Records the completion; a valid session also records the user. Idempotent per device and user. |

## Not implemented

- **The sync job** that fills the cache (Worker, every 24 h; match on `source_id`, skip unchanged `source_hash`, unpublish missing rows):
  blocked by the choice of CMS (Q26) and the events source (Q2). Until it exists the lists are empty and details answer 404.
- Language selection on the server (both languages are returned by decision).

