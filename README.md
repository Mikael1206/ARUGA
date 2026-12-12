# PUP Clinic Management System

## Database setup

The web project uses SQL Server LocalDB on Windows and SQLite on other platforms. Configure the
appropriate connection string in `PupCms.Web/appsettings.Development.json`. SQL Server applies the
`InitialCreate` EF Core migration automatically on startup; SQLite creates its schema from the
current EF Core model. Database roles and fake demo data are seeded automatically on startup.

## Demo accounts

All demo accounts use this password (**demo only**): `PupCmsDemo!2026`

- Admin: `admin@pupcms.demo`
- Professors: `professor1@pupcms.demo`, `professor2@pupcms.demo`
- Students: `student1@pupcms.demo` through `student5@pupcms.demo`

These are fictitious accounts and records for development only. Do not use the demo password or
seed data in a production deployment.

## Demo: issue a medical certificate

Sign in as the Admin, open a seeded visit's details, and select **Issue certificate**. Complete
the excused-from and excused-to dates to issue and print the certificate. References use the
`PUP-MC-{CertificateId:D8}` format and are unique. The printable certificate contains no visit
or assessment details.