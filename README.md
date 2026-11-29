# FoodBudget

**Smart Meal Planner & Food Management SaaS**

A web application that helps users plan meals, manage food inventory, and optimize food budgets. Built with .NET 10, Blazor Server, and SQLite.

## Features

- **Meal Planning**: Generate 1–7 day meal plans honoring excluded products, favorite products, 4-day variety cooldown, FEFO pantry items, nutrition mode (including Flexible), cooking time, and tight-budget replanning ("I have less money left")
- **Food Pantry & Expiration Tracker**: Home inventory with full operation history, 3 distinct expiry types (`Use By`, `Best Before`, `Estimated Expiry`), `USDA FoodKeeper` storage rules, and FEFO sorting
- **Shopping Lists**: Auto-generated from meal plans with pantry deduction, optional paid-amount tracking, transfer to Pantry, CSV export, and print support
- **Nutrition Tracking**: Approximate Mifflin-St Jeor calorie & macro targets, manual overrides, Flexible mode without calorie pressure, and ingredient-based recipe calculation
- **Multi-language Support**: Russian and English
- **Product & Recipe Catalog**: 44 raw/USDA products and 60 original bilingual RU/EN `FullCooking` recipes with ingredient-based nutrition, serving scaling, excluded-product filtering, and `PriceCalculationService` (zero fabricated prices; partial totals show `from X (prices known for N of M products)`)
- **Onboarding & User Profile**: Setup wizard (household size, country/currency, budget, nutrition mode, optional body metrics, `ExcludedProducts` & `FavoriteProducts` tag inputs) and regional settings
- **Responsive Design**: Mobile-first with light/dark themes

## Tech Stack

- **.NET 10 LTS** (ASP.NET Core, Blazor Interactive Server)
- **SQLite** (Database with EF Core 10)
- **Entity Framework Core 10** (`Microsoft.EntityFrameworkCore.Sqlite`)
- **ASP.NET Core Identity** (Individual Accounts + Cookie Auth)
- **xUnit** (Testing)
- **Custom SaaS Design System** (`tokens.css`, `components.css`, `landing.css`, Light/Dark themes, mobile bottom nav + desktop sidebar, Bootstrap 5 form compatibility)

## Project Structure

```
FoodBudget.sln
├── src/
│   ├── FoodBudget.Web/        - Blazor Server UI, Pages, Components
│   ├── FoodBudget.Core/       - Domain Entities, Interfaces, Business Logic
│   └── FoodBudget.Infrastructure/ - Data Access, EF Core, Repositories
└── tests/
    └── FoodBudget.Tests/      - Unit Tests
```

## Development

### Prerequisites

- .NET 10 SDK
- Git
- GitHub CLI (for PR workflow)

### Getting Started

```bash
git clone <repository-url>
cd FoodBudget
dotnet restore
dotnet build
dotnet test
```

### Running the App

```bash
dotnet run --project src/FoodBudget.Web
```

Navigate to `https://localhost:5001`

### Importing Official Reference Prices (GUS Poland CSV)

FoodBudget does not fabricate food prices. On `/products`, click **Import GUS CSV** to upload official reference prices exported from Poland's Statistics Office (GUS Dziedzinowe Bazy Wiedzy `https://dbw.stat.gov.pl` or Bank Danych Lokalnych `https://bdl.stat.gov.pl`).

Required CSV format (`;` or `,` separated, UTF-8):

```csv
ItemName;ProductCategory;Country;Currency;PricePerUnit;Unit;UnitGrams;SourceName;SourceUrl;DataDate
Rolled oats;GrainsPasta;PL;PLN;8.50;kg;1000;GUS DBW;https://dbw.stat.gov.pl;2026-10-01
Chicken breast;MeatPoultry;PL;PLN;24.90;kg;1000;GUS DBW;https://dbw.stat.gov.pl;2026-10-01
```

- `ItemName`: English or Russian product name (matched against catalog)
- `ProductCategory`: fallback enum (`Vegetables`, `Fruits`, `Dairy`, `MeatPoultry`, `FishSeafood`, `GrainsPasta`, `Bakery`, `LegumesNuts`, `OilsCondiments`, `Beverages`, `ReadyMeals`, `SnacksSweets`, `Frozen`, `Other`)
- `Country` / `Currency`: ISO code (e.g. `PL` / `PLN` — currencies are never mixed)
- `PricePerUnit` / `Unit` / `UnitGrams`: numeric price per `UnitGrams` grams
- `SourceName` / `SourceUrl` / `DataDate` (`YYYY-MM-DD`)

### Deployment & Backups

See [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for Docker, low-cost VPS/PaaS hosting, HTTPS/HSTS reverse proxy setup, and SQLite backup scripts (`scripts/backup-sqlite.sh`, `scripts/backup-sqlite.ps1`).

## License

Free for personal and non-commercial use.

## Contributing

This is a personal project. Feedback and suggestions are welcome via GitHub Issues.