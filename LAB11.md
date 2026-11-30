# Лабораторная работа 11 — Сетевое взаимодействие между контейнерами

Основа — приложение из ЛР 8–10 (Blazor Server: товары, маршруты, чат SignalR, Dockerfile из ЛР 9).
Добавлена база данных PostgreSQL, которая работает в отдельном контейнере, и приложение обращается к ней по имени `db` в пользовательской сети Docker.

## Что сделано

| Пункт задания | Где в коде |
|---|---|
| Пакет `Npgsql.EntityFrameworkCore.PostgreSQL` | `BlazorApp.csproj` (версия 10.0.4 — последняя для .NET 10) |
| Строка подключения из переменной окружения `DB_CONNECTION` | `Program.cs`, `AddDbContext<AppDbContext>(o => o.UseNpgsql(...))` |
| Сущность и контекст (`AppDbContext`, таблица `Items`) | `Models/Item.cs`, `Data/AppDbContext.cs` |
| Эндпоинт `/items` | `Program.cs`: `GET /items`, `GET /items/{id}`, `POST /items` |
| Создание таблицы и начальные данные | `Services/DbInitializer.cs`: `EnsureCreated` + 3 записи, повторные попытки, пока контейнер базы запускается |
| Страница в интерфейсе | `Components/Pages/DbItems.razor` → пункт меню «База данных» (`/db`): список и добавление записей |
| Вариант Б (GitHub Actions) | `.github/workflows/docker-network-test.yml` |
| Доп. задание (Docker Compose) | `docker-compose.yml`: сервисы `db` и `app` в сети `app-network` |

## Вариант А — локально

Все команды выполняются из папки `BlazorApp` (там лежит Dockerfile).

```bash
docker network create app-network

docker run -d --name db \
  --network app-network \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=appdb \
  postgres:16

docker build --network host -t backend-app .   # см. «Замечания»: на этом ноутбуке без --network host не скачать пакеты

docker run -d --name backend-container \
  --network app-network \
  -p 8080:8080 \
  -e DB_CONNECTION="Host=db;Port=5432;Database=appdb;Username=postgres;Password=postgres" \
  backend-app
```

Проверка:

```bash
docker ps
docker network inspect app-network
docker logs backend-container      # «База данных готова (db), записей в Items: 3»
curl http://localhost:8080/items
```

Браузер: http://localhost:8080/items (JSON) и http://localhost:8080/db (страница).

Добавить запись из терминала:

```bash
curl -X POST http://localhost:8080/items -H "Content-Type: application/json" -d '{"name":"Груша"}'
```

Остановить и убрать:

```bash
docker rm -f backend-container db
docker network rm app-network
```

## Доп. задание — Docker Compose

Сначала уберите контейнеры варианта А (порт 8080 должен быть свободен). Образ `backend-app` уже собран в варианте А (если нет — `docker build --network host -t backend-app .`), затем:

```bash
docker compose up                # или -d, чтобы запустить в фоне
docker compose ps
docker network inspect blazorapp_app-network
curl http://localhost:8080/items
docker compose down
```

Compose ждёт, пока база станет «healthy» (`pg_isready`), и только потом запускает приложение. Приложение находит базу по имени сервиса `db`.

## Что снять на скриншоты

1. Браузер: `localhost:8080/items` — JSON с записями из базы.
2. `docker ps` — запущены `db` и `backend-container`.
3. `docker network inspect app-network` — в разделе `Containers` оба контейнера со своими IP.
4. (по желанию) страница «База данных» после добавления записи, `docker logs backend-container`.
5. Доп. задание: `docker compose up` / `docker compose ps` и снова `/items`.

## Замечания

**Сборка образа и ufw.** На ноутбуке включён ufw, а у него по умолчанию запрещена пересылка (routed) трафика, поэтому из контейнеров в bridge-сетях нет выхода в интернет. `dotnet restore` внутри `docker build` в такой сети зависает и падает. Отсюда `--network host` при сборке: сборка идёт через сеть хоста. Самим контейнерам интернет не нужен — приложение и база общаются внутри `app-network`. Чтобы работала обычная команда `docker build -t backend-app .` и `docker compose up --build`, достаточно разрешить пересылку: `sudo ufw default allow routed`.

**Локальный PostgreSQL.** На самом ноутбуке уже работает свой PostgreSQL на порту 5432, поэтому контейнер `db` наружу порт не публикует: приложение обращается к нему только изнутри сети `app-network`. При `dotnet run` без Docker строка по умолчанию (`Host=localhost`) указывает на этот локальный PostgreSQL. Тогда в нём нужна база `appdb` и пароль `postgres`, либо задайте свою строку через `DB_CONNECTION`.
