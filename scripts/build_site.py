#!/usr/bin/env python3
"""Собирает сайт курса в dist/site и печатает PDF через Chrome.

Запуск из корня репозитория предмета:
    python3 scripts/build_site.py            # сайт и PDF УМК
    python3 scripts/build_site.py --no-pdf   # только сайт

Сайт — производный артефакт: источник правды остаётся в Markdown. Страницы
повторяют структуру плана, ничего не дописывают и не сокращают.
"""

from __future__ import annotations

import argparse
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parent.parent
SITE = ROOT / "dist" / "site"
CSS = """\
:root {
  --navy: #0f2740; --accent: #14b8a6; --ink: #1f2d3d;
  --muted: #64748b; --line: #d8dee7; --bg: #fbfcfd; --code: #0b1220;
}
* { box-sizing: border-box; }
body {
  margin: 0 auto; max-width: 52rem; padding: 2rem 1.25rem 4rem;
  font: 16px/1.6 "PT Serif", Georgia, serif; color: var(--ink); background: var(--bg);
}
header.site { border-bottom: 3px solid var(--navy); padding-bottom: .75rem; margin-bottom: 1.5rem;
  display: flex; flex-wrap: wrap; gap: .5rem 1.25rem; align-items: baseline; }
header.site .brand { font-weight: 700; color: var(--navy); text-decoration: none; font-size: 1.05rem; }
header.site nav { margin-left: auto; display: flex; gap: 1rem; font-size: .9rem; }
header.site nav a { color: var(--muted); text-decoration: none; }
header.site nav a:hover { color: var(--accent); }
h1, h2, h3, h4, h5 { font-family: "Inter", "Segoe UI", Arial, sans-serif; line-height: 1.25; color: var(--navy); }
h1 { font-size: 1.9rem; margin: 0 0 .75rem; }
h2 { font-size: 1.35rem; margin: 2rem 0 .6rem; }
h3 { font-size: 1.1rem; margin: 1.5rem 0 .5rem; }
h4, h5 { font-size: 1rem; margin: 1.2rem 0 .4rem; }
a { color: #0b6f8a; }
table { border-collapse: collapse; width: 100%; margin: 1rem 0; font-size: .93rem; }
th, td { border: 1px solid var(--line); padding: .45rem .6rem; text-align: left; vertical-align: top; }
th { background: #eef2f6; font-family: "Inter", Arial, sans-serif; font-size: .85rem; }
pre { background: #232629; color: #cfcfc2; padding: .85rem 1rem; border-radius: 8px;
  overflow-x: auto; font-size: .84rem; line-height: 1.45; }
pre code { color: inherit; display: block; }
code { font-family: "JetBrains Mono", Consolas, monospace; font-size: .88em; }
/* Pandoc skylighting, тема breezedark */
code span { color: #cfcfc2; }
code span.al { color: #95da4c; background-color: #4d1f24; font-weight: bold; }
code span.an { color: #3f8058; }
code span.at { color: #2980b9; }
code span.bn { color: #f67400; }
code span.bu { color: #7f8c8d; }
code span.cf { color: #fdbc4b; font-weight: bold; }
code span.ch { color: #3daee9; }
code span.cn { color: #27aeae; font-weight: bold; }
code span.co { color: #7a7c7d; }
code span.cv { color: #7f8c8d; }
code span.do { color: #a43340; }
code span.dt { color: #2980b9; }
code span.dv { color: #f67400; }
code span.er { color: #da4453; text-decoration: underline; }
code span.ex { color: #0099ff; font-weight: bold; }
code span.fl { color: #f67400; }
code span.fu { color: #8e44ad; }
code span.im { color: #27ae60; }
code span.in { color: #c45b00; }
code span.kw { color: #f0c674; font-weight: bold; }
code span.op { color: #cfcfc2; }
code span.ot { color: #27ae60; }
code span.pp { color: #27ae60; }
code span.re { color: #2980b9; background-color: #153042; }
code span.sc { color: #3daee9; }
code span.ss { color: #da4453; }
code span.st { color: #f44f4f; }
code span.va { color: #27aeae; }
code span.vs { color: #da4453; }
code span.wa { color: #da4453; }
p code, li code, td code { background: #eef2f6; padding: .05rem .3rem; border-radius: 4px; }
blockquote { margin: 1rem 0; padding: .5rem 1rem; border-left: 3px solid var(--accent);
  background: #f1fbf9; color: #20404a; }
img { max-width: 100%; height: auto; border: 1px solid var(--line); border-radius: 6px; background: #fff; }
figure { margin: 1.25rem 0; }
figcaption, em.caption { color: var(--muted); font-size: .88rem; }
.slide { border-top: 2px solid var(--line); padding-top: 1.25rem; margin-top: 2rem; }
.slide:first-of-type { border-top: none; }
.status { display: inline-block; font: .75rem/1 "Inter", Arial, sans-serif; text-transform: uppercase;
  letter-spacing: .05em; padding: .25rem .5rem; border-radius: 999px; }
.status.planned { background: #eef2f6; color: var(--muted); }
.status.reviewed { background: #e8f7f4; color: #0f766e; }
.status.ready { background: #e6f4ea; color: #1b6b34; }
.status.draft { background: #fdf2e3; color: #8a5a12; }
footer.site { margin-top: 3rem; padding-top: 1rem; border-top: 1px solid var(--line);
  color: var(--muted); font-size: .85rem; }
.split { display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem; }
.split > div { background: #fff; border: 1px solid var(--line); border-radius: 10px; padding: 1rem 1.1rem; }
.split h2 { margin-top: 0; }
@media (max-width: 720px) { .split { grid-template-columns: 1fr; } }
.tools-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 1rem; margin: 1.25rem 0 2rem; }
.tool-card { background: #fff; border: 1px solid var(--line); border-top: 4px solid var(--accent); border-radius: 10px; padding: 1rem 1.1rem; }
.tool-card h3 { margin: 0 0 .35rem; font-size: 1.02rem; }
.tool-tag { display: inline-block; font: .72rem/1 "Inter", Arial, sans-serif; text-transform: uppercase; letter-spacing: .05em; color: #0f766e; background: #e8f7f4; border-radius: 999px; padding: .3rem .55rem; margin-bottom: .55rem; }
.tool-card p { margin: .35rem 0 .75rem; font-size: .94rem; }
.tool-links { display: flex; flex-wrap: wrap; gap: .4rem .8rem; font-size: .85rem; }
.tool-links a { text-decoration: none; border-bottom: 1px dashed #0b6f8a; }
.table-wrap { overflow-x: auto; }
@media (max-width: 720px) { .table-wrap table { min-width: 620px; } }
"""

