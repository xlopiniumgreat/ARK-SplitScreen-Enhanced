"""Offline check of the installer's C# string literals and UTF-8 catalogs (Python 3.8+)."""

from pathlib import Path
import re
import sys


ROOT = Path(__file__).resolve().parents[1]
LANGUAGES = {"en", "es", "ja", "ko", "pt-BR", "zh-Hans"}
ROWS = 222
TABLES = {"Messages", "Prefixes", "Patterns"}
PLACEHOLDER = re.compile(r"\$[1-4](?![0-9])")

# Tokenize strings, character literals and comments as units. This keeps braces,
# quotes and examples inside them from looking like calls or initializer entries.
TOKEN = re.compile(
    r'(?P<comment>//[^\r\n]*|/\*[\s\S]*?\*/)'
    r'|(?P<string>@"(?:[^"]|"")*"|"(?:[^"\\\r\n]|\\.)*")'
    r"|'(?:[^'\\\r\n]|\\.)*'|\w+|\S"
)
ESCAPE = re.compile(r"\\(x[0-9a-fA-F]{1,4}|u[0-9a-fA-F]{4}|U[0-9a-fA-F]{8}|.)")
SIMPLE = dict(zip("0abfnrtv\\'\"", "\0\a\b\f\n\r\t\v\\'\""))


def decode_string(literal):
    if literal.startswith('@"'):
        return literal[2:-1].replace('""', '"')

    def unescape(match):
        code = match[1]
        if code in SIMPLE:
            return SIMPLE[code]
        if len(code) > 1:
            return chr(int(code[1:], 16))
        raise ValueError(f"Unknown C# escape {match[0]!r}")

    text = ESCAPE.sub(unescape, literal[1:-1])
    # C# can spell a single character as two UTF-16 surrogate escapes.
    return text.encode("utf-16-le", "surrogatepass").decode("utf-16-le")


def source_keys(source):
    """Yield (group, line number, English key) for static localization lookups."""
    tokens = [m for m in TOKEN.finditer(source) if m.lastgroup != "comment"]
    table = None
    depth = 0
    for i, token in enumerate(tokens):
        value = token[0]
        if value in TABLES and i + 1 < len(tokens) and tokens[i + 1][0] == "=":
            table, depth = value, 0
        if table:
            if value == "{":
                depth += 1
            elif value == "}":
                depth -= 1
            elif value == ";" and depth == 0:
                table = None

        # Rollback and backup messages also call Localize("...") directly.
        if (value == "Localize" and i + 3 < len(tokens) and tokens[i + 1][0] == "("
                and tokens[i + 2].lastgroup == "string" and tokens[i + 3][0] == ")"):
            line = source.count("\n", 0, token.start()) + 1
            yield value, line, decode_string(tokens[i + 2][0]).strip()
            continue
        if value == "T" and i + 1 < len(tokens) and tokens[i + 1][0] == "(":
            group, start, end = "T", i + 2, ")"
        elif table and value == "{" and depth == 2:
            group, start, end = table, i + 1, "}"
        else:
            continue
        pair = tokens[start:start + 4]
        if (len(pair) == 4 and pair[0].lastgroup == pair[2].lastgroup == "string"
                and pair[1][0] == "," and pair[3][0] == end):
            line = source.count("\n", 0, token.start()) + 1
            yield group, line, decode_string(pair[2][0]).strip()


def validate(sources, catalogs):
    errors = []
    for lang in sorted(LANGUAGES - catalogs.keys()):
        errors.append(f"Missing locales/{lang}.tsv")

    english = {}
    substitutions = {}
    for lang, text in sorted(catalogs.items()):
        lines = text.splitlines()
        if len(lines) != ROWS:
            errors.append(f"{lang}.tsv expected {ROWS} rows, found {len(lines)}")
        for n, line in enumerate(lines, 1):
            location = f"{lang}.tsv:{n}"
            columns = line.split("\t")
            if len(columns) != 2 or columns[0] != f"{n:03d}":
                errors.append(f"{location} expected ID {n:03d}, one tab and a value")
                continue
            key = columns[1].strip()
            if not key:
                errors.append(f"{location} empty value")
                continue
            if lang == "en":
                if key in english:
                    errors.append(f"{location} duplicate English key from row {english[key]}")
                english[key] = n
            if "$" in PLACEHOLDER.sub("", key):
                errors.append(f"{location} invalid placeholder")
            # Translations may change word order. Repeated placeholders still count.
            substitutions[lang, n] = sorted(PLACEHOLDER.findall(key))

    for (lang, n), actual in substitutions.items():
        expected = substitutions.get(("en", n))
        if expected is not None and actual != expected:
            errors.append(f"{lang}.tsv:{n} expected placeholders {expected}, found {actual}")

    groups, keys = set(), set()
    for name, source in sorted(sources.items()):
        for group, line, key in source_keys(source):
            groups.add(group)
            keys.add(key)
            if key not in english:
                errors.append(f"{name}:{line} {group} key missing in en.tsv: {key!r}")
    for group in sorted((TABLES | {"T"}) - groups):
        errors.append(f"No literal pairs found for {group} in root C# files")
    return errors, len(keys)


def main():
    try:
        sources = {p.name: p.read_text(encoding="utf-8-sig") for p in ROOT.glob("*.cs")}
        catalogs = {p.stem: p.read_text(encoding="utf-8-sig") for p in (ROOT / "locales").glob("*.tsv")}
        errors, count = validate(sources, catalogs)
    except (OSError, ValueError) as exc:
        errors = [str(exc)]
    if errors:
        for error in errors:
            print(error, file=sys.stderr)
        return 1
    print(f"PASS {len(catalogs)} locales, {ROWS} rows each, {count} distinct English keys in C#")
    return 0


if __name__ == "__main__":
    sys.exit(main())
