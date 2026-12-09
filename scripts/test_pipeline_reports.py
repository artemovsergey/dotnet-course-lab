#!/usr/bin/env python3
"""Тесты выбора последнего отчёта: номер речека важнее mtime и имени."""

from __future__ import annotations

import importlib.util
import sys
import tempfile
import unittest
from pathlib import Path

PIPELINE = Path(__file__).with_name("pipeline.py")
SPEC = importlib.util.spec_from_file_location("pipeline_for_reports", PIPELINE)
pipeline = importlib.util.module_from_spec(SPEC)
assert SPEC.loader is not None
sys.modules[SPEC.name] = pipeline
SPEC.loader.exec_module(pipeline)


class FindReportsTest(unittest.TestCase):
    def test_recheck_number_wins_over_mtime(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            docs = root / "docs"
            docs.mkdir()
            names = [
                "lecture-01-review.md",
                "lecture-01-recheck-1.md",
                "lecture-01-recheck-2.md",
                "lecture-01-recheck-10.md",
            ]
            for index, name in enumerate(names):
                path = docs / name
                path.write_text(name, encoding="utf-8")
                # Одинаковый mtime — как после git checkout.
                path.touch()
            old_root = pipeline.ROOT
            pipeline.ROOT = root
            try:
                found = pipeline.find_reports("lecture-01")
            finally:
                pipeline.ROOT = old_root
            self.assertEqual(found[-1].name, "lecture-01-recheck-10.md")


if __name__ == "__main__":
    unittest.main()
