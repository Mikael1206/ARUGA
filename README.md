<p align="center">
  <img style="border-radius:15px" src="./PupCms.Web/wwwroot/favicon.ico" alt="ARUGA app icon" width="112">
</p>

<h1 align="center">ARUGA</h1>

<p align="center"><b>Patient Management System for the Medical Services Department of the Polytechnic University of the Philippines – Manila</b><br>
A C# ASP.NET Core MVC web application with patient follow-up monitoring and management.</p>

<p align="center">
  <img alt="Platform: ASP.NET Core MVC" src="https://img.shields.io/badge/Platform-ASP.NET%20Core%20MVC-512BD4?style=flat&logo=dotnet&logoColor=white">
  <img alt="Language: C#" src="https://img.shields.io/badge/Language-C%23-239120?style=flat&logo=csharp&logoColor=white">
  <img alt="Database: SQL Server" src="https://img.shields.io/badge/Database-SQL%20Server-CC2927?style=flat&logo=microsoftsqlserver&logoColor=white">
  <img alt="Architecture: MVC" src="https://img.shields.io/badge/Architecture-MVC-34495E?style=flat">
</p>

<p align="center">
  <a href="#screenshots">Screenshots</a> ·
  <a href="#overview">Overview</a> ·
  <a href="#features">Features</a> ·
  <a href="#quick-start">Quick start</a> ·
  <a href="#demo-accounts">Demo accounts</a> ·
  <a href="#team">Team</a>
</p>

## Overview

ARUGA is a web-based clinic management system for the Medical Services Department of the Polytechnic University of the Philippines – Manila. It replaces paper-based patient and consultation records with a centralized application for managing patient information, visits, medicines, certificates, follow-ups, and clinic reports.

Its Patient Follow-Up Monitoring and Management module lets clinic personnel schedule follow-ups from visits, record outcomes, reschedule or cancel appointments, and identify overdue cases. Students can see their own follow-ups and choose a professor to share a clinic-issued medical certificate with. Professors can access only certificates explicitly shared with them.

### Objectives

- Replace paper-based patient and visit records with a secure, searchable digital database.
- Track follow-ups from scheduling through outcome so patients needing another visit are not overlooked.
- Improve administrative efficiency with automated reports, controlled certificate sharing, role-based access, and audit logging.


<h2>Screenshots</h2>

<table>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-login-page.png" alt="ARUGA login screen" width="100%"><br><b>Login</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-create-account.png" alt="ARUGA registration screen" width="100%"><br><b>Create your account</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-dashboard.png" alt="ARUGA admin dashboard" width="100%"><br><b>Admin dashboard</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-patients-page.png" alt="ARUGA patients page" width="100%"><br><b>Patients</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-visits-page.png" alt="ARUGA visits page" width="100%"><br><b>Visits</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-follow-ups-page.png" alt="ARUGA follow-ups page" width="100%"><br><b>Follow-up monitoring</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-medcert-page.png" alt="ARUGA medical certificates page" width="100%"><br><b>Medical certificates</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-medicines-page.png" alt="ARUGA medicines page" width="100%"><br><b>Medicines</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-accounts-page.png" alt="ARUGA account management page" width="100%"><br><b>Account management</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-admin-users-page.png" alt="ARUGA admin accounts page" width="100%"><br><b>Admin users</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-reports-page.png" alt="ARUGA reports page" width="100%"><br><b>Reports</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-audit-log-page.png" alt="ARUGA audit log page" width="100%"><br><b>Audit log</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-student-follow-up.png" alt="ARUGA student portal: my follow-ups" width="45%"><br><b>Student portal — My follow-ups</b></td>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-student-medcert.png" alt="ARUGA student portal: my medical certificates" width="45%"><br><b>Student portal — My certificates</b></td>
  </tr>
  <tr>
    <td align="center"><img src="./PupCms.Web/wwwroot/images/aruga-professor-shared-medcert.png" alt="ARUGA professor portal: shared certificates" width="45%"><br><b>Professor portal — Shared certificates</b></td>
    <td></td>
  </tr>
</table>


## Features

| Module | Capabilities |
| :-- | :-- |
| Accounts and security | Registration, sign-in, Admin/Professor/Student roles, account approval and activation, and lockout after repeated failed logins |
| Patients and visits | Patient record management and search; visit documentation with complaints, vital signs, assessment, actions taken, and visit history |
| Follow-up monitoring | Schedule from a visit; record outcomes; reschedule with history; cancel with a reason; track Scheduled, Completed, Missed, Rescheduled, and Cancelled statuses |
| Dashboard | Due-today, upcoming, overdue, low-stock medicine, and pending-approval counts |
| Medicines | Medicine inventory, dispensing during visits, automatic stock deduction, low-stock and near-expiry alerts |
| Medical certificates | Clinic-issued certificates with reference numbers and excused dates; printable view; student-controlled sharing and revocation |
| Student portal | View personal follow-ups, instructions, certificates, and certificate sharing status |
| Professor portal | View and search certificates shared with that professor |
| Reports and audit | Follow-up completion and missed-follow-up reports, visits by college, common complaints, and an admin-only activity log |