FAVICON = """\
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
<rect width="64" height="64" rx="14" fill="#0f2740"/>
<rect x="14" y="34" width="8" height="16" fill="#14b8a6"/>
<rect x="28" y="24" width="8" height="26" fill="#14b8a6"/>
<rect x="42" y="16" width="8" height="34" fill="#f59e0b"/>
</svg>
"""


HEADER = """\
<header class="site">
  <a class="brand" href="{root}index.html">{code} · {title}</a>
  <nav>
    <a href="{root}index.html#lectures">Лекции</a>
    <a href="{root}index.html#practices">Практики</a>
    <a href="{root}tools.html">Инструменты</a>
    {interactive_link}
    {umk_link}
  </nav>
</header>
"""

FOOTER = """\
<footer class="site">
  Собрано из Markdown скриптом <code>scripts/build_site.py</code>.
  Группа {group}, {year} учебный год.
</footer>
"""

PAGE = """\
<!DOCTYPE html>
<html lang="ru">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title>
<link rel="icon" href="{root}favicon.svg" type="image/svg+xml">
<link rel="stylesheet" href="{root}style.css">
</head>
<body>
{header}
<main>
{body}
</main>
{footer}
</body>
</html>
"""

def asset_map() -> dict[str, str]:
    """Каталоги вложений всех разделов курса, а не только первого."""
    result = {}
    for chapter in sorted((ROOT / "course").glob("chapter-*")):
        if (chapter / "assets").is_dir():
            result[f"../../course/{chapter.name}/assets/"] = f"{chapter.name}/assets/"
    return result


