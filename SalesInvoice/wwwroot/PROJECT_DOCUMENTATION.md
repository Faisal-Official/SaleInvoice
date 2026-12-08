# Sales Invoice Management System (SIMS)

A complete installation and developer guide is available in this server project at:

`PROJECT_DOCUMENTATION.md`

This static copy can be accessed directly through the backend static file service if required.

## Quick Start

### Backend

```powershell
cd E:\Faisal\SalesInvoice
dotnet ef database update --project .\SalesInvoice\SalesInvoice.csproj --startup-project .\SalesInvoice\SalesInvoice.csproj
dotnet run --project .\SalesInvoice\SalesInvoice.csproj --launch-profile http
```

Backend Swagger: `http://localhost:5213/swagger`

### Frontend

```powershell
cd E:\Faisal\SalesInvoice\SalesInvoice.Web
npm install
npm start
```

Frontend: `http://localhost:4200`

### Default Login

```text
Username: admin
Password: Admin@123
```

Change the default password after installation.

For the complete installation, architecture, package and deployment guide, open:

```text
SalesInvoice/PROJECT_DOCUMENTATION.md
```
