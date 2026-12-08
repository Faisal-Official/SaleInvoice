# Sales Invoice Management System (SIMS)

## 1. Project Overview

Sales Invoice Management System (SIMS) is a complete sales and inventory management web application built for managing tyre company operations.

The system supports:

- User authentication and account management
- Company profile and logo management
- Brand and product/tyre-size management
- Excel-based bulk import for brands and products
- Salesman management
- Stock in entries
- Invoice creation, editing, viewing and deletion
- Invoice PDF and Excel exports
- Date-range invoice reports
- Dashboard summaries and recent invoice activity

The project uses a separate Angular frontend and ASP.NET Core Web API backend.

## 2. Technologies Used

### Backend

- ASP.NET Core 8 Web API
- Entity Framework Core 9
- SQL Server / SQL Server Express
- ASP.NET Core Identity PasswordHasher
- JWT Bearer Authentication
- Swagger / OpenAPI
- ClosedXML for Excel generation and import
- QuestPDF for PDF invoice generation

### Frontend

- Angular 20
- Angular Standalone Components
- Angular Router
- Angular Forms
- Angular HttpClient
- RxJS
- SCSS
- SweetAlert2

### Database

- Microsoft SQL Server
- SQL Server Express is suitable for local installation

## 3. System Architecture

```text
Browser
  |
  | HTTP/HTTPS
  v
Angular Frontend
  |
  | REST API + JWT Bearer Token
  v
ASP.NET Core Web API
  |
  | Entity Framework Core
  v
Microsoft SQL Server
```

The frontend URL is configured in:

- `SalesInvoice.Web/src/environments/environment.ts`
- `SalesInvoice.Web/src/environments/environment.prod.ts`

The backend settings are configured in:

- `SalesInvoice/appsettings.json`
- `SalesInvoice/appsettings.Development.json`

## 4. Application Features

### Dashboard

- Total invoice count
- Combined sales amount
- Today's invoice count
- System status
- Recent invoice list
- Quick navigation actions

### Setup

- **Brands:** Add, delete, search and bulk import brands
- **Products:** Add, delete, search and bulk import tyre sizes/products
- **Users:** Create, edit, delete, activate and deactivate users
- **Salesmen:** Create, edit, delete and activate/deactivate salesmen
- **Company Settings:** Company name, address, phone, email, terms, warranty and logo

### Transactions

- **Sale Invoice:** Create, edit, view and delete invoices
- Add invoice items with product, brand, quantity and rate
- Calculate subtotal, discount, tax and grand total
- Export individual invoice to PDF or Excel
- Print invoice preview
- **Stock In:** Record product and brand stock entries with quantity, date and remarks

### Reports

- Filter invoices by date range
- View totals and invoice details
- Export all filtered invoices to PDF or Excel
- Open bulk invoice print preview

## 5. Required Software for a New Computer

Install the following applications:

1. **Windows 10 or Windows 11**
2. **.NET 8 SDK**
   - Required to compile and run the backend
   - Verify with `dotnet --version`
3. **SQL Server 2019 or newer**
   - SQL Server Express is sufficient for small deployments
   - SQL Server Management Studio (SSMS) is recommended
4. **Node.js 20 LTS or 22 LTS**
   - Required for Angular CLI and npm
   - Verify with `node --version`
5. **npm**
   - Normally installed with Node.js
   - Verify with `npm --version`
6. **Angular CLI 20**
   - Install with `npm install -g @angular/cli@20`
7. **Visual Studio 2022** or **Visual Studio Code**
   - Visual Studio for backend development
   - VS Code for Angular development
8. **Git** (optional)
   - Required only if cloning/downloading through Git

## 6. Backend NuGet Packages

The backend project uses these main packages:

- `Microsoft.AspNetCore.Authentication.JwtBearer` 8.0.0
- `Microsoft.EntityFrameworkCore.SqlServer` 9.0.0
- `Microsoft.EntityFrameworkCore.Design` 9.0.0
- `Microsoft.EntityFrameworkCore.Tools` 9.0.0
- `ClosedXML` 0.105.0
- `QuestPDF` 2026.9.2
- `Swashbuckle.AspNetCore` 6.6.2

Packages are restored automatically by:

```powershell
cd E:\Faisal\SalesInvoice
dotnet restore .\SalesInvoice.sln
```

## 7. Frontend npm Packages

The frontend dependencies are listed in `SalesInvoice.Web/package.json`.

Important packages include:

- Angular 20.3
- RxJS 7.8
- TypeScript 5.9
- Zone.js
- SweetAlert2

