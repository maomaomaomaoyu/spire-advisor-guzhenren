"""Compare mod identifiers with a SpireAdvisor vocabulary file."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path
from typing import Any


IDENTIFIER_GROUPS = ("cards", "relics", "actions")


def _load_json(path: Path) -> Any:
    with path.open("r", encoding="utf-8-sig") as stream:
        return json.load(stream)


def vocabulary_entries(payload: Any) -> set[str]:
    """Return all token strings from SpireAdvisor's categories format."""
    categories = payload.get("categories") if isinstance(payload, dict) else None
    if not isinstance(categories, dict):
        raise ValueError("vocabulary must contain a 'categories' object")

    entries: set[str] = set()
    for category_name, category in categories.items():
        if not isinstance(category, dict) or not isinstance(category.get("entries"), list):
            raise ValueError(f"category {category_name!r} must contain an entries array")
        for token in category["entries"]:
            if not isinstance(token, str):
                raise ValueError(f"category {category_name!r} contains a non-string token")
            entries.add(token)
    return entries


def audit_ids(base_vocab: set[str], payload: Any) -> dict[str, list[str]]:
    """Return missing identifiers grouped by entity kind."""
    if not isinstance(payload, dict):
        raise ValueError("identifier file must contain a JSON object")
    report: dict[str, list[str]] = {}
    for group in IDENTIFIER_GROUPS:
        values = payload.get(group, [])
        if not isinstance(values, list) or any(not isinstance(item, str) for item in values):
            raise ValueError(f"{group!r} must be an array of strings")
        report[group] = sorted(set(values) - base_vocab)
    return report


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-vocab", required=True, type=Path)
    parser.add_argument("--ids", required=True, type=Path)
    args = parser.parse_args(argv)

    try:
        base_vocab = vocabulary_entries(_load_json(args.base_vocab))
        report = audit_ids(base_vocab, _load_json(args.ids))
    except (OSError, json.JSONDecodeError, ValueError) as exc:
        print(f"audit error: {exc}", file=sys.stderr)
        return 2

    missing_count = 0
    for group, missing in report.items():
        print(f"{group}: {len(missing)} unknown")
        for identifier in missing:
            print(f"  {identifier}")
        missing_count += len(missing)
    if missing_count:
        print("Base SpireAdvisor vocabulary does not cover all supplied mod identifiers.")
        return 1
    print("All supplied identifiers are present in the base vocabulary.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
