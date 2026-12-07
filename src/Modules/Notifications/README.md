# Notifications module

In-app notification centre, email, SMS and push delivery, read/unread state (SRS UC020, section 4).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Notifications.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Notifications.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Notifications.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Notifications.Infrastructure` | EF Core (own schema `notifications`), repositories, external services | own Application |
| `Ilmi.Modules.Notifications.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer (4 tables incl. conditional push_device_tokens, migration `InitialNotifications`), templates MSG001-MSG005 seeded
(migration `SeedNotificationTemplates`, from `docs/db-final/db-seed-data.md` 3.1: all shown in the app; MSG002 is Security, the others Account).

## In-app notification centre (UC020)

Every endpoint needs a session and works only on the caller's own notifications. Another user's, a deleted or an unknown notification
answers 404 `notification.not_found`.

| Endpoint | Behaviour |
|---|---|
| `GET /api/notifications?page=1&pageSize=20` | Visible notifications, newest first: `items` (id, templateCode, category, parameters, isRead, readAt, createdAt), `page`, `pageSize`, `totalCount`. `pageSize` 1-100. The app renders the text of `templateCode` in the user's language from its resources. |
| `GET /api/notifications/unread-count` | `{ count }`: unread and not deleted (the badge). |
| `POST /api/notifications/{id}/read` | Marks one read (opening it). Idempotent. 204. |
| `DELETE /api/notifications/{id}` | Delete: soft delete (`deleted_at`). 204. |
| `DELETE /api/notifications` | Clear All: soft-deletes every visible notification of the caller in one statement. 204. |

## Publishing (Contracts: `INotificationPublisher`)

`PublishAsync(NotificationRequestDto)` writes, in one transaction:
- the in-app item, when the template shows in the app and a user id is given. It holds only `Parameters` (never secrets);
- a `Pending` **email** delivery in the outbox, when an email is given. The real address, language and all parameters, secret ones
  (for example `Generated_Password`) included, are AES-GCM encrypted in `payload_encrypted`; `recipient_masked` is `s***@domain`.

It rejects (nothing stored) an unknown or inactive template, a bad email, a language other than `ar`/`en`, a key that is both visible and
secret, or a request with neither an in-app recipient nor an email. Marketing and Newsletter templates answer `OptInRequired`: the user's
opt-in cannot be checked yet (none exists in Phase 1).

Configuration: `Notifications:Crypto:PayloadEncryptionKey` (Base64, 32 bytes) is a secret (user-secrets or
`Notifications__Crypto__PayloadEncryptionKey`). In Development a random per-process key is used, so pending deliveries do not survive a restart.

## Not implemented

- **Sending**: no delivery sender (worker job, SMTP adapter, retries/back-off) exists, so deliveries stay `Pending`. It needs the ar/en
  texts of MSG001-MSG005 and a decision on the email adapter (MailKit is approved for Users & Identity only).
- **Callers**: Users & Identity and Family do not publish yet (Users still sends its own OTP and password emails).
- **Push** (`push_device_tokens`, Q13) and SMS; mark-all-read (not in the design).

