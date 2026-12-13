# Support module

Contact Us, support tickets and attachments (SRS UC019).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Support.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Support.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Support.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Support.Infrastructure` | EF Core (own schema `support`), repositories, external services | own Application |
| `Ilmi.Modules.Support.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer implemented (4 tables, `SupportDbContext`, sequence `support.ticket_number_seq`, initial migration `InitialSupport`, `AddSupportInfrastructure`). `ticket_statuses` seeds `Submitted`; `ticket_types` seeds the five SRS DDL01 types (migration `SeedTicketTypes`, codes as proposed in `docs/db-final/db-seed-data.md`).

Implemented (Contact Us, UC019):

| Endpoint | Behaviour |
|---|---|
| `GET /api/support/ticket-types` | Public. Active types in display order. |
| `GET /api/support/ticket-statuses` | Public. Active ticket states (`code`, `nameEn`, `nameAr`) in display order; Phase 1 has only `Submitted`. |
| `POST /api/support/tickets` | Public. Validates the form (names G13, email, mobile digits, description up to 2500), checks the type is active and the country and mobile length through `Platform.Contracts.ICountryDirectory`, stores the contact details as typed, and returns `201` with the five-digit `ticketNumber` from the sequence. A valid session bearer token links the ticket to that user; no token or an invalid one submits as a guest. |

Not implemented: attachments (design revision 3 needs `platform.attachments`, `IAttachmentDirectory` and a file-storage adapter; deferred); the title (deferred, Q15; stored as NULL); any staff workflow or ticket list (Phase 1 is submit-only); a confirmation email (no template in the SRS list).