ASSET_MAP = asset_map()

MD_HREF = re.compile(r'(href=")(?!https?://|#|mailto:)([^"]+?)\.md(#[^"]*)?"')


def load(rel: str) -> dict:
    path = ROOT / rel
    if not path.exists():
        return {}
    return yaml.safe_load(path.read_text(encoding="utf-8")) or {}


def course_meta() -> dict:
    data = load("course.yaml")
    return data.get("course") or data


def pandoc(md_text: str, source: Path, shift: int = 0) -> str:
    res = subprocess.run(
        ["pandoc", "-f", "markdown", "-t", "html5", "--wrap=none",
         "--highlight-style=breezedark"],
        input=md_text, capture_output=True, text=True,
    )
    if res.returncode != 0:
        print(f"ERROR: pandoc на {source}: {res.stderr.strip()}", file=sys.stderr)
        return ""
    return res.stdout


def strip_frontmatter(md: str) -> str:
    return re.sub(r"^---\n.*?\n---\n", "", md, count=1, flags=re.S)


def rewrite_assets(html: str) -> str:
    for src, dst in ASSET_MAP.items():
        html = html.replace(src, dst)
    return html


def copy_assets() -> int:
    copied = 0
    for src, dst in ASSET_MAP.items():
        src_dir = (SITE / src).resolve()
        dst_dir = SITE / dst
        if not src_dir.exists():
            continue
        if dst_dir.exists():
            shutil.rmtree(dst_dir)
        shutil.copytree(src_dir, dst_dir, ignore=shutil.ignore_patterns("exec"))
        copied += len(list(dst_dir.rglob("*")))
    return copied


def copy_built_presentations() -> int:
    """Кладёт собранные презентации рядом с сайтом.

    PDF и доска Excalidraw — основные форматы; HTML-колода остаётся
    экспериментальной и копируется вместе с ними, но в индексе не ссылается.
    """
    source = ROOT / "presentations" / "built"
    if not source.exists():
        return 0
    copied = 0
    for deck in sorted(path for path in source.iterdir() if path.is_dir()):
        if not any(deck.iterdir()):
            continue
        target = SITE / "presentations" / deck.name
        if target.exists():
            shutil.rmtree(target)
        shutil.copytree(deck, target)
        copied += len(list(target.rglob("*")))
    return copied


def copy_interactive() -> int:
    source = ROOT / "templates" / "interactive"
    if not source.exists():
        return 0
    target = SITE / "interactive"
    if target.exists():
        shutil.rmtree(target)
    shutil.copytree(source, target)
    return len(list(target.rglob("*")))


def copy_slides() -> int:
    source = ROOT / "templates" / "slides"
    if not source.exists():
        return 0
    target = SITE / "slides"
    if target.exists():
        shutil.rmtree(target)
    shutil.copytree(source, target)
    return len(list(target.rglob("*")))


def write_page(rel: str, title: str, body: str, meta: dict, root: str) -> None:
    umk_link = ""
    if (ROOT / "dist" / "umk" / "umk.md").exists():
        umk_link = f'<a href="{root}umk.html">УМК</a>'
    interactive_link = ""
    if (ROOT / "templates" / "interactive" / "request.html").exists():
        interactive_link = f'<a href="{root}interactive/request.html">Интерактив</a>'
    page = PAGE.format(
        title=title,
        root=root,
        header=HEADER.format(root=root, code=meta.get("code", ""),
                             title=meta.get("title", ""), umk_link=umk_link,
                             interactive_link=interactive_link),
        body=body,
        footer=FOOTER.format(group=meta.get("group", ""), year=meta.get("year", "")),
    )
    path = SITE / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(page, encoding="utf-8")


