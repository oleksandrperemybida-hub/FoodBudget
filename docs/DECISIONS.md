# Архитектурные решения и документация

## 2026-11-25 - Этап 1: Environment и Solution Setup

### Решение: Выбор архитектуры проекта

**Выбранный вариант:** Modular Monolith

**Причина:**
- Простота разработки и деплоя (один процесс)
- Четкое разделение бизнес-логики (Core) от инфраструктуры (Infrastructure)
- Возможность постепенной миграции на микросервисы при росте проекта
- MVP требует минимальной конфигурации и быстрой разработки

### Решение: Технологии

**ORM:** Entity Framework Core + SQLite
**Причина:** 
- Единая база данных для MVP
- Cross-platform, легко масштабируется
- EF Core поддерживает миграции

**Frontend:** Blazor Server
**Причина:**
- .NET экосистема, единый язык C#
- Нет необходимости в отдельном frontend фреймворке
- Поддержка ASP.NET Core Identity "из коробки"
- Server-side рендеринг удобен для ранней стадии

**UI:** Bootstrap 5 + кастомный CSS
**Причина:**
- Бесплатно, хорошая поддержка
- Responsive дизайн без дополнительных фреймворков

### Решение: Локализация

**Стек:** IStringLocalizer + .resx файлы
**Причина:**
- Встроенная поддержка в ASP.NET Core
- Прямая интеграция с Razor/Blazor
- Легко расширяется до других языков

### Решение: Без платных сервисов

**Политика:** Все бесплатные технологии, без платных API
**Причина:**
- Бюджет проекта до 100 PLN ограничивает использование платных сервисов
- SQLite не требует отдельного сервера
- AI-ассистент будет реализован через алгоритмы C#, а не через платные API

### Решение: Структура Solution

```
FoodBudget.sln
├── FoodBudget.Web/        (Blazor Server, ~100м)
├── FoodBudget.Core/       (Domain, ~50м)  
├── FoodBudget.Infrastructure/ (Data, ~50м)
└── FoodBudget.Tests/      (xUnit, ~10м)
```

**Почему Core не зависит от других:**
- Core содержит чистую бизнес-логику без привязки к технологиям
- Infrastructure реализует интерфейсы из Core
- Web зависит от Core и Infrastructure

### Решение: EF Core 10 + SQLite и Identity в Clean Architecture (2026-11-27, Этап 2)

- **Версии пакетов:** `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` версии `10.0.15` (совместимо с .NET 10.0.15).
- **Разделение слоёв:** `FoodBudget.Core` не зависит от EF Core и Identity; `IEmailSender` объявлен в `Core`, а `ApplicationUser`, `ApplicationDbContext` и `FileLoggingEmailSender` размещены в `FoodBudget.Infrastructure`.
- **Подтверждение аккаунта в MVP:** `RequireConfirmedAccount = false`, чтобы пользователь после регистрации сразу входил в систему и переходил к настройке профиля, а письма подтверждения/сброса пароля логируются в `ILogger` и локальный файл `logs/emails.log` без платного SMTP.
- **Миграции:** автоматическое применение `Database.MigrateAsync()` при старте приложения с автосозданием директории SQLite-файла.

---

### Решение: Локализация RU/EN через SharedResource + LocalizedDataAnnotationsValidator (2026-11-27, Этап 3)

- **Ресурсы:** единый маркер `SharedResource` в `FoodBudget.Web` и файлы `Resources/SharedResource.resx` (EN) и `Resources/SharedResource.ru.resx` (RU) с обязательным тестом паритета ключей.
- **Переключение языка:** эндпоинт `/Culture/Set?culture=ru|en&redirectUri=...` сохраняет cookie `.AspNetCore.Culture`, обновляет `ApplicationUser.PreferredCulture` для авторизованного пользователя и перенаправляет через `LocalRedirect` (защита от open redirect).
- **Валидация и ошибки Identity:** `LocalizedIdentityErrorDescriber` локализует ошибки ASP.NET Core Identity, а `LocalizedDataAnnotationsValidator` локализует ключи `DataAnnotations` в формах Blazor (работает как в Static SSR, так и в Interactive Server).

---

### Решение: Дизайн-система и Landing Page без внешних CDN (2026-11-27, Этап 3a)

- **Шрифты:** локальные WOFF2-файлы переменной гарнитуры `Inter` (Latin + Cyrillic) в `wwwroot/fonts/` — ноль внешних запросов к CDN.
- **Токены и темы:** CSS-переменные в `wwwroot/css/tokens.css` для светлой и тёмной тем (`[data-theme="dark"]`), пре-рендер скрипт в `App.razor` предотвращает мерцание темы при загрузке; `ThemeToggle` работает через `window.foodBudget.toggleTheme()` даже на Static SSR страницах.
- **Анимации:** исключительно `transform` и `opacity` + SVG `stroke-dashoffset`, `IntersectionObserver` и `requestAnimationFrame` count-up в `wwwroot/js/foodbudget.js`, полная поддержка `@media (prefers-reduced-motion: reduce)`.

