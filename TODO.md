# TODO - FoodBudget

## Этапы разработки (MVP Roadmap)

### Этап 1: Environment и Solution ✅
- [x] Проверить .NET SDK 10 LTS
- [x] Создать структуру Solution (Web, Core, Infrastructure, Tests)
- [x] Настроить зависимости между проектами
- [x] Добавить .gitignore с правилами для SQLite
- [x] Создать README.md
- [ ] Первый коммит и push

### Этап 2: ASP.NET Core, Blazor, SQLite, Identity
- [ ] Настроить ASP.NET Core Identity с Individual Auth
- [ ] Интегрировать EF Core + SQLite (после выхода стабильной версии)
- [ ] Создать базовую структуру страниц и навигацию
- [ ] Настроить HTTPS и безопасность
- [ ] Реализовать регистрацию/вход

### Этап 3: Двуязычный интерфейс RU/EN
- [ ] Настроить IStringLocalizer и .resx файлы
- [ ] Перевести все UI строки
- [ ] Реализовать переключатель языка

### Этап 4: Адаптивный дизайн, темы, навигация
- [ ] Bootstrap 5 + кастомный CSS
- [ ] Mobile-first адаптивность
- [ ] Light/Dark темы
- [ ] Нижняя навигация для мобильных

### Этап 5: Профиль и Onboarding
- [ ] Реализовать профиль пользователя
- [ ] Шаги онбоардинга: количество человек, бюджет, режим питания
- [ ] Настройки профиля (язык, валюта, часовой пояс)

### Этап 6: Режимы питания, калории и БЖУ
- [ ] Реализовать режимы: WEIGHT_LOSS, MAINTENANCE, MUSCLE_GAIN, FLEXIBLE
- [ ] CalorieCalculationService (формула Mifflin-St Jeor)
- [ ] MacroCalculationService

### Этап 7: База продуктов и рецептов (≥30)
- [ ] Модели Product, Recipe
- [ ] Добавить seed-данные (30+ рецептов)
- [ ] Implement PriceCalculationService

### Этап 8: Pantry и Expiration Tracker
- [ ] Реализовать My Pantry с историей операций
- [ ] ShelfLifeService для расчета сроков годности
- [ ] FEFO-алгоритм

### Этап 9: Meal Planner
- [ ] MealPlanningService
- [ ] Приоритеты: аллергены, сроки, цели, бюджет, продукты дома
- [ ] Замена блюд, изменение порций

### Этап 10: Shopping List и Price Engine
- [ ] ShoppingListService
- [ ] PriceCalculationService
- [ ] Экспорт CSV

### Этап 11: Dashboard и статистика
- [ ] Главный дашбород
- [ ] Визуализация: потрачено/осталось, БЖУ
- [ ] Истекающие продукты

### Этап 12: Тестирование и аудит безопасности
- [ ] xUnit тесты для сервисов
- [ ] Проверка изоляции данных по UserId
- [ ] Security audit

### Этап 13: Подготовка к production
- [ ] Dockerfile
- [ ] Инструкция деплоя
- [ ] Резервное копирование SQLite
- [ ] HTTPS/HSTS настройка

---

## Текущая задача
**Этап 1** — создание Solution и базовой структуры проекта.