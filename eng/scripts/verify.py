#!/usr/bin/env python3
"""P0 fixture checks; no test framework or network dependencies."""
import json, os, pathlib, subprocess, sys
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
    assert len(report['queries']) >= 4 and all(q['status'] == 'Compiled' for q in report['queries']), report
    assert (p/'Program.rewritten.cs').is_file()
    assert (p/'GeneratedQueries.rewritten.cs').is_file()
    pdb = run('dotnet',str(host),'pdb',str(p/'Fixture.pdb'))
    assert 'Program.cs:' in pdb and ('GeneratedQueries.g.cs:' in pdb or 'GeneratedQueries.cs:' in pdb), pdb
old = (soft/'report.json').read_bytes()
build('Soft')
assert old == (soft/'report.json').read_bytes(), 'report is not deterministic'
soft_bad = build('Soft','unsupported')
strict_bad = build('Strict','unsupported')
assert 'unknown provider' in run('dotnet',str(soft_bad/'Fixture.dll'))
assert 'Fallback' in (soft_bad/'report.json').read_text()
if (strict_bad/'report.json').exists():
    assert 'Error' in (strict_bad/'report.json').read_text()
assert not (strict_bad/'Fixture.dll').exists()
print('PASS: differential results, null, allocation, second source, PDB documents, report determinism, provider modes, fail-closed Strict and stale output')
print('baseline', outputs[0][-1], 'optimized', outputs[1][-1])

# Differential corpus: the original program itself is the semantic oracle.
def corpus_build(name, mode, scenario, expect_success=True):
    directory = root/'tests/CompilerIntegration'/name
    out = artifacts/(name.replace('/', '-')+'-'+mode)
    result = subprocess.run(('dotnet', str(host), mode, str(directory), str(out), scenario),
                            cwd=root, text=True, capture_output=True)
    if (result.returncode == 0) != expect_success:
        raise AssertionError((name, mode, result.returncode, result.stdout, result.stderr))
    if expect_success:
        for filename in ('Fixture.dll', 'Fixture.pdb', 'Fixture.runtimeconfig.json', 'report.json'):
            assert (out/filename).is_file(), (name, mode, filename)
    else:
        assert not any(out.iterdir()), (name, mode, 'Strict left output', list(out.iterdir()))
    return out

def corpus_output(directory):
    return run('dotnet', str(directory/'Fixture.dll')).splitlines()

def separate_allocation(lines):
    allocations = [int(line.partition(':')[2]) for line in lines if line.startswith('allocation:')]
    return [line for line in lines if not line.startswith('allocation:')], allocations

corpus = [corpus_build('Corpus', mode, 'supported') for mode in ('Baseline', 'Soft')]
queries = json.loads((corpus[1]/'report.json').read_text())['queries']
corpus_dir = root/'tests/CompilerIntegration/Corpus'
entries = []
for query in queries:
    location = query['location']
    filename, line = location.rsplit(':', 1)
    source = corpus_dir/filename
    assert source.is_file(), ('unexpected query location', location)
    shape = source.read_text().splitlines()[int(line)-1].strip()
    entries.append(location + ' ' + query['status'] + ' ' + shape)
compiled = sum(q['status'] == 'Compiled' for q in queries)
fallback = sum(q['status'] == 'Fallback' for q in queries)
print('COVERAGE: compiled=%d fallback=%d of %d' % (compiled, fallback, len(queries)), flush=True)
assert compiled + fallback == len(queries) and len(queries) >= 80, queries
corpus_results = [separate_allocation(corpus_output(p)) for p in corpus]
assert corpus_results[0][0] == corpus_results[1][0], (corpus_results[0][0], corpus_results[1][0])
assert all(len(result[1]) == 1 for result in corpus_results), corpus_results
baseline_allocation, soft_allocation = (result[1][0] for result in corpus_results)
print('corpus allocation: baseline', baseline_allocation, 'soft', soft_allocation)
assert soft_allocation <= baseline_allocation, (baseline_allocation, soft_allocation)

status_file = corpus_dir/'expected-status.txt'
actual_status = '\n'.join(entries) + '\n'
if os.environ.get('CORPUS_UPDATE_STATUS') == '1':
    status_file.write_text(actual_status)
    print('STATUS TABLE BEGIN\n' + actual_status + 'STATUS TABLE END', flush=True)
else:
    expected_status = status_file.read_text().splitlines()
    actual_lines = actual_status.splitlines()
    for index in range(max(len(expected_status), len(actual_lines))):
        expected = expected_status[index] if index < len(expected_status) else '<missing>'
        actual = actual_lines[index] if index < len(actual_lines) else '<missing>'
        assert expected == actual, ('corpus status changed at entry %d: expected %s; actual %s; engine owner: review and update expected-status.txt' % (index + 1, expected, actual))

strict_queries = [q for q in queries if q['location'].startswith('strict-set/')]
assert strict_queries, 'strict-set must contain reported query sites'
assert all(q['status'] == 'Compiled' for q in strict_queries), strict_queries
strict = corpus_build('Corpus/strict-set', 'Strict', 'supported')
strict_baseline = corpus_build('Corpus/strict-set', 'Baseline', 'supported')
strict_results = [separate_allocation(corpus_output(p)) for p in (strict_baseline, strict)]
assert strict_results[0][0] == strict_results[1][0], strict_results
assert len(strict_results[0][1]) == len(strict_results[1][1]) == 1, strict_results
assert strict_results[1][1][0] <= strict_results[0][1][0], strict_results

bad_baseline = corpus_build('CorpusUnsupported', 'Baseline', 'unsupported')
bad_soft = corpus_build('CorpusUnsupported', 'Soft', 'unsupported')
corpus_build('CorpusUnsupported', 'Strict', 'unsupported', expect_success=False)
expected, actual = corpus_output(bad_baseline), corpus_output(bad_soft)
assert expected == actual, (expected, actual)
report = json.loads((bad_soft/'report.json').read_text())
assert any(query['status'] == 'Fallback' for query in report['queries']), report
assert any(query['status'] == 'Compiled' for query in report['queries']), report
print('PASS: corpus differential output, status table, Strict set and rejection, allocation')
