import React, { useEffect, useMemo, useState } from 'react';

const API = import.meta.env.VITE_API_URL || 'http://127.0.0.1:5199';
const CATEGORIES = ['Все категории', 'Еда', 'Транспорт', 'Учёба', 'Сервисы'];

const money = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
});

const date = new Intl.DateTimeFormat('ru-RU', { day: '2-digit', month: 'long' });

export default function App() {
  const [expenses, setExpenses] = useState([]);
  const [summary, setSummary] = useState({ total: 0, byCategory: [] });
  const [category, setCategory] = useState('Все категории');
  const [status, setStatus] = useState('loading');
  const [error, setError] = useState('');
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setStatus('loading');
      setError('');
      try {
        const query = category === 'Все категории' ? '' : `?category=${encodeURIComponent(category)}`;
        const [listRes, summaryRes] = await Promise.all([
          fetch(`${API}/api/expenses${query}`),
          fetch(`${API}/api/expenses/summary`),
        ]);
        if (!listRes.ok || !summaryRes.ok) throw new Error(`API вернул ${listRes.status}`);
        const [list, totals] = await Promise.all([listRes.json(), summaryRes.json()]);
        if (!cancelled) {
          setExpenses(list);
          setSummary(totals);
          setStatus('ready');
        }
      } catch (e) {
        if (!cancelled) {
          setError(e.message);
          setStatus('error');
        }
      }
    }
    load();
    return () => { cancelled = true; };
  }, [category, reloadKey]);

  const average = useMemo(
    () => (expenses.length ? summary.total / expenses.length : 0),
    [summary.total, expenses.length],
  );

  const maxCategory = Math.max(1, ...summary.byCategory.map((item) => item.amount));

  return (
    <div className="app">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark">₽</span>
          <div>
            <strong>ExpenseTracker</strong>
            <span>учёт расходов</span>
          </div>
        </div>
        <nav>
          <a className="nav-item active" href="#"><span>▦</span> Обзор</a>
          <a className="nav-item" href="#"><span>≡</span> Все траты</a>
          <a className="nav-item" href="#"><span>◔</span> Отчёты</a>
          <a className="nav-item" href="#"><span>⚙</span> Настройки</a>
        </nav>
        <div className="api-card">
          <span className={`dot ${status === 'ready' ? 'ok' : status === 'error' ? 'bad' : ''}`} />
          <div>
            <strong>{status === 'ready' ? 'API на связи' : status === 'error' ? 'API недоступен' : 'Подключение…'}</strong>
            <span>{API.replace('http://', '')}</span>
          </div>
        </div>
      </aside>

      <main className="main">
        <header className="topbar">
          <div>
            <p className="eyebrow">Декабрь 2026 · ИБ-243</p>
            <h1>Расходы за месяц</h1>
          </div>
          <div className="topbar-actions">
            <select value={category} onChange={(e) => setCategory(e.target.value)}>
              {CATEGORIES.map((item) => <option key={item}>{item}</option>)}
            </select>
            <button className="primary" onClick={() => setReloadKey((key) => key + 1)}>Обновить</button>
          </div>
        </header>

        {status === 'error' && <div className="error">Не удалось загрузить данные: {error}</div>}

        <section className="stats">
          <div className="stat">
            <span>Всего за период</span>
            <strong>{money.format(summary.total)}</strong>
            <small>по всем категориям</small>
          </div>
          <div className="stat">
            <span>Записей</span>
            <strong>{expenses.length}</strong>
            <small>в текущей выборке</small>
          </div>
          <div className="stat accent">
            <span>Средняя трата</span>
            <strong>{money.format(average)}</strong>
            <small>на одну запись</small>
          </div>
        </section>

        <div className="content">
          <section className="panel list-panel">
            <div className="panel-head">
              <h2>Последние траты</h2>
              <span className="pill">{expenses.length} записей</span>
            </div>
            {status === 'loading' && <div className="skeleton">Загрузка…</div>}
            <ul className="expenses">
              {expenses.map((item) => (
                <li key={item.id}>
                  <div className="expense-icon">{item.category.slice(0, 1)}</div>
                  <div className="expense-text">
                    <strong>{item.title}</strong>
                    <span>{item.category} · {date.format(new Date(`${item.spentAt}T00:00:00`))}</span>
                  </div>
                  <b>{money.format(item.amount)}</b>
                </li>
              ))}
            </ul>
          </section>

          <section className="panel summary-panel">
            <div className="panel-head">
              <h2>По категориям</h2>
            </div>
            <div className="categories">
              {summary.byCategory.map((item) => (
                <div className="category" key={item.category}>
                  <div className="category-row">
                    <span>{item.category}</span>
                    <b>{money.format(item.amount)}</b>
                  </div>
                  <div className="bar"><i style={{ width: `${(item.amount / maxCategory) * 100}%` }} /></div>
                  <small>{(item.share * 100).toFixed(1)}% от суммы</small>
                </div>
              ))}
            </div>
            <div className="hint">
              <strong>Откуда данные?</strong>
              <p>React-клиент получает JSON с Minimal API на ASP.NET Core. Суммы считает сервер, интерфейс только показывает.</p>
            </div>
          </section>
        </div>
      </main>
    </div>
  );
}
