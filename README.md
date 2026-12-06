# TripSplit

TripSplit — кросплатформний застосунок для планування групових подорожей та розподілу витрат між учасниками, розроблений у межах курсової роботи.

## Функціональні можливості

- Реєстрація та авторизація користувачів.
- Створення та управління груповими подорожами.
- Планування маршруту та ведення чеклістів.
- Управління учасниками подорожей.
- Облік спільних витрат та контроль бюджету.
- Розподіл витрат порівну, за сумами або відсотками.
- Автоматичний розрахунок балансів учасників.
- Оптимізація взаєморозрахунків жадібним та точним алгоритмами.
- Підтвердження погашення заборгованостей.
- Фінансова статистика та експорт звітів у CSV.

## Технології

- C#, .NET 10
- .NET MAUI, XAML, MVVM
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- ASP.NET Core Identity, JWT
- xUnit

## Встановлення та запуск

### Необхідне програмне забезпечення

- .NET SDK 10
- .NET MAUI
- PostgreSQL

### 1. Клонування репозиторію

```powershell
git clone https://github.com/fetanik/TripSplit.git
cd TripSplit
```

### 2. Створення бази даних

```sql
CREATE DATABASE tripsplit_v2;
```

### 3. Налаштування User Secrets

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=tripsplit_v2;Username=postgres;Password=<пароль>" --project TripSplit.Api
```

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project TripSplit.Api
```

### 4. Застосування міграцій

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project TripSplit.Api --startup-project TripSplit.Api
```

### 5. Запуск серверної частини

```powershell
dotnet run --project TripSplit.Api --launch-profile http
```

API доступний за адресою `http://localhost:5270`.

### 6. Запуск клієнтського застосунку (Windows)

В окремому терміналі:

```powershell
dotnet build ./TripSplit.Mobile/TripSplit.Mobile.csproj -t:Run -f net10.0-windows10.0.19041.0
```

## Демонстраційні дані

Для наповнення бази демонстраційними даними необхідно зареєструвати користувача `olena@gmail.com` та виконати:

```powershell
dotnet run --project TripSplit.DevSeed -- --course
```

## Тестування

```powershell
dotnet test TripSplit.Api.Tests
```

## Автор

Тетяна Фесюк.
