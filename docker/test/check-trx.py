#!/usr/bin/env python3
"""Require valid TRX counters proving at least one test executed."""
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

try:
    files = list(Path(sys.argv[1]).glob('*.trx'))
    if not files:
        raise ValueError('no TRX results')
    executed = failed = 0
    for path in files:
        root = ET.parse(path).getroot()
        counters = root.find('.//{*}ResultSummary/{*}Counters')
        if counters is None:
            raise ValueError('missing counters')
        count, failures = int(counters.attrib['executed']), int(counters.attrib['failed'])
        if count < 0 or failures < 0 or failures > count:
            raise ValueError('invalid counters')
        executed += count
        failed += failures
    if not executed or failed:
        raise ValueError(f'executed={executed}, failed={failed}')
except (OSError, ET.ParseError, ValueError, KeyError, IndexError) as error:
    print(f'NO-TESTS-EXECUTED or invalid/failing TRX: {error}', file=sys.stderr)
    sys.exit(1)
print(f'Executed {executed} tests; failed {failed}.')