### Roles and access

| Action | Admin (clinic staff) | Professor | Student |
| :-- | :-- | :-- | :-- |
| Approve accounts; manage patients, visits, and medicines | Yes | No | No |
| Schedule follow-ups and record outcomes | Yes | No | No |
| View follow-ups | All | No | Own only |
| Issue certificates | Yes | No | No |
| View certificates | All | Shared with them | Own only |
| Share or revoke a certificate | No | No | Own only |
| View reports and audit log | Yes | No | No |

### Follow-up status rules

- A clinician schedules a follow-up from a visit; its initial status is **Scheduled**.
- Recording an outcome marks it **Completed**. If another visit is needed, a new Scheduled follow-up is created.
- Rescheduling preserves the old record as **Rescheduled** and creates a new Scheduled record linked to it.
- A Scheduled follow-up past its date without an outcome becomes **Missed**.
- Cancellation requires a reason. **Completed** and **Cancelled** are final states; statuses do not move backward.

## Privacy and safety

- Role-based access protects patient records and limits portal content to the signed-in user's permissions.
- Students control which professor can view a certificate and may revoke that access.
- Certificate views and sensitive record activity are recorded in the audit log.
- Use fictitious data only for development, testing, and demonstrations. Never commit real patient or student records, passwords, or connection secrets.

## Tech stack

| Area | Technology |
| :-- | :-- |
| Web application | C#, ASP.NET Core MVC, Razor Views |
| Data access | Entity Framework Core with the Code-First approach |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity with role-based authorization |
| Testing | NUnit service tests |

## Quick start

### Requirements

- Visual Studio 2022 with the **ASP.NET and web development** workload
- .NET SDK compatible with the project
- SQL Server (LocalDB included with Visual Studio, or a SQL Server container) and Git

### SQL Server setup

The development configuration in `appsettings.Development.json` expects SQL Server at `localhost,1433`. Either point it at LocalDB (`(localdb)\MSSQLLocalDB`) as described below, or start a container that matches the checked-in connection string:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Password123" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

### Database provider

The application selects its database provider from the `DatabaseProvider` setting:

- **Development and grading demos** use `appsettings.Development.json`, which defaults to **SQL Server** (`PupCmsDb` on `localhost,1433`) — data persists in SQL Server and can be inspected in SSMS.
- The default `appsettings.json` falls back to **SQLite** (`PupCms.db`) only so the Render cloud demo deployment starts without a SQL Server instance.

### Run locally