---

### Решение: Адаптивный внутренний App Shell и совместимость с Bootstrap-формами (2026-11-29, Этап 4)

- **Навигация:** единый адаптивный shell в `MainLayout.razor` и `NavMenu.razor`: на экранах `>= 900px` отображается фиксированный левый sidebar (`256px`), на мобильных (`< 900px`) — нижняя панель навигации (`.fb-bottom-nav`) с крупными тач-элементами (`>= 48px`) и учётом `env(safe-area-inset-bottom)`.
- **Верхняя панель (`fb-topbar`):** закреплена (`sticky`), содержит переключатели `LanguageSwitcher`, `ThemeToggle` и ссылку на профиль авторизованного пользователя.
- **Стилизация Auth/Manage страниц:** вместо переписывания каждой формы Identity с нуля, в `components.css` добавлены theme-aware переопределения Bootstrap-классов (`.form-control`, `.form-check-input`, `.btn-primary`, `.alert-*`, `.text-muted`) через `--fb-*` токены, а все Auth-страницы (`Login`, `Register`, `ForgotPassword`, `ResetPassword`, `ForgotPasswordConfirmation`, `AccessDenied`, `Lockout`, `NotFound`) и `ManageLayout` переведены на `.auth-card` / `.fb-card`.

---

### Решение: Модель профиля UserProfile и пошаговый Onboarding (2026-11-29, Этап 5)

- **Сущность `UserProfile` (отдельно от `ApplicationUser`):** профиль питания, бюджета, семьи и аллергенов вынесен в отдельную таблицу `UserProfiles` (`FoodBudget.Core.Entities.UserProfile`) со связью 1:1 к `ApplicationUser` по `UserId` (уникальный индекс, `Cascade` при удалении аккаунта). При сохранении профиля `PreferredCulture` и `DisplayName` синхронизируются с `ApplicationUser`.
- **Изоляция данных:** `IUserProfileService` принимает только `userId` из `ClaimTypes.NameIdentifier` (никогда `ProfileId` от клиента) и фильтрует все запросы строго по `UserId`.
- **Хранение аллергенов:** список `List<Allergen>` (14 стандартных аллергенов) сериализуется в SQLite через EF Core `ValueConverter` + `ValueComparer` без лишних join-таблиц для MVP.

---

### Решение: Расчёт калорий (Mifflin-St Jeor) и БЖУ в Core (2026-11-29, Этап 6)

- **Чистая бизнес-логика в `Core`:** `CalorieCalculationService` и `MacroCalculationService` размещены в `FoodBudget.Core.Services` без зависимостей от БД и UI.
- **Безопасность и Flexible Mode:** при возрасте `< 18` и режиме `WeightLoss` дефицит калорий никогда не предлагается (`MinorSafetyRestrictionApplied = true`); в `Flexible` режиме цели по калориям и БЖУ не выставляются, если пользователь не задал их вручную.
- **Умеренный дефицит:** в `WeightLoss` используется дефицит 15% (до 450 ккал) с безопасным минимумом (1200 ккал для женщин, 1500 для мужчин, 1350 при неуказанном поле), результат всегда помечается как приблизительный (`IsApproximate = true`).

---

### Решение: Каталог продуктов/рецептов и PriceCalculationService (2026-11-29, Этап 7)

- **Единая модель для seed и пользовательских данных:** `Product` и `Recipe` имеют nullable `UserId` (`null` — глобальный seed-каталог, не-`null` — пользовательские позиции). `CatalogService` всегда фильтрует по `UserId == null || UserId == userId`, изолируя пользовательские продукты и рецепты.
- **Seed-каталог:** 36 продуктов и 32 оригинальных двуязычных рецепта (RU+EN) с привязкой к ингредиентам (`RecipeIngredient`), поэтому КБЖУ и ориентировочная стоимость всегда считаются по ингредиентам через `MacroCalculationService` и `PriceCalculationService`.
- **Честные цены (`PriceCalculationService`):** при отсутствии цены упаковки или несовместимой единице измерения возвращается `Unknown` (`null`) — цены не выдумываются и граммы с миллилитрами без коэффициента не смешиваются.
- **Справочные цены GUS и калибровка:** выдуманные цены из `SeedData` удалены (`PackagePrice = null`). Добавлены `UserProfile.Country` (по умолчанию `PL`), `WeeklyFoodSpendEstimate`, `PriceCalibrationFactor`, модель `ReferencePrice` и импорт из CSV (`ReferencePriceService`) для данных GUS DBW/BDL. Приоритет расчёта: (1) цена пользователя, (2) справочная цена страны/валюты × коэффициент калибровки (с пометкой «примерно», источником и датой), (3) `Unknown`.

