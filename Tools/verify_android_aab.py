#!/usr/bin/env python3
"""Inspect an Android App Bundle without external dependencies.

Examples:
  python Tools/verify_android_aab.py "Build Android/VoCucTienGioi.aab"
  python Tools/verify_android_aab.py app.aab --json report.json

The compressed ZIP totals are an estimate, not Google Play's device-specific
compressed download size. Delivery is read directly from AAPT2 protobuf XML.
"""
from __future__ import annotations
import argparse
import json
import sys
import zipfile
from collections import defaultdict
from pathlib import Path


def varint(data: bytes, pos: int):
    value = 0
    for shift in range(0, 70, 7):
        if pos >= len(data):
            raise ValueError("Truncated protobuf varint")
        byte = data[pos]
        pos += 1
        value |= (byte & 127) << shift
        if byte < 128:
            return value, pos
    raise ValueError("Invalid protobuf varint")


def fields(data: bytes):
    pos = 0
    while pos < len(data):
        tag, pos = varint(data, pos)
        number, wire = tag >> 3, tag & 7
        if not number:
            raise ValueError("Invalid protobuf field number")
        if wire == 0:
            value, pos = varint(data, pos)
        elif wire in (1, 5):
            size = 8 if wire == 1 else 4
            value = data[pos:pos + size]
            pos += size
        elif wire == 2:
            size, pos = varint(data, pos)
            value = data[pos:pos + size]
            pos += size
        else:
            raise ValueError(f"Unsupported protobuf wire type {wire}")
        if pos > len(data):
            raise ValueError("Truncated protobuf field")
        yield number, wire, value


def xml_element(node: bytes, depth=0):
    if depth > 128:
        raise ValueError("Manifest element nesting exceeds limit")
    # aapt.pb.XmlNode.element = field 1; XmlElement.name = field 3,
    # XmlElement.child = field 5. Text nodes are ignored.
    element = next((v for n, w, v in fields(node) if n == 1 and w == 2), None)
    if element is None:
        return None
    name = ""
    children = []
    for number, wire, value in fields(element):
        if number == 3 and wire == 2:
            name = value.decode("utf-8")
        elif number == 5 and wire == 2:
            child = xml_element(value, depth + 1)
            if child:
                children.append(child)
    return {"name": name, "children": children}


def element_paths(element, prefix=()):
    if not element:
        return
    path = prefix + (element["name"],)
    yield path
    for child in element["children"]:
        yield from element_paths(child, path)


def delivery_type(manifest: bytes):
    paths = list(element_paths(xml_element(manifest)))
    for delivery in ("on-demand", "fast-follow", "install-time"):
        if any(path[-3:] == ("module", "delivery", delivery) for path in paths):
            return delivery
    return None


def inspect(path: Path, expected_module: str, limit_mb: float):
    errors = []
    modules = defaultdict(lambda: {"uncompressed_bytes": 0, "compressed_bytes": 0, "entries": 0})
    with zipfile.ZipFile(path) as bundle:
        manifests = {}
        for entry in bundle.infolist():
            parts = entry.filename.split("/")
            if len(parts) == 3 and parts[1:] == ["manifest", "AndroidManifest.xml"]:
                manifests[parts[0]] = entry.filename
        for entry in bundle.infolist():
            module = entry.filename.split("/", 1)[0]
            if module not in manifests:
                continue
            row = modules[module]
            row["uncompressed_bytes"] += entry.file_size
            row["compressed_bytes"] += entry.compress_size
            row["entries"] += 1
        for module, manifest_path in manifests.items():
            try:
                modules[module]["delivery"] = delivery_type(bundle.read(manifest_path))
            except (ValueError, UnicodeError) as exc:
                modules[module]["delivery"] = None
                errors.append(f"Cannot parse {module} manifest: {exc}")
    if "base" not in modules:
        errors.append("The bundle has no base module")
    elif modules["base"]["compressed_bytes"] > limit_mb * 1_000_000:
        errors.append(f"Base compressed ZIP estimate exceeds {limit_mb:g} MB")
    found = next((name for name in modules if name.casefold() == expected_module.casefold()), None)
    if found is None:
        errors.append(f"Missing downloadable module {expected_module}; art may still be bundled into base")
    elif modules[found]["delivery"] != "on-demand":
        errors.append(f"{found} delivery is {modules[found]['delivery']!r}, expected on-demand")
    return {
        "aab": str(path.resolve()), "aab_bytes": path.stat().st_size,
        "base_compressed_estimate_limit_mb": limit_mb,
        "size_note": "ZIP compressed totals estimate only; Google Play/bundletool measures device-specific download size.",
        "modules": dict(modules), "errors": errors, "ok": not errors,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("aab", type=Path)
    parser.add_argument("--module", default="MobileDownloadArt")
    parser.add_argument("--base-limit-mb", type=float, default=500)
    parser.add_argument("--json", type=Path)
    args = parser.parse_args()
    try:
        result = inspect(args.aab, args.module, args.base_limit_mb)
    except (OSError, zipfile.BadZipFile, ValueError) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2
    print(f"AAB: {result['aab_bytes'] / 1_000_000:.1f} MB")
    print("Module                          ZIP MB    Raw MB  Delivery")
    for name, row in sorted(result["modules"].items()):
        print(f"{name:30} {row['compressed_bytes']/1_000_000:8.1f} {row['uncompressed_bytes']/1_000_000:9.1f}  {row['delivery'] or 'base/unspecified'}")
    print(result["size_note"])
    for error in result["errors"]:
        print("ERROR:", error)
    print("PASS" if result["ok"] else "FAIL")
    if args.json:
        args.json.parent.mkdir(parents=True, exist_ok=True)
        args.json.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return 0 if result["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