def lesson_state(lid: str, file: str, planned: bool) -> str:
    if planned or not file or not (ROOT / file).exists():
        return "planned"
    stem = Path(file).stem
    if not (ROOT / "docs" / f"{stem}-review.md").exists():
        return "draft"
    umk = ROOT / "dist" / "umk" / "umk.md"
    if umk.exists() and lid in umk.read_text(encoding="utf-8", errors="ignore"):
        return "ready"
    return "reviewed"


def index_page(plan: dict, meta: dict) -> str:
    rows = []
    groups: dict[str, list[str]] = {"lecture": [], "practice": [], "other": []}
    for section in plan.get("sections") or []:
        for lesson in section.get("lessons") or []:
            lid = str(lesson.get("id", ""))
            file = str(lesson.get("file") or "")
            kind = str(lesson.get("kind") or "other")
            state = lesson_state(lid, file, bool(lesson.get("planned", True)))
            label = {"lecture": "Лекция", "practice": "Практика", "selfstudy": "СР"}.get(
                kind, "Занятие")
            if state == "planned":
                title = lessons_title(lesson)
                href = ""
                item = f'<li>{title} <span style="color:#64748b">— в подготовке</span></li>'
            else:
                stem = Path(file).stem
                chapter = Path(file).parent.name
                href = f"{chapter}/{stem}.html"
                title = f'<a href="{href}">{lessons_title(lesson)}</a>'
                extra = []
                built = ROOT / "presentations" / "built" / lid
                deck = str(lesson.get("presentation") or "")
                if (built / "course.pdf").exists():
                    extra.append(f'<a href="presentations/{lid}/course.pdf">PDF</a>')
                elif deck and (ROOT / deck).exists():
                    deck_stem = Path(deck).stem
                    deck_chapter = Path(deck).parent.name
                    extra.append(f'<a href="{deck_chapter}/{deck_stem}.html">слайды</a>')
                if (built / "board.png").exists():
                    extra.append(f'<a href="presentations/{lid}/board.png">доска</a>')
                if (ROOT / "templates" / "slides" / f"{lid}.html").exists():
                    extra.append(f'<a href="slides/{lid}.html">слайды</a>')
                tail = f' · {" · ".join(extra)}' if extra else ""
                item = (f'<li>{title} <span style="color:#64748b">— {lid}, '
                        f'{lesson.get("hours", "")} ч{tail}</span></li>')
            groups[kind if kind in groups else "other"].append(item)
            rows.append(
                f'<tr><td>{lid}</td><td>{label}</td><td>{title}</td>'
                f'<td>{lesson.get("hours", "")}</td>'
                f'<td><span class="status {state}">{state}</span></td></tr>'
            )
    plan_rows = "\n".join(rows)
    lectures = "\n".join(groups["lecture"]) or "<li>Лекций пока нет</li>"
    practices = "\n".join(groups["practice"]) or "<li>Практик пока нет</li>"
    other = groups["other"]
    other_block = ""
    if other:
        other_block = "<h2>Другие занятия</h2><ul>\n" + "\n".join(other) + "\n</ul>"
    body = f"""\
<h1>{meta.get('code', '')}. {meta.get('title', '')}</h1>
<p>{meta.get('specialty', '')} · группа {meta.get('group', '')} · {meta.get('year', '')} учебный год ·
преподаватель {meta.get('teacher', '')}</p>
<p>Часы: всего {plan.get('hours', {}).get('total', '')}, теория {plan.get('hours', {}).get('theory', '')},
практика {plan.get('hours', {}).get('practice', '')},
самостоятельная работа {plan.get('hours', {}).get('selfstudy', '')}.</p>

<div class="split">
  <div>
    <h2 id="lectures">Лекции</h2>
    <p style="color:#64748b;margin-top:0">Теория и разборы — открываются отдельными страницами.</p>
    <ul>
{lectures}
    </ul>
  </div>
  <div>
    <h2 id="practices">Практики</h2>
    <p style="color:#64748b;margin-top:0">Пошаговые работы с командами, проверками и скриншотами.</p>
    <ul>
{practices}
    </ul>
  </div>
</div>

{other_block}

<h2>План занятий</h2>
<div class="table-wrap">
<table>
<thead><tr><th>ID</th><th>Вид</th><th>Тема</th><th>Часы</th><th>Статус</th></tr></thead>
<tbody>
{plan_rows}
</tbody>
</table>
</div>
<p>Статусы: <span class="status planned">planned</span> — материала нет,
<span class="status draft">draft</span> — написан, не проверен,
<span class="status reviewed">reviewed</span> — проверен методистом,
<span class="status ready">ready</span> — вошёл в собранный УМК.</p>
<p><a href="tools.html">Какими инструментами сделаны схемы и скриншоты →</a></p>
"""
    return body


