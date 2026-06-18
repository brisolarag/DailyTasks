# DailyTasks

A daily to-do app: today's tasks, a filterable history grouped by day, and a calendar
showing how many tasks you completed each day.

- **Backend:** ASP.NET Core 8 Web API (Controllers) + Entity Framework Core + SQLite
- **Frontend:** Knockout.js SPA (MVVM) served from `wwwroot`
- **UI language:** English, with dates formatted in Brazilian Portuguese (pt-BR)

## Project structure

```
DailyTasks/
├─ global.json                      # pins the .NET 8 SDK
├─ DailyTasks.sln
└─ src/
   ├─ DailyTasks.Domain/            # entities + enums (no dependencies)
   │  ├─ Entities/                  # TaskItem, Tag, TaskCompletion
   │  └─ Enums/RecurrenceType.cs    # OneOff | Daily
   ├─ DailyTasks.Infrastructure/    # EF Core
   │  └─ Data/                      # DbContext, design-time factory, Migrations/
   └─ DailyTasks.Api/               # Web API + SPA
      ├─ Controllers/               # Tasks, History, Calendar, Tags
      ├─ Services/                  # ITaskService / TaskService (business rules)
      ├─ Dtos/
      └─ wwwroot/                   # index.html, css/, js/ (api.js, app.js), lib/knockout
```

## Domain model & rules

- **TaskItem** — `Title`, `Description`, `StartAt` (date + time), `Recurrence`, `Tags` (N:N).
- **TaskCompletion** — one row per (task, day). Single source of truth for "what was done on
  day X" → drives both the calendar and the history. Unique index on `(TaskItemId, Date)`.

| Recurrence | Home behaviour | Counter |
|---|---|---|
| **OneOff** | Shows every day from `StartAt` until completed. On the day it's completed it stays (struck through); from the next day it leaves Home and lives only in History. | `Day N` = days since start |
| **Daily** | Shows every day; completed once per day; always returns the next day. | `streak` = consecutive completed days |

- **History** — grouped by day (desc), filter by date range / status / tag. Completed items
  group under their completion day; pending one-offs group under their start day.
- **Calendar** — each day shows the count of `TaskCompletion` rows for that day.

## Run

From the `DailyTasks` folder:

```bash
dotnet run --project src/DailyTasks.Api
```

Then open http://localhost:5185. The SQLite database (`dailytasks.db`) and its schema are
created automatically on first start via EF Core migrations.

### Useful commands

```bash
dotnet build                                   # build everything
dotnet ef migrations add <Name> \              # add a migration (run from DailyTasks/)
  --project src/DailyTasks.Infrastructure \
  --startup-project src/DailyTasks.Api \
  --output-dir Data/Migrations
```

To start from an empty database, stop the app and delete `src/DailyTasks.Api/dailytasks.db`.

## API

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/tasks/today?date=YYYY-MM-DD` | Home list for a day (default: today) |
| POST | `/api/tasks` | Create a task |
| PUT | `/api/tasks/{id}` | Update a task |
| DELETE | `/api/tasks/{id}` | Delete a task (and its history) |
| PUT | `/api/tasks/{id}/completion` | Mark complete/incomplete for a day |
| GET | `/api/history?from=&to=&status=&tag=` | History grouped by day |
| GET | `/api/calendar?year=&month=` | Per-day completion counts |
| GET | `/api/tags` | All tags |

Swagger UI is available at `/swagger` in the Development environment.