---

### Решение: My Pantry, ShelfLifeService и FEFO (2026-11-29, Этап 8)

- **Разделение 3 типов сроков годности:** `UseBy` (строгий предел безопасности, не продлевается заморозкой, просроченные исключаются из рекомендаций), `BestBefore` (ориентир качества, не объявляется автоматически опасным) и `EstimatedExpiry` (приблизительная оценка по правилам `USDA FoodKeeper` при наличии даты покупки; при отсутствии проверенного правила — `Unknown`).
- **Открытые продукты:** при наличии `OpenedAt` и `UseWithinDaysAfterOpening` выбирается более ранняя дата между датой с упаковки и сроком после открытия.
- **История операций:** каждое изменение в `PantryService` записывается в `PantryTransactions` со строгой изоляцией по `UserId`.

---

### Решение: Детерминированный MealPlanningService и заглушка IAiProvider (2026-11-29, Этап 9)

- **Детерминированное планирование на C#:** `MealPlanningService` ранжирует рецепты по приоритетам (исключение аллергенов/запрещённых продуктов → безопасные продукты дома по FEFO → цели режима / Flexible → стоимость → время готовки → любимое → разнообразие) без внешних платных AI API.
- **Сценарий «У меня осталось меньше денег»:** `ReplanForRemainingBudgetAsync` пересобирает оставшиеся дни меню с усиленным приоритетом домашних запасов FEFO и более дешёвых блюд.
- **IAiProvider:** добавлен интерфейс `IAiProvider` и явная заглушка `NotImplementedAiProvider` (не отображается в UI).

---

### Решение: ShoppingListService, вычет Pantry и перенос покупок (2026-11-29, Этап 10)

- **Агрегация и вычет запасов:** `ShoppingListService` объединяет одинаковые ингредиенты из последнего `MealPlan`, вычитает безопасные запасы из `Pantry` (просроченные `UseBy` игнорируются) и оценивает стоимость через 3-уровневый `PriceCalculationService`.
- **Покупка и перенос в Pantry:** при отметке «куплено» можно указать необязательную фактическую сумму (`PaidAmount`), которая сохраняется как пользовательская цена при переносе купленного товара в `My Pantry`.
- **Экспорт:** CSV формируется в UTF-8 с BOM (`data:text/csv;charset=utf-8;base64,...`) и поддерживается печать страницы через `window.print()`.

---

### Решение: Dashboard и страница статистики (2026-11-29, Этап 11)

- **Dashboard (`/dashboard`):** отображает приветствие, режим питания, бюджет/потрачено/остаток с прогресс-баром, дневные КБЖУ с `FbProgressRing` (или фактические показатели без давления в `Flexible` Mode), меню на сегодня, истекающие продукты (FEFO), сводку Pantry и Shopping List.
- **Statistics (`/statistics`):** дневная разбивка калорий/БЖУ по текущему плану и распределение продуктов кладовой по статусам свежести.

---

### Решение: Аудит безопасности и полное удаление данных пользователя (2026-11-29, Этап 12)

- **Аудит страниц и XSS:** подтверждено отсутствие `MarkupString` во всех `.razor`-файлах и наличие `[Authorize]` на всех защищённых маршрутах; удалены неиспользуемые шаблонные страницы `Counter.razor` и `Weather.razor`.
- **Полное удаление персональных данных:** добавлен `IUserDataCleanupService` (`UserDataCleanupService`), вызываемый перед `UserManager.DeleteAsync(user)` в `DeletePersonalData.razor`, чтобы при удалении аккаунта удалялись также `ShoppingListItems`, `MealPlans`, `PantryTransactions`, `PantryItems`, пользовательские `Recipes`/`Products` и `UserProfile`.

---

### Решение: Production Docker, ForwardedHeaders и бэкапы SQLite (2026-11-29, Этап 13)

- **Контейнеризация:** добавлен multi-stage `Dockerfile` (non-root `app`, порт `8080`, том `/app/data` для SQLite) и `.dockerignore`.
- **Reverse Proxy и Health Check:** в `Program.cs` добавлены `UseForwardedHeaders` (`XForwardedFor | XForwardedProto`) для корректного HTTPS/HSTS за Caddy/Nginx и анонимный эндпоинт `GET /health`.
- **Резервное копирование:** добавлены скрипты `scripts/backup-sqlite.sh` и `scripts/backup-sqlite.ps1` и руководство `docs/DEPLOYMENT.md`.

---

## Будущие решения

(Пусто - будет заполняться по мере принятия решений)