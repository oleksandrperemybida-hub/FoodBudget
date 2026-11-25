# FoodBudget

**Smart Meal Planner & Food Management SaaS**

A web application that helps users plan meals, manage food inventory, and optimize food budgets. Built with .NET 10, Blazor Server, and SQLite.

## Features

- **Meal Planning**: Generate meal plans based on budget, preferences, and available ingredients
- **Food Pantry**: Track products with expiration dates and quantities
- **Shopping Lists**: Auto-generated lists with prices and quantities
- **Nutrition Tracking**: Calories and macros (protein, fat, carbs, fiber)
- **Multi-language Support**: Russian and English
- **Responsive Design**: Mobile-first with light/dark themes

## Tech Stack

- **.NET 10 LTS** (ASP.NET Core, Blazor Server)
- **SQLite** (Database)
- **Entity Framework Core**
- **ASP.NET Core Identity**
- **xUnit** (Testing)
- **Bootstrap 5** (UI)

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

## License

Free for personal and non-commercial use.

## Contributing

This is a personal project. Feedback and suggestions are welcome via GitHub Issues.