Install dependencies:

```powershell
cd E:\Faisal\SalesInvoice\SalesInvoice.Web
npm install
```

Optional global Angular CLI installation:

```powershell
npm install -g @angular/cli@20
```

## 8. SQL Server Setup

### 8.1 Create SQL Server Instance

Enable SQL Server authentication or Windows authentication as required.

For local Windows authentication with SQL Server Express, an example connection string is:

```text
Server=DESKTOP-PC-NAME\SQLEXPRESS;Database=SalesInvoiceDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

For SQL Server authentication:

```text
Server=localhost\SQLEXPRESS;Database=SalesInvoiceDB;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Update `SalesInvoice/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "YOUR_CONNECTION_STRING"
  }
}
```

### 8.2 Apply Database Migrations

Run:

```powershell
cd E:\Faisal\SalesInvoice
dotnet ef database update --project .\SalesInvoice\SalesInvoice.csproj --startup-project .\SalesInvoice\SalesInvoice.csproj
```

If `dotnet ef` is not available:

```powershell
dotnet tool install --global dotnet-ef
```

## 9. Initial Database Data

`DbInitializer` seeds the initial database records.

Default administrator details:

```text
Username: admin
Password: Admin@123
```

Change the default password immediately after deployment.

The database is also initialized with default payment methods and company setting records when no existing data is found.

## 10. JWT Configuration

JWT settings are stored in `appsettings.json`:

```json
{
  "Jwt": {
    "Key": "CHANGE_THIS_IN_PRODUCTION",
    "Issuer": "SalesInvoice.Api",
    "Audience": "SalesInvoice.Client",
    "ExpirationMinutes": 480
  }
}
```

Before production deployment:

- Replace the JWT key with a unique secret of sufficient length
- Do not commit production secrets to source control
- Prefer environment variables or Azure Key Vault for production secrets

Example environment variable:

```text
Jwt__Key=YOUR_LONG_RANDOM_SECRET
Jwt__Issuer=SalesInvoice.Api
Jwt__Audience=SalesInvoice.Client
ConnectionStrings__DefaultConnection=YOUR_DATABASE_CONNECTION
```

## 11. Running the Backend

From the solution folder:

```powershell
cd E:\Faisal\SalesInvoice
dotnet run --project .\SalesInvoice\SalesInvoice.csproj --launch-profile http
```

Default backend URL:

```text
http://localhost:5213
```

Swagger URL:

```text
http://localhost:5213/swagger
```

## 12. Running the Frontend

Open a second terminal:

```powershell
cd E:\Faisal\SalesInvoice\SalesInvoice.Web
npm start
```

Frontend URL:

```text
http://localhost:4200
```

Update the local API URL in:

```text
SalesInvoice.Web/src/environments/environment.ts
```

Example:

```typescript
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5213'
};
```

## 13. Building the Project

### Backend Build

```powershell
cd E:\Faisal\SalesInvoice
dotnet build .\SalesInvoice.sln
```

### Backend Publish

```powershell
dotnet publish .\SalesInvoice\SalesInvoice.csproj -c Release -o publish-backend
```

### Frontend Build

```powershell
cd E:\Faisal\SalesInvoice\SalesInvoice.Web
npm run build
```

Angular production build output:

```text
SalesInvoice.Web/dist/SalesInvoice.Web
```

For a production build, configure:

```text
SalesInvoice.Web/src/environments/environment.prod.ts
```

Example:

```typescript
export const environment = {
  production: true,
  apiUrl: 'https://api.yourdomain.com'
};
```

## 14. Main Backend Controllers

- `AuthController`: Login, registration and current-user information
- `UsersController`: User account CRUD and activation
- `SalesMenController`: Salesman CRUD
- `BrandsController`: Brand CRUD and Excel import/export
- `ProductsController`: Product/size CRUD and Excel import/export
- `StockInsController`: Stock entry management
- `InvoicesController`: Invoice CRUD, reports and exports
- `CompanySettingsController`: Company details and logo management
- `PaymentMethodsController`: Payment method retrieval

## 15. Authentication Flow

1. User enters username and password on the Angular login page.
2. Frontend sends credentials to `/api/Auth/login`.
3. Backend verifies the hashed password.
4. Backend returns a JWT token and user information.
5. Angular stores the token in browser storage.
6. Subsequent API requests include:

```text
Authorization: Bearer TOKEN
```

7. ASP.NET Core validates the token for protected API endpoints.

## 16. Password Storage

The application maintains both columns:

- `PasswordHash`: Secure hash used to verify login
- `PlainPassword`: Plain text copy used for administrative editing/display

