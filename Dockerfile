FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["FoodBudget.sln", "./"]
COPY ["src/FoodBudget.Core/FoodBudget.Core.csproj", "src/FoodBudget.Core/"]
COPY ["src/FoodBudget.Infrastructure/FoodBudget.Infrastructure.csproj", "src/FoodBudget.Infrastructure/"]
COPY ["src/FoodBudget.Web/FoodBudget.Web.csproj", "src/FoodBudget.Web/"]
COPY ["tests/FoodBudget.Tests/FoodBudget.Tests.csproj", "tests/FoodBudget.Tests/"]

RUN dotnet restore "src/FoodBudget.Web/FoodBudget.Web.csproj"

COPY . .
WORKDIR "/src/src/FoodBudget.Web"
RUN dotnet publish "FoodBudget.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN mkdir -p /app/data /app/logs && chown -R app:app /app
USER app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ConnectionStrings__DefaultConnection="DataSource=/app/data/foodbudget.db;Cache=Shared"

EXPOSE 8080
VOLUME ["/app/data"]

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FoodBudget.Web.dll"]
