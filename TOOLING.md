# Инструментарий курса: одно решение

Дата: 2026-12-09. Документ фиксирует стек, который берём в работу после разбора обзоров ChatGPT, DeepSeek, MiniMax, Qwen, GigaChat, GLM, Google, Perplexity, Grok и Claude Code.

Принцип: **контент как код, проверка как часть сборки**. Агент пишет исходник (Markdown, `.mmd`, `.d2`, `.excalidraw`, Vega-Lite JSON, код), детерминированный CLI делает PNG/SVG/PDF/PPTX/MP4. Никаких «нарисованных» скриншотов и цифр без источника.

## 1. Решение по слоям

| Слой | Берём | Зачем | Резерв |
|---|---|---|---|
| Лекция, практика, УМК | Markdown + YAML frontmatter, код в Git | один исходник, diff, ревью, повторная сборка | — |
| Простые схемы | **Mermaid** (`.mmd`) | flowchart, sequence, ER, state; нативно в GitHub | Kroki |
| Архитектура | **D2** (`.d2`) | слои API, БД, клиенты, deployment; чистый layout | Mermaid |
| Концепт-доски | **Excalidraw** (`.excalidraw`) | «объяснить на пальцах», рукописный стиль, доска-презентация | SVG |
| Слайды | **Slidev** | Markdown, подсветка кода, анимации, PDF/PNG/PPTX | Marp |
| Печать и конспект | **Typst** | A4-конспект, методичка, быстрый PDF | Pandoc → DOCX |
| Графики | **Vega-Lite** (JSON + CSV) | воспроизводимые данные, оси, единицы, источник | matplotlib |
| Скриншоты web | **Playwright** | Swagger, React, сайт курса; фиксированный viewport | shot-scraper |
| Скриншоты терминала | **VHS** (`.tape`) | реальный `dotnet`, `psql`, `git` | freeze |
| Скриншоты Avalonia | **Xvfb + ffmpeg/import** | десктопное окно без физического дисплея | Avalonia headless |
| Мобильное | **React Native + Expo** | Expo Go / удалённый Metro; сейчас — web-превью | Maestro, когда есть устройство |
| Анимации | **Manim CE** | 1–2 технических explainer на тему | Remotion для React-UI |
| Редактируемый PPTX | **PptxGenJS** | если преподавателю нужен PowerPoint | Slidev `pptx` |
| Документы колледжа | **Pandoc** | DOCX/PPTX из Markdown | LibreOffice |

### Что не берём в ядро

- **TALA** — платный closed-source add-on к D2; D2 остаётся MPL-2.0.
- **tldraw** — production-лицензия; для курса не нужен.
- **draw.io XML** — многословен для слабых моделей; сложные схемы закрывает D2.
- **PlantUML** — только если понадобится C4/UML-набор; не по умолчанию.
- **Платные генераторы** (Gamma, Napkin, Recraft, Canva) — не критическая зависимость.
- **SchemaCrawler** — лицензия не MIT; для ERD берём `tbls`/Mermaid.
- **21 библиотека Visual Lab** — это лаборатория, не продакшн-стек.

## 2. Стек приложения

Один сквозной пример, который проходит через все занятия:

1. **.NET 10 console** — типы, коллекции, файлы, тесты.
2. **ASP.NET Core Minimal API + OpenAPI/Swagger** — те же модели, HTTP, JSON, ошибки.
3. **EF Core + SQLite** для теста, **PostgreSQL** для «как в бою»; DBeaver CE для просмотра БД.
4. **Avalonia** — десктопный клиент.
5. **React + Vite** — веб-клиент.
6. **React Native + Expo** — мобильный клиент; на текущей машине без телефона проверяем через Expo web, native-скриншот появится при устройстве/эмуляторе.

Почему SQLite в тесте: нет локального сервера БД, SQLite открывается в DBeaver и не требует Docker. PostgreSQL добавляем, когда появится среда.

## 3. Модели и роли

Базовая модель сейчас: `opencode-go/deepseek-v4.1-flash`.