def tools_page() -> str:
    data = load("docs/tools-used.yml")
    tools = data.get("tools") or []
    if not tools:
        return ""
    cards = []
    for tool in tools:
        links = "\n".join(
            f'<a href="{link.get("href", "")}">{link.get("label", "открыть")}</a>'
            for link in tool.get("links") or []
        )
        cards.append(
            f'<article class="tool-card">'
            f'<span class="tool-tag">{tool.get("tag", "инструмент")}</span>'
            f'<h3>{tool.get("name", "")}</h3>'
            f'<p>{tool.get("what", "")}</p>'
            f'<div class="tool-links">{links}</div>'
            f'</article>'
        )
    body = f"""\
<h1>Инструменты, которыми сделан курс</h1>
<p>Каждый визуал и скриншот — не «нарисованная картинка», а результат работы
конкретного инструмента. Ниже — что применялось, что именно оно сделало и где
посмотреть результат.</p>
<div class="tools-grid">
{chr(10).join(cards)}
</div>
<h2>Принцип</h2>
<p>Исходник (Markdown, Mermaid, D2, Vega-Lite, код) лежит в Git. Отдельный
детерминированный шаг собирает PNG, SVG, PDF или скриншот. Поэтому материал
можно пересобрать после правки, а не перерисовывать вручную.</p>
<p><a href="index.html">← Вернуться к плану курса</a></p>
"""
    return body



def lessons_title(lesson: dict) -> str:
    return str(lesson.get("title", ""))


def material_page(md_rel: str, title: str, meta: dict, root: str) -> str:
    body = rewrite_assets(pandoc(strip_frontmatter((ROOT / md_rel).read_text(encoding="utf-8")),
                                 ROOT / md_rel))
    # Внутри курса материалы ссылаются друг на друга как lecture-01.md.
    # На сайте эти же ссылки должны вести на собранные .html-страницы.
    body = MD_HREF.sub(
        lambda match: f'{match.group(1)}{match.group(2)}.html{match.group(3) or ""}"',
        body,
    )
    return body


PRESENTATION_ASSET = re.compile(r'(src="|\]\()assets/')


def presentation_page(md_rel: str) -> str:
    body = pandoc(strip_frontmatter((ROOT / md_rel).read_text(encoding="utf-8")), ROOT / md_rel)
    body = re.sub(r"<!-- notes:.*?-->", "", body, flags=re.S)
    parts = re.split(r"<hr\s*/?>", body)
    slides = []
    for number, part in enumerate(parts, 1):
        part = part.strip()
        if not part:
            continue
        slides.append(f'<section class="slide" id="slide-{number}">\n{part}\n</section>')
    return "\n".join(slides)


def umk_page(meta: dict, root: str) -> str | None:
    umk_md = ROOT / "dist" / "umk" / "umk.md"
    if not umk_md.exists():
        return None
    text = umk_md.read_text(encoding="utf-8").replace("<!-- PAGEBREAK -->", "")
    html = rewrite_assets(pandoc(text, umk_md))
    return html


