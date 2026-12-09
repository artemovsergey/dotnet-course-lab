---
id: 2-l2
kind: lecture
number: 2
title: "База данных, EF Core и SQL: где живут данные"
hours: 2
prerequisites: ["1-p1"]
outcomes: ["ПК 1.2", "ОК 2"]
sources: ["efcore", "sqlite", "dbeaver"]
file: "course/chapter-02/lecture-02.md"
planned: false
---

# База данных, EF Core и SQL: где живут данные

В первой версии расходы лежали в JSON-файле. Для одного пользователя этого хватает,
но стоит подключить второй клиент, и файл превращается в узкое место: два процесса
пишут одновременно, один затирает данные другого. База данных решает три задачи:
хранит данные на диске, обеспечивает целостность и умеет искать быстрее, чем
последовательное чтение файла.

## 1. Зачем приложению база данных

Представьте, что API и консоль работают с одним `expenses.json`. Консоль прочитала
файл, добавила трату и собирается записать его обратно. В это время API тоже
прочитал старую версию и записал свою. Одно из изменений исчезнет. Это не редкий
случай, а обычная гонка записи.

База данных берёт запись на себя. Она хранит строки в таблицах, проверяет типы,
поддерживает индексы и выполняет запрос целиком, а не отдаёт файл приложению.
В учебном проекте используется SQLite: одна база — один файл, не нужен отдельный
сервер. Для PostgreSQL код почти не меняется, но об этом позже.

![Схема базы: таблица Expenses с полями Id, Title, Amount, Category, SpentAt и CreatedAt](assets/visuals/ch02-erd.png)

На ER-диаграмме одна таблица. Это нормально для первого шага: связи появятся,
когда мы добавим пользователей и бюджеты. Важно, что у каждой строки есть `Id`,
а у полей — типы и ограничения.

## 2. Таблица, строки и SQL

Таблица `Expenses` состоит из строк, каждая строка — один расход. Колонки задают
тип и ограничения. В SQLite таблица создаётся таким запросом:

```sql
CREATE TABLE "Expenses" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Expenses" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Amount" TEXT NOT NULL,
    "Category" TEXT NOT NULL,
    "SpentAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
CREATE INDEX "IX_Expenses_Category" ON "Expenses" ("Category");
CREATE INDEX "IX_Expenses_SpentAt" ON "Expenses" ("SpentAt");
```

`Amount` в SQLite хранится как `TEXT`, потому что EF Core отображает `decimal`
в текстовый формат, чтобы не потерять копейки. Это особенность провайдера, а не
ошибка. В PostgreSQL тот же `decimal` станет `numeric(18,2)`.

Выборка всех трат выглядит привычно:

```sql
SELECT "Id", "Title", "Amount", "Category", "SpentAt", "CreatedAt"
FROM "Expenses"
ORDER BY "SpentAt" DESC, "Id" DESC;
```

Условие по категории и периоду добавляет `WHERE`:

```sql
SELECT * FROM "Expenses"
WHERE "Category" = 'Еда'
  AND "SpentAt" >= '2026-12-01'
ORDER BY "SpentAt";
```

Индекс по `Category` и `SpentAt` нужен не для красоты. Без него SQLite читает всю
таблицу, чтобы найти подходящие строки. На шести записях разницы не видно,
на тысяче — уже видно.

## 3. EF Core: модель вместо ручного SQL

EF Core — объектно-реляционный mapper. Вы описываете классы и `DbContext`,
а провайдер строит SQL. Модель остаётся той же, что в консоли:

```csharp
public sealed class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public string Category { get; set; } = "";
    public DateOnly SpentAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

`ExpenseDbContext` объявляет таблицу и настройки полей:

```csharp
public sealed class ExpenseDbContext : DbContext
{
    public DbSet<Expense> Expenses => Set<Expense>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var expense = modelBuilder.Entity<Expense>();
        expense.Property(x => x.Title).HasMaxLength(120).IsRequired();
        expense.Property(x => x.Category).HasMaxLength(40).IsRequired();
        expense.Property(x => x.Amount).HasPrecision(18, 2);
        expense.HasIndex(x => x.Category);
        expense.HasIndex(x => x.SpentAt);
    }
}
```

Цепочка вызова выглядит так: endpoint вызывает `db.Expenses.Where(...)`, EF Core
переводит выражение в SQL, провайдер отправляет его в SQLite, строки превращаются
в объекты `Expense`. На схеме показаны все шаги, включая материализацию.

![Путь запроса EF Core: endpoint, DbContext, LINQ, SQL, SQLite и объекты в памяти](assets/visuals/ch02-ef-pipeline.png)

Важно понимать, где заканчивается C# и начинается SQL. `Where(x => x.Amount > 100)`
переводится в `WHERE "Amount" > 100`. А вызов собственного метода внутри `Where`
EF Core перевести не сможет и выбросит исключение. Это не ограничение ради
ограничения: база не знает вашего C#-кода.

## 4. Чтение, запись и сводка

Список с фильтрами собирается из `IQueryable`. Запрос не выполняется, пока
не вызван `ToListAsync`:

```csharp
var query = db.Expenses.AsNoTracking();

