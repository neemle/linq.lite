#!/usr/bin/env python3
"""Count distinct resolved package identities in restored assets."""
import json
from pathlib import Path

assets = list(Path('.').rglob('obj/project.assets.json'))
if not assets:
    raise SystemExit('No assets files found after restore')
packages = set()
for path in assets:
    with path.open() as stream:
        libraries = json.load(stream)['libraries']
    packages.update(name for name, info in libraries.items() if info.get('type') == 'package')
print(f'resolved packages: {len(packages)}')
