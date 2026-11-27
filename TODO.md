# TODO - FoodBudget

## Этапы разработки (MVP Roadmap)

### Этап 1: Environment и Solution ✅
- [x] Проверить .NET SDK 10 LTS
- [x] Создать структуру Solution (Web, Core, Infrastructure, Tests)
- [x] Настроить зависимости между проектами
- [x] Добавить .gitignore с правилами для SQLite
- [x] Создать README.md
- [x] Первый коммит и push

### Этап 2: ASP.NET Core, Blazor, SQLite, Identity ✅
- [x] Настроить ASP.NET Core Identity с Individual Auth
- [x] Интегрировать EF Core 10.0.15 + SQLite с миграциями (`InitialIdentitySchema`)
- [x] Реализовать `IEmailSender` (`FileLoggingEmailSender` в лог/файл)
- [x] Настроить HTTPS/HSTS, Antiforgery и защиту маршрутов (`[Authorize]` на `/dashboard`)
- [x] Реализовать регистрацию, вход, выход, управление аккаунтом и удаление данных

### Этап 3: Двуязычный интерфейс RU/EN ✅
- [x] Настроить IStringLocalizer и .resx файлы (`SharedResource.resx`, `SharedResource.ru.resx`)
- [x] Локализовать страницы приложения, Identity-формы, ошибки Identity и DataAnnotations
- [x] Реализовать переключатель языка (`/Culture/Set`) с сохранением в cookie и профиле пользователя
- [x] Добавить xUnit-тест паритета ключей RU/EN (`LocalizationParityTests`)

### Этап 3a: Дизайн-система и Landing Page
- [ ] Создать CSS дизайн-систему (светлая/тёмная темы, локальный шрифт, SVG-иконки, компоненты UI)
- [ ] Создать адаптивный анимированный Landing Page (RU/EN)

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
**Этап 3a** — Дизайн-система и Landing Page (светлая/тёмная темы, локальный шрифт, SVG-иконки, UI-компоненты, анимированный Landing RU/EN).
Известные проблемы: нет.