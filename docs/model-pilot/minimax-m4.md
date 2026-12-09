## Почему EF Core выполняет `Where` только при `ToListAsync`

Когда вы пишете `db.Orders.Where(o => o.IsPaid)`, ничего не происходит. Ни одного запроса к базе, ни одной прочитанной строки. Это самая непривычная часть EF Core: метод `Where` здесь не фильтрует, а только записывает намерение.

Причина — в типе, который возвращает `db.Orders`. Это `IQueryable<Order>`, а не `IEnumerable<Order>`. Разница между ними не в коллекции, а в том, что именно получает `Where`:

- у `IEnumerable<T>` он принимает `Func<T, bool>` — обычную функцию, которую можно только вызвать;
- у `IQueryable<T>` — `Expression<Func<T, bool>>`, то есть дерево выражений, которое можно прочитать и перевести.

Поэтому один и тот же предикат даёт два разных результата. В `db.Orders.Where(o => o.IsPaid)` лямбда становится деревом выражений, EF Core превращает его в `WHERE` и отправляет на сервер. В `db.Orders.ToList().Where(o => o.IsPaid)` лямбда — уже обычный делегат: сначала в приложение приезжает вся таблица, потом по ней идёт цикл.

`ToListAsync()` — точка, где намерение превращается в действие. Провайдер отправляет `SELECT` с `WHERE` и материализует результат в `List<Order>`. То же делают `CountAsync`, `FirstOrDefaultAsync`, `AnyAsync`.

```csharp
public async Task<List<Order>> GetPaidOrdersAsync(
    ShopContext db, decimal minTotal)
{
    // IQueryable<Order>: запрос описан, но ещё не выполнен
    IQueryable<Order> query = db.Orders
        .Where(o => o.IsPaid && o.Total >= minTotal);

    // База не тронута: ToString() покажет будущий SQL
    Console.WriteLine(query.ToString());

    // Здесь уходит SELECT ... WHERE IsPaid AND Total >= @minTotal
    return await query.ToListAsync();
}
```

Типичная ошибка — поставить `ToList()` слишком рано: `(await db.Orders.ToListAsync()).Where(o => o.IsPaid).ToList()`. Код компилируется и даёт верный результат, поэтому ошибку не замечают. Но в базу уходит `SELECT * FROM Orders`, а фильтрация идёт в приложении: на тестовой базе это незаметно, на реальной — секунды задержки и лишняя память. Возникает она потому, что после `ToList()` тип меняется с `IQueryable<Order>` на `List<Order>`, а у списка `Where` уже не умеет переводиться в SQL.

**Контрольный вопрос.** Почему `db.Orders.Where(o => o.IsPaid)` не выполняет запрос сразу?

**Ответ.** `Where` у `IQueryable<T>` только строит дерево выражений; в базу запрос уходит при `ToListAsync()`.
