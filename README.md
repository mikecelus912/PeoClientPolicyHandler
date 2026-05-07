# PEO/Client Policy Handler – Prototype

A quick prototype built with **ASP.NET Core Blazor Server** and **Entity Framework Core** to help improve my understanding of PEO (Professional Employer Organization) / Client relationships between workers' compensation policies.

> **Note:** This is a learning prototype, not production software. It mirrors patterns used in a real IIS-based policy system.

---

## Purpose

PEO/Client structures in workers' compensation are complex — a single PEO Master policy can govern the leasing code and name/location flags for many Client policies. This prototype makes those relationships visible and editable in one place, something the legacy system spreads across multiple transaction screens.

---

## Features

- **Policy Search** — find policies by number or holder name; shows PEO role (Master / Client / Single-PEO) and effective leasing code
- **Policy Detail**
  - *General tab* — view and edit the Employee Leasing Policy Type Code (codes 1–8); every change is recorded to an audit table with a mandatory reason
  - *Named Insureds / Locations tab* — view and manage PEO Name Type flags (P/C) per location row
  - *PEO Relationships tab* — visualize Master → Client linkages including sibling clients and inherited leasing codes
- **PEO Management Dashboard** — overview of all PEO Engine structures and single-policy PEO indicators with a WCPOLS reporting summary
- **Leasing Code Change History** — full audit trail of every code change per policy

---

## Tech Stack

| Layer | Technology |
|---|---|
| UI | Blazor Server (.NET 10) |
| Data access | Entity Framework Core 10 – SQL Server |
| Database | SQL Server LocalDB (dev) |
| Styling | Bootstrap 5 |

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (included with Visual Studio)

### Setup

1. **Clone the repo**
   ```bash
   git clone https://github.com/<your-username>/PeoClientPolicyHandler.git
   cd PeoClientPolicyHandler
   ```

2. **Create the database**

   Open SQL Server Object Explorer in Visual Studio and create a database named `InsuredDb` on `(localdb)\MSSQLLocalDB`, then run the schema scripts in `Scripts/` (if provided) or let EF create the tables on first run.

3. **Run the app**
   ```bash
   cd PeoClientPolicyHandler
   dotnet run
   ```
   Navigate to `https://localhost:<port>` — the port is shown in the terminal output.

---

## Project Structure

```
PeoClientPolicyHandler/
├── Components/
│   ├── Pages/
│   │   ├── PolicySearch.razor      # Search page
│   │   ├── PolicyDetail.razor      # Detail / edit page
│   │   └── PeoManagement.razor     # PEO dashboard
│   ├── Layouts/MainLayout.razor    # Navigation shell
│   ├── AlertMessage.razor          # Shared alert component
│   └── App.razor                   # Blazor router
├── Data/
│   └── InsuredDbContext.cs         # EF Core DbContext
├── Models/                         # Entity models
├── Services/
│   └── PolicyService.cs            # All data access logic
├── Pages/                          # Razor Pages shell (Blazor host + Error)
└── Program.cs
```

---

## Key Concepts Explored

- **PEO Engine vs Single-PEO** — policies in `PEO_MASTER`/`PEO_DETAIL` have their leasing code managed centrally; single-policy PEO structures are edited directly
- **Leasing Code precedence** — `PEO_DETAIL.rules` → `PEO_MASTER.rules` → `Policy.emp_leasing_type_code`
- **Audit trail** — the `LEASING_CODE_TRANSACTIONS` table mirrors the `mgnotrans` pattern from the real IIS system

---

## License

This is a personal learning project. Not intended for production use.
