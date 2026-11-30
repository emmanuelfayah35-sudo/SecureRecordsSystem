# SecureRecordsSystem

A secure records management web application built with ASP.NET Core 10, Razor Pages, Entity Framework Core and Microsoft SQL Server.

## Overview

SecureRecordsSystem provides a centralized platform for managing organizational records, user accounts, access permissions, audit activities and database backups.

## Features

### Authentication and Security
- ASP.NET Core Identity authentication.
- Email-based two-factor authentication (2FA).
- Password protection using a secret pepper and ASP.NET Identity password hashing.
- Password change and reset functionality.
- Email confirmation.
- Role-based authorization.
- Security diagnostics.

### User Management
- Create and manage user accounts.
- Assign roles and manage permissions.
- Activate and deactivate accounts.
- Password reset functionality.

### Records Management
- Create, view and edit records.
- Search and filter records.
- Archive and restore records.
- Unique record reference numbers.

### Audit Trail
- Record important user activities.
- Track record creation, updates, archiving and restoration.

### Backup Management
- Create database backups.
- Verify database backup files.
- Maintain a backup register.

## User Roles
1. Administrator
2. Manager
3. Records Officer
4. Employee
5. Auditor

## Technology Stack
- ASP.NET Core 10
- C# and Razor Pages
- Microsoft SQL Server
- Entity Framework Core 10
- ASP.NET Core Identity
- MailKit
- HTML, CSS and JavaScript

## Requirements
- .NET 10 SDK
- Microsoft SQL Server or SQL Server Express
- Visual Studio or Visual Studio Code
- Git

## Getting Started

### 1. Clone the repository
```bash
git clone YOUR_GITHUB_REPOSITORY_URL
cd SecureRecordsSystem
```

### 2. Configure your database and secrets
Use ASP.NET Core User Secrets to configure your local connection string, password pepper, email app password and bootstrap administrator password.

Never commit actual secret values to source control.

### 3. Apply database migrations
```bash
dotnet ef database update
```

### 4. Build the application
```bash
dotnet build
```

### 5. Run the application
```bash
dotnet run --urls "http://localhost:5186"
```

## Security Notes
- Never commit passwords, database credentials, email app passwords or password pepper values.
- Use ASP.NET Core User Secrets for local development.
- Configure production secrets through a secure deployment environment.
- Use HTTPS when deploying the application.
- Protect database backups and production configuration.

## Project Status

Core authentication, user management, records management, audit trail, backup creation and backup verification functionality has been implemented.

Further testing and deployment preparation are ongoing.

## License

No license has been specified yet. All rights reserved unless a license is added to this repository.