def print_pdf(html_rel: str, pdf_rel: str) -> Path | None:
    chrome = shutil.which("google-chrome") or shutil.which("chromium")
    if not chrome:
        print("WARN: Chrome не найден — PDF не напечатан", file=sys.stderr)
        return None
    url = (SITE / html_rel).resolve().as_uri()
    out = ROOT / pdf_rel
    out.parent.mkdir(parents=True, exist_ok=True)
    res = subprocess.run(
        [chrome, "--headless", "--disable-gpu", "--no-sandbox",
         "--no-pdf-header-footer", f"--print-to-pdf={out}", url],
        capture_output=True, text=True,
    )
    if res.returncode != 0 or not out.exists():
        print(f"WARN: Chrome не напечатал PDF: {res.stderr.strip()[:200]}", file=sys.stderr)
        return None
    return out


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--no-pdf", action="store_true", help="не печатать PDF")
    args = ap.parse_args()

    plan = load("plan.yml")
    if not plan.get("sections"):
        print("ERROR: plan.yml пуст", file=sys.stderr)
        return 1
    meta = course_meta()

    if SITE.exists():
        shutil.rmtree(SITE)
    SITE.mkdir(parents=True)
    (SITE / "style.css").write_text(CSS, encoding="utf-8")
    (SITE / "favicon.svg").write_text(FAVICON, encoding="utf-8")

    write_page("index.html", f"{meta.get('code', '')} — план курса", index_page(plan, meta), meta, "")

    extra_pages = 0
    tools_body = tools_page()
    if tools_body:
        write_page("tools.html", "Инструменты курса", tools_body, meta, "")
        extra_pages += 1

    pages = 0
    for section in plan.get("sections") or []:
        for lesson in section.get("lessons") or []:
            lid = str(lesson.get("id", ""))
            file = str(lesson.get("file") or "")
            if lesson_state(lid, file, bool(lesson.get("planned", True))) == "planned":
                continue
            stem = Path(file).stem
            chapter = Path(file).parent.name
            body = material_page(file, lessons_title(lesson), meta, "../")
            write_page(f"{chapter}/{stem}.html", lessons_title(lesson), body, meta, "../")
            pages += 1
            deck = str(lesson.get("presentation") or "")
            if deck and (ROOT / deck).exists():
                deck_name = Path(deck).stem
                deck_chapter = Path(deck).parent.name
                body = presentation_page(deck)
                write_page(f"{deck_chapter}/{deck_name}.html",
                           f"Презентация к занятию {lid}", body, meta, "../")
                pages += 1

    umk_body = umk_page(meta, "")
    if umk_body:
        write_page("umk.html", "УМК", umk_body, meta, "")
        pages += 1
    else:
        print("WARN: dist/umk/umk.md нет — страница УМК не собрана", file=sys.stderr)

    assets = copy_assets()
    interactive = copy_interactive()
    slides = copy_slides()
    decks = copy_built_presentations()
    print(f"Сайт: dist/site; страниц {pages + extra_pages + 1}, файлов вложений {assets}, "
          f"презентаций {decks}, интерактив {interactive}, слайдов {slides}")

    if args.no_pdf:
        return 0
    if umk_body:
        pdf = print_pdf("umk.html", "dist/umk/umk.pdf")
        if pdf:
            print(f"PDF:  {pdf.relative_to(ROOT)}")
    for section in plan.get("sections") or []:
        for lesson in section.get("lessons") or []:
            file = str(lesson.get("file") or "")
            lid = str(lesson.get("id", ""))
            if lesson_state(lid, file, bool(lesson.get("planned", True))) == "planned":
                continue
            stem = Path(file).stem
            chapter = Path(file).parent.name
            pdf = print_pdf(f"{chapter}/{stem}.html", f"dist/pdf/{stem}.pdf")
            if pdf:
                print(f"PDF:  {pdf.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
