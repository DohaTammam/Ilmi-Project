# Notifications module

In-app notification centre, email, SMS and push delivery, read/unread state (SRS UC020, section 4).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Notifications.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Notifications.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Notifications.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Notifications.Infrastructure` | EF Core (own schema `notifications`), repositories, external services | own Application |
| `Ilmi.Modules.Notifications.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer implemented (4 tables incl. conditional push_device_tokens, EF Core configurations, initial migration `InitialNotifications`, DI extension `AddNotificationsInfrastructure`). No use cases, repositories or API yet. Templates MSG001-MSG005 are not seeded: their definitions are not in the repository.

