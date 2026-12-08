# Smart Transport System (نظام إدارة المركبات والنقل)

An Arabic, right-to-left fleet and transport management system for organizations that
operate their own vehicles, drivers and staff-transport lines. Built with ASP.NET Web Forms
(.NET Framework 4.7.2, C#) and SQL Server.

## Features
- **Dashboard**: KPIs, Chart.js charts and expiring license/insurance alerts
- **Vehicles**: registration, full vehicle management, licenses, insurance, maintenance history
- **Drivers**: registration, inquiry, license-expiry checks
- **Routes & subscribers**: staff-transport lines with assigned cars, drivers and subscribers
- **Work orders**: missions and routes, busy-car checks, printable orders, approval workflow
- **Driver trip screen**: start, breakdown and end trip with odometer validation
- **Fuel**: fuel cards, fuel entry and fuel reports
- **Tolls and traffic violations**, car location, lookup/reference data management
- **Access control**: login with admin and driver roles, restricted pages for drivers

## Tech stack
ASP.NET Web Forms · C# · .NET Framework 4.7.2 · SQL Server (ADO.NET) · Bootstrap 5 (RTL) · Chart.js

## Getting started
1. Restore NuGet packages and open `SmartTransportSystem.sln` in Visual Studio.
2. Create the `EngnineeringDep` database and run the SQL scripts.
3. Set the `LoginDB` connection string in `Web.config`.
4. Run the project (IIS Express).
