# Family module

Add dependent, link/unlink family profiles by QR, view family, family business rules (SRS UC013-UC017).

| Project | Layer | May reference |
|---|---|---|
| `Ilmi.Modules.Family.Contracts` | Public surface for other modules (DTOs, service interfaces) | nothing |
| `Ilmi.Modules.Family.Domain` | Entities, value objects, enums, events, exceptions | SharedKernel |
| `Ilmi.Modules.Family.Application` | Use cases (commands/queries), ports, validators | own Domain, own Contracts, SharedKernel, other modules' **Contracts** |
| `Ilmi.Modules.Family.Infrastructure` | EF Core (own schema `family`), repositories, external services | own Application |
| `Ilmi.Modules.Family.Presentation` | Controllers, request/response models | own Application, own Contracts |

Status: database layer (family_links, migration `InitialFamily`). Add Dependent (UC013) and the family list are implemented.

## Add Dependent (UC013)

| Endpoint | Behaviour |
|---|---|
| `POST /api/family/dependents` | Session. The dependent's details: the same fields as self-registration, the Parent accepts the terms. Checks who may add, the lockout, the form, the age (Child or Teen only, 6-16) and an unused email; the mobile may be shared (BR05). Emails a code to the dependent's address (`DependentCreation`). |
| `POST /api/family/dependents/verify` | Session. `{ email, code }`. Creates the account (Active, can sign in: BR02; password generated and emailed: BR01/MSG003), links it (`Created`), makes the caller a Parent, puts MSG003 in the dependent's notification centre (never the password) and answers 201 with `messageCode` INF006 and the updated family. |
| `GET /api/family` | Session. The caller's dependents: id, names, life stage, account status, link method, linked at. Never the QR code (BR04). |

Rules and integration:
- **Who may add**: a Parent or an Adult: an External account, Active and open, whose Rule is Adult or Parent (403 `family.guardian_not_allowed`).
- **Accounts** are created by Users & Identity through `IDependentAccounts` (Contracts); Family never touches accounts directly.
- **Lockout**: a wrong or expired code counts as a failed Add Dependent attempt (`IAddDependentLockout`); success resets it. The threshold is Q21 (open), so failures are counted but never lock until it is set (423 `family.add_dependent_locked` once it is).
- **A code started by another Parent** is refused like a wrong code.
- **Saving order** (no shared transaction across modules): the account (Users), the link (Family), then the Parent Rule (Users, idempotent). If the link cannot be saved after the account was created, the account exists without a link; the planned integrity job reports such orphans.

## Not implemented

Link by QR or manual code (UC014), Unlink (UC016) and View Family beyond the guardian's dependents list (what a dependent sees, co-guardians):
their SRS sections have not been supplied, so no rule was guessed. INF006 is returned as a code; its text is not in the repository.