1. Clone the repository and open `PupCms.Web/PupCms.Web.csproj` in Visual Studio.
2. Configure the development connection string in `PupCms.Web/appsettings.Development.json` — see [SQL Server setup](#sql-server-setup) for the LocalDB and container options. Keep credentials and secrets out of source control.
3. In Visual Studio's **Package Manager Console**, select `PupCms.Web` as the default project and run:

   ```powershell
   Update-Database
   ```

   If the repository has no applied migration yet, create the initial migration first with `Add-Migration InitialCreate`.
4. Set `PupCms.Web` as the startup project and run the application (F5).

The database seeder is intended for fictitious development/demo data. Do not use real clinic records in a development environment.

### Demo accounts

The seeder creates these ready-to-use accounts (all data is fictitious):

| Role | Email | Password | What it can do |
| :-- | :-- | :-- | :-- |
| Admin (System Administrator) | `admin@aruga-clinic.com` | `ArugaAdmin@2026!` | Everything: accounts, patients, visits, medicines, follow-ups, certificates, reports, audit log |
| Professor | `professor1@pupcms.demo` | `PupCmsDemo!2026` | Certificates shared with them |
| Professor | `professor2@pupcms.demo` | `PupCmsDemo!2026` | Certificates shared with them |
| Student | `student1@pupcms.demo` … `student5@pupcms.demo` | `PupCmsDemo!2026` | Own follow-ups and certificates, certificate sharing |

Each student account is linked to its patient record by ID number (`2024-00001-MN-0` through `2024-00005-MN-0`), so signing in as `student1@pupcms.demo` shows the follow-ups and certificates of patient `2024-00001-MN-0`.

### Managing the system

A short walkthrough that exercises every module with the seeded data:

1. **Log in as the Admin** (`admin@aruga-clinic.com`) and open the dashboard — it shows due-today, upcoming, overdue follow-ups, low-stock medicines, and pending account approvals.
2. **Approve accounts (Admin):** when a new user registers, approve or reject the account, and activate or deactivate existing ones, from the account management page.
3. **Manage patients (Admin):** add, search (by name or ID number), edit, and delete patient records under Patients.
4. **Record a visit (Admin):** open a patient, document the complaint, vital signs, assessment, and action taken, then dispense medicines — stock is deducted automatically.
5. **Schedule a follow-up (Admin):** from the visit, schedule a follow-up with date, reason, instructions, and clinician. Record outcomes (recovered / needs another follow-up), reschedule, or cancel with a reason. Follow-ups past their date are marked **Missed** automatically.
6. **Issue a certificate (Admin):** from the visit, issue a medical certificate with a reference number and excused dates, then open its printable view.
7. **Manage medicines (Admin):** add or edit medicines; the dashboard flags low-stock (at or below reorder level) and near-expiry items.
8. **Reports and audit log (Admin):** review follow-up completion and missed-follow-up reports, visits per college, and top complaints; check who viewed or changed records in the audit log.
9. **Log in as a Student** (`student1@pupcms.demo`) and open **My follow-ups** to see scheduled appointments and instructions, then open **My certificates** and share one with `professor1@pupcms.demo` — or revoke the share.
10. **Log in as a Professor** (`professor1@pupcms.demo`) to see only the certificates shared with that professor, searchable by student name, each marked *Issued by PUP Clinic*.

## Architecture and data

ARUGA uses the Model-View-Controller pattern:

- **Models** represent application and clinic data.
- **Views** are Razor pages under `PupCms.Web/Views`.
- **Controllers** handle web requests and coordinate with services.
- **Services** contain application operations and business rules; interfaces are registered through dependency injection.
- **Data** contains the EF Core database context, migrations, and seeding.

Core data entities include `ApplicationUser`, `Patient`, `Visit`, `FollowUp`, `Medicine`, `MedicineDispensed`, `MedicalCertificate`, `CertificateShare`, and `AuditLog`. Follow-up statuses are represented by `FollowUpStatus`; outcomes include `NotSet`, `Recovered`, and `NeedsAnotherFollowUp`.

## Repository layout

```text
PupCms.Web/
  Controllers/   MVC request handlers
  Data/          database context, migrations, and seeding
  Models/        entities and status enums
  Services/      application services and interfaces
  ViewModels/    form and page models
  Views/         Razor views
  wwwroot/       CSS, JavaScript, fonts, and static assets
PupCms.Tests/    NUnit tests
```

## Development workflow

The team uses `main` for stable code, `develop` for integration, and feature branches for individual work. Changes are proposed through pull requests linked to their GitHub issues and reviewed before merging. Do not push directly to `main` or `develop`.

```bash
git checkout develop
git pull
git checkout -b feature/<member>-<area>
# make and test your changes
git add .
git commit -m "feat: short description"
git push -u origin feature/<member>-<area>
```

Open a pull request into `develop`, link the related issue, and include relevant test results or screenshots.

## Project

- **Course:** COMP 019 – Applications Development and Emerging Technologies
- **Institution:** Polytechnic University of the Philippines
- **Group:** 7
- **Repository:** [Mikael1206/Appdev-FinalProject](https://github.com/Mikael1206/Appdev-FinalProject)
- **Project period:** December 2026

## Team

| Member | GitHub | Role | Main responsibilities |
| :-- | :-- | :-- | :-- |
| An-joe Mikael T. Albano | [@Mikael1206](https://github.com/Mikael1206) | Scrum Master, QA Tester | Accounts and security, repository and board, audit log, security review, UI/UX |
| Elijah C. Dela Cruz | [@ejdlcz](https://github.com/ejdlcz) | Developer, QA Tester | Database, patients, visits, patient history, reports |
| Dan Carlo C. Guevarra | [@ruskysnek ](https://github.com/ruskysnek) | Developer, QA Tester | Layout and navigation, medicines, dispensing, alerts, unit tests |
| Joshua Miguel L. Siaga | [@Love-Alluca ](https://github.com/Love-Alluca) | Business Analyst, QA Tester | User stories, certificates, student and professor portals, UI/UX |
| Godsent John C. Salvaloza | [@godsentsalvaloza](https://github.com/godsentsalvaloza) | Documentation, QA Tester | Follow-ups, dashboard, report assembly, screenshots, final PDF |

---

ARUGA was developed as an academic project in partial fulfillment of the requirements for COMP 019. Its documented implementation and testing do not, on their own, establish readiness for deployment with real patient information. Any operational use would require appropriate institutional approval, privacy and security review, and further validation.