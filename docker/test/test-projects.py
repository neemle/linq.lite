#!/usr/bin/env python3
"""Fail rather than report success when no test project is declared."""
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

for project in Path('.').rglob('*.csproj'):
    tree = ET.parse(project)
    if any((element.tag.split('}')[-1] == 'IsTestProject' and
            (element.text or '').strip().lower() == 'true') or
           (element.tag.split('}')[-1] == 'PackageReference' and
            element.get('Include', '').lower() == 'microsoft.net.test.sdk')
           for element in tree.iter()):
        sys.exit(0)
print('NO-TESTS-FOUND: no test project is declared', file=sys.stderr)
sys.exit(1)