The login system always validates against `PasswordHash`. The plain password field is also stored because the application requires it to be visible/editable in the Users screen.

### Important Security Warning

Storing plain passwords is insecure. Before exposing this application to the internet:

- Restrict database access
- Encrypt database backups
- Encrypt production disks
- Restrict users from accessing the SQL database directly
- Consider removing plain password display and changing the system to password-reset-only behavior
- Use HTTPS in production
- Use a strong JWT key

## 17. Invoice and Export Behavior

### PDF

- Generated using QuestPDF
- Supports print preview
- Supports A4, A5 and Thermal paper selections
- Individual and bulk invoice PDF exports are available

### Excel

- Generated using ClosedXML
- Individual invoice Excel export is available
- Bulk invoice Excel export is available
- Brands and products support Excel templates and bulk upload

## 18. Database Backup

Recommended backup process:

1. Open SQL Server Management Studio.
2. Connect to the application database server.
3. Right-click `SalesInvoiceDB`.
4. Select Tasks > Back Up.
5. Choose Full backup.
6. Store backup files in a restricted location.

Recommended schedule:

- Daily full database backup
- Weekly backup copy to an external or secured location
- Restore test before important production changes

## 19. Deployment Options

### Local/IIS Deployment

Backend:

- Publish with `dotnet publish -c Release`
- Create an IIS application pool for .NET CLR: No Managed Code
- Install IIS Hosting Bundle for ASP.NET Core
- Configure SQL Server connection and JWT settings

Frontend:

- Publish Angular using `npm run build`
- Host the `dist/SalesInvoice.Web/browser` output using IIS, Nginx or Apache
- Configure Angular fallback routing so `/invoices`, `/users`, etc. redirect to `index.html`

## 20. CORS Configuration

Development CORS currently allows:

```text
http://localhost:4200
http://127.0.0.1:4200
https://localhost:4200
https://127.0.0.1:4200
```

For production, replace these values with the exact frontend domain in `Program.cs`.

## 21. Folder Structure

```text
SalesInvoice/
  SalesInvoice.sln
  SalesInvoice/
    Controllers/
    Data/
    DTOs/
    Migrations/
    Models/
    Services/
    wwwroot/
    appsettings.json
    Program.cs
    SalesInvoice.csproj
  SalesInvoice.Web/
    src/app/
      core/
      features/
      layout/
    src/environments/
    angular.json
    package.json
```

## 22. Adding a Future Database Change

Create a migration:

```powershell
cd E:\Faisal\SalesInvoice
dotnet ef migrations add MigrationName --project .\SalesInvoice\SalesInvoice.csproj --startup-project .\SalesInvoice\SalesInvoice.csproj
```

Apply it:

```powershell
dotnet ef database update --project .\SalesInvoice\SalesInvoice.csproj --startup-project .\SalesInvoice\SalesInvoice.csproj
```

## 23. Common Troubleshooting

### Backend Cannot Connect to SQL Server

- Verify SQL Server service is running
- Verify server/instance name
- Verify Windows or SQL login permissions
- Update `DefaultConnection`
- Add `TrustServerCertificate=True` for local development

### Frontend Cannot Call API

- Verify backend is running on port 5213
- Verify `environment.ts` API URL
- Verify CORS settings
- Check browser Network and Console tabs

### Angular Build Fails

```powershell
npm install
npm run build
```

Delete `node_modules` and reinstall if dependencies are corrupted:

```powershell
Remove-Item -Recurse -Force node_modules
npm install
```

### JWT Unauthorized Errors

- Verify login token is saved by Angular
- Verify JWT issuer and audience
- Verify system clock
- Verify JWT key has not changed after token creation

## 24. Production Checklist

- Change default admin password
- Replace development JWT secret
- Configure HTTPS
- Configure exact production CORS domain
- Update frontend production API URL
- Update SQL Server connection string
- Enable SQL Server firewall rules
- Configure database backups
- Configure application logging
- Review plain-password storage security
- Restrict server and database folders
- Test invoice PDF and Excel exports
- Test login, logout and inactive-user behavior
- Test Angular browser refresh for all routes

## 25. Support Information

Project root:

```text
E:\Faisal\SalesInvoice
```

Backend project:

```text
E:\Faisal\SalesInvoice\SalesInvoice
```

Frontend project:

```text
E:\Faisal\SalesInvoice\SalesInvoice.Web
```

Documentation file:

```text
E:\Faisal\SalesInvoice\SalesInvoice\PROJECT_DOCUMENTATION.md
```
