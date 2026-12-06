#!/usr/bin/env python3
"""P0 fixture checks; no test framework or network dependencies."""
import json, pathlib, subprocess, sys
root = pathlib.Path(__file__).resolve().parents[2]
host = root/'src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll'
fixture = root/'tests/CompilerIntegration/Fixture'
artifacts = root/'artifacts'
def run(*args, expected=0):
    p = subprocess.run(args, cwd=root, text=True, capture_output=True)
    if p.returncode != expected:
        raise AssertionError((args, p.returncode, p.stdout, p.stderr))
    return p.stdout

def build(mode, scenario='supported'):
    out = artifacts/(mode+'-'+scenario)
    run('dotnet',str(host),mode,str(fixture),str(out),scenario,expected=1 if mode == 'Strict' and scenario == 'unsupported' else 0)
    return out
baseline, soft, strict = (build(m) for m in ['Baseline','Soft','Strict'])
outputs = [run('dotnet',str(p/'Fixture.dll')).splitlines() for p in (baseline,soft,strict)]
assert outputs[0][:-1] == outputs[1][:-1] == outputs[2][:-1], outputs
assert outputs[1][-1] == outputs[2][-1] == 'allocation:0', outputs
assert 'null:source' in outputs[0]
assert 'typed:True' in outputs[0]
assert (strict/'Fixture.dll').exists()
for p in (soft, strict):
    report = json.loads((p/'report.json').read_text())
    assert len(report['queries']) == 4 and all(q['status'] == 'Compiled' for q in report['queries']), report
    assert 'PocKernel.Execute(numbers)' in (p/'Program.rewritten.cs').read_text()
    assert 'PocKernel.Execute(numbers)' in (p/'GeneratedQueries.rewritten.cs').read_text()
    pdb = run('dotnet',str(host),'pdb',str(p/'Fixture.pdb'))
    assert 'Program.cs:' in pdb and 'GeneratedQueries.g.cs:' in pdb, pdb
old = (soft/'report.json').read_bytes()
build('Soft')
assert old == (soft/'report.json').read_bytes(), 'report is not deterministic'
soft_bad = build('Soft','unsupported')
strict_bad = build('Strict','unsupported')
assert 'unknown provider' in run('dotnet',str(soft_bad/'Fixture.dll'))
assert 'Fallback' in (soft_bad/'report.json').read_text()
assert 'Error' in (strict_bad/'report.json').read_text()
assert not (strict_bad/'Fixture.dll').exists()
print('PASS: differential results, null, allocation, generator, PDB documents, report determinism, provider modes, fail-closed Strict and stale output')
print('baseline', outputs[0][-1], 'optimized', outputs[1][-1])