if (!string.IsNullOrWhiteSpace(category))
    query = query.Where(x => x.Category == category);
if (from is not null)
    query = query.Where(x => x.SpentAt >= from);
if (to is not null)
    query = query.Where(x => x.SpentAt <= to);

var items = await query
    .OrderByDescending(x => x.SpentAt)
    .ThenByDescending(x => x.Id)
    .ToListAsync();
```

`AsNoTracking` сообщает EF Core, что объекты не будут меняться. Для чтения это
экономит память и время: не нужно следить за изменениями. Для редактирования
такой режим не подходит.

Сводка по категориям считается на стороне базы:

```csharp
var totals = await db.Expenses
    .GroupBy(x => x.Category)
    .Select(g => new
    {
        Category = g.Key,
        Amount = g.Sum(x => x.Amount)
    })
    .OrderByDescending(x => x.Amount)
    .ToListAsync();
```

`GROUP BY` и `SUM` выполняет SQLite, а не C#. Это важно для больших таблиц:
в память приходят уже готовые группы, а не все строки. Результат для нашего
набора показан на графике.

![Итоги по категориям: Учёба 1 200, Еда 860, Транспорт 845, Сервисы 299 рублей](assets/visuals/category-totals.png)

График построен по ответу `GET /api/expenses/summary`. Сумма четырёх категорий
равна 3 204,00 рубля — тому же итогу, который показывает консоль. Совпадение
не случайно: оба интерфейса читают одну модель и одно правило суммы.

## 5. DBeaver: увидеть базу своими глазами

Код скрывает SQL, и это удобно, пока запрос работает. Когда данные выглядят
странно, полезно открыть базу отдельным клиентом. DBeaver подключается к SQLite
файлу и показывает таблицы, индексы и содержимое.

Порядок подключения:

```text
1. Database → New Database Connection → SQLite
2. Path: projects/expense-tracker/src/ExpenseTracker.Api/expenses.db
3. Test Connection → Finish
4. Развернуть Tables → Expenses → Data
```

В окне данных видно шесть строк, типы колонок и индексы. Если API добавил трату,
в DBeaver достаточно нажать Refresh. Это тот же файл, а не копия: клиент читает
актуальное состояние.

![DBeaver: подключение к SQLite, таблица Expenses и шесть демонстрационных трат](assets/screenshots/dbeaver.png)

DBeaver полезен не только для просмотра. Через него можно выполнить запрос,
который не попал в API, и сравнить результат с ответом endpoint'а. Например,
посчитать сумму за декабрь напрямую:

```sql
SELECT SUM(CAST("Amount" AS REAL)) AS total
FROM "Expenses"
WHERE "SpentAt" LIKE '2026-12%';
```

Если сумма совпадает с `GET /api/expenses/summary`, слой данных работает
согласованно. Если нет, ищите расхождение в фильтре или в формате даты.

## 6. Типичные ошибки

Первая ошибка — забыть `await` перед `ToListAsync`. Запрос вернёт `Task`, а не
список, и следующий код упадёт. Компилятор подскажет, но не всегда: иногда
`Task` просто попадёт в JSON как пустой объект.

Вторая — держать один `DbContext` на всё приложение. `DbContext` не потокобезопасен;
его создают на запрос. В ASP.NET Core это делает `AddDbContext` с областью
`Scoped`.

Третья — менять базу вручную в DBeaver и удивляться, почему API не видит
изменений. SQLite может держать файл заблокированным, а EF Core кэширует
некоторые метаданные. Для учебного проекта правило простое: схему меняем через
код, данные — через API или DBeaver, но не одновременно.

Четвёртая — хранить деньги в `REAL`. В SQLite `REAL` — это число с плавающей
точкой, и `0.1 + 0.2` даст не `0.3`. Поэтому `decimal` и `numeric(18,2)` остаются
обязательными.

## План лекции

1. Показать, почему JSON-файл не выдерживает двух клиентов.
2. Разобрать таблицу `Expenses`, типы колонок и индексы.
3. Проследить путь LINQ-запроса до SQL и обратно.
4. Собрать фильтры и сводку по категориям на стороне базы.
5. Подключить DBeaver и сверить данные с ответом API.
6. Разобрать типичные ошибки при работе с `DbContext`.

## Контрольные вопросы

1. Почему два процесса с общим JSON-файлом могут потерять запись?
2. Зачем таблице `Expenses` индексы по `Category` и `SpentAt`?
3. Почему в SQLite `decimal` отображается как `TEXT`?
4. Чем `IQueryable` отличается от `List` в цепочке LINQ?
5. Что делает `AsNoTracking` и когда его нельзя применять?
6. Где выполняется `GROUP BY` в запросе сводки?
7. Зачем подключать DBeaver, если API уже показывает данные?
8. Почему `DbContext` нельзя держать одним объектом на всё приложение?
