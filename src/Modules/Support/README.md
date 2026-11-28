# Support module

Contact Us, support tickets and attachments (SRS UC019).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Support.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Support.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Support.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Support.Infrastructure` | EF Core (own schema `support`), repositories, external services | own Application |
| `Ilmi.Modules.Support.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer implemented (4 tables, `SupportDbContext`, sequence `support.ticket_number_seq`, initial migration `InitialSupport`, `AddSupportInfrastructure`). `ticket_statuses` seeds `Submitted`; `ticket_types` is NOT seeded because the five SRS DDL01 types are not in the repository. No use cases or API yet.