Доступные фронтирные кандидаты в OpenCode Go:

- `opencode-go/gpt-6-luna`
- `opencode-go/gpt-5.6-luna`
- `opencode-go/deepseek-v4-pro`
- `opencode-go/gemini-4-argon`
- `opencode-go/kimi-k3.1-pro`
- `opencode-go/qwen4-max`
- `opencode-go/qwen3.8-max`
- `opencode-go/glm-5.4`
- `opencode-go/grok-4.7`
- `opencode-go/minimax-m4`
- `opencode-go/claude-haiku-5-5` (быстрая, не топовая)
- `opencode-go/step-5`

Рабочие лошадки: `deepseek-v4.1-flash`, `glm-5.3-flash`, `qwen3.8-flash`, `minimax-m3.1-flash`, `mimo-v2.6-flash`, `hy4-flash`.

### Комбинации для проверки

| Комбинация | Лектор | Практик | Методист | Визуал/QA | Планировщик, УМК |
|---|---|---|---|---|---|
| **A. База** | flash | flash | flash | flash | flash |
| **B. Фронтир-ядро** | gpt-6-luna | deepseek-v4-pro | gemini-4-argon | gemini-4-argon | flash |
| **C. Reasoning** | deepseek-v4-pro | qwen4-max | gpt-6-luna | gemini-4-argon | flash |
| **D. Long-context/code** | kimi-k3.1-pro | glm-5.4 | claude-haiku-5-5 | gemini-4-argon | flash |
| **E. Сбалансированная** | gpt-6-luna | deepseek-v4.1-flash | qwen4-max | gemini-4-argon | flash |

Гипотезы:

- фронтир на лекторе и методисте даёт факты, структуру и меньше реворков;
- на коротком фрагменте фронтир выигрывает в полноте (24/25 против 23/25 и 21/25), но склонен превышать лимит объёма — см. `docs/model-pilot.md`;
- практик выигрывает от сильной модели на коде и тестах, но шаблон и запуск важнее модели;
- визуал — отдельная мультимодальная модель (Gemini), иначе «слепой» агент не проверит скриншот;
- планировщик и УМК — рабочая лошадка, если шаблон жёсткий.

### Как проверяем

1. Один и тот же seed: тема, план, исходники, промпт.
2. Одна лекция и одна практика на комбинацию; сначала пилот на одном разделе, потом полный материал у победителя.
3. Оценки: рубрика методиста (тема, факты, механика, код, структура, источники), визуальный QA, `dotnet build/test`, smoke-тест API, число реворков, время, токены.
4. Итог: таблица «комбинация → качество → цена → что берём».

## 4. Обязательные проверки

- `dotnet build` / `dotnet test`;
- запуск API и smoke-тест `/health`, `/api/...`, `/swagger`;
- Playwright: Swagger, React, Expo web; фиксированный viewport 1440×900 и 390×844;
- VHS: терминальные команды;
- `@excalidraw/cli check` для досок;
- визуальный QA: наложения, обрезка, контраст, кириллица;
- PDF: текст извлекается, страницы не пустые;
- методист: рубрика и `return_to`;
- каждая картинка рядом с командой/исходником, которая её создала.

## 5. Что считается готовым для тестовой пары

- лекция: объяснение, схема процесса, архитектура, код, график/анимация, проверка понимания;
- практика: шаги с командами, реальный вывод, скриншоты, тесты, критерии, эталон;
- Slidev PDF + Typst-конспект (или HTML-страница);
- исходники схем и скриншотов в Git;
- отчёт: что сработало, что нет, что меняем в пайплайне.

## 6. Ограничения текущей машины

- нет физического телефона и доступа к рабочему компьютеру;
- React Native проверяем через Expo web/удалённый Metro, native-скриншот — позже;
- Avalonia запускаем под Xvfb;
- DBeaver CE нужно установить; резерв — `dbvr` CLI/CloudBeaver;
- Docker есть, но локальная БД в тесте не обязательна: SQLite.
