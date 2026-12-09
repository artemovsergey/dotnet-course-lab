# Почему EF Core выполняет `Where` только при `ToListAsync`

Когда вы пишете запрос в Entity Framework Core, может показаться, что каждая строчка сразу бежит в базу данных за результатом. На самом деле EF Core работает как официант в кафе: пока вы перечисляете блюда (`Where`, `OrderBy`, `Select`), он просто записывает заказ в блокнот. На кухню он отправится только тогда, когда вы скажете: «Посчитайте и принесите» — то есть вызовете `ToListAsync()`, `FirstOrDefaultAsync()` или `CountAsync()`.

Такое поведение называется **отложенным выполнением** (deferred execution), а главную роль здесь играет интерфейс `IQueryable<T>`.

### `IQueryable` против `IEnumerable`: где происходит фильтрация

Таблица в контексте данных (`DbSet<Order>`) реализует интерфейс `IQueryable<Order>`. Когда вы вызываете на нём `.Where(...)`, вы не фильтруете объекты в оперативной памяти. Вместо этого вы достраиваете **дерево выражений** (Expression Tree) — чертёж будущего SQL-запроса.

Если же работать с коллекцией как с `IEnumerable<Order>`, правила меняются: `IEnumerable` ничего не знает про SQL и умеет фильтровать только готовые объекты в памяти вашего приложения с помощью обычного делегата `Func<T, bool>`.

Посмотрим на рабочий пример:

```csharp
using Microsoft.EntityFrameworkCore;

public record Order(int Id, string Customer, decimal Total, bool IsPaid);

public class AppDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();
}

public class OrderService(AppDbContext db)
{
    public async Task<List<Order>> GetPaidLargeOrdersAsync(decimal minTotal)
    {
        // Шаг 1: формируем чертёж запроса (IQueryable<Order>).
        // На этой строчке сетевого обращения к БД ещё НЕТ.
        IQueryable<Order> query = db.Orders
            .Where(o => o.IsPaid)
            .Where(o => o.Total >= minTotal);

        // Шаг 2: материализация.
        // Только здесь EF Core переводит дерево выражений в SQL:
        // SELECT ... FROM "Orders" WHERE "IsPaid" = TRUE AND "Total" >= @p0
        // и асинхронно загружает результат в память.
        List<Order> result = await query.ToListAsync();

        return result;
    }
}
```

Благодаря тому что `Where` возвращает `IQueryable<Order>`, мы можем склеивать условия по частям — например, добавлять фильтр по дате или клиенту только тогда, когда пользователь заполнил соответствующие поля на форме поиска.

### Типичная ошибка: ранняя материализация

Самый частый промах на практике — вызвать `ToListAsync()` (или случайно привести запрос к `IEnumerable` через `AsEnumerable()`) **до** вызова `Where`:

```csharp
// ОШИБКА: сначала тащим ВСЮ таблицу в память, и только потом фильтруем
var allOrders = await db.Orders.ToListAsync();
var paid = allOrders.Where(o => o.IsPaid).ToList();
```

Почему это возникает? Студент видит знакомый метод `.Where()` и думает, что он всегда работает одинаково. Но после `ToListAsync()` у нас в руках уже `List<Order>`, а значит — вызывается `Enumerable.Where` вместо `Queryable.Where`. База данных послушно выполняет `SELECT * FROM Orders` без единого `WHERE`, перегоняет по сети тысячи строк, забивает оперативную память, и лишь затем C# отбрасывает 99% записей.

---

### Контрольный вопрос

**Вопрос:** Сколько SQL-запросов отправит в базу данных следующий код, если после него нет других строк?
```csharp
var query = db.Orders.Where(o => o.Total > 1000).OrderBy(o => o.Customer);
```

**Короткий ответ:** Ноль. Этот код только строит дерево выражений `IQueryable<Order>`; SQL-запрос выполнится лишь при материализации (например, через `await query.ToListAsync()` или в цикле ` await foreach`).
