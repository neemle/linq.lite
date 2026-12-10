# Required status checks of main

The contexts are the job names as they appear on a green run, matrix legs included: `lint`, `style`, `build (10.0.x)`, `build (11.0.x)`, `pack (10.0.x)`, `pack (11.0.x)`, `test (10.0.x)`, `test (11.0.x)`, `demo-jit (10.0.x)`, `demo-jit (11.0.x)`.

A new job is added to the list once, after its first green run, by the repository owner (or an agent holding the owner's rights) with one command. It is not part of CI and needs no admin token there.

Read the list first:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks
```

Add the contexts (the endpoint appends and keeps every other check and field):

```
gh api -X POST repos/neemle/linq.lite/branches/main/protection/required_status_checks/contexts --input - <<< '["demo-jit (10.0.x)","demo-jit (11.0.x)"]'
```

Read it back and confirm every context above is listed:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks --jq .contexts
```

# The demo

`scripts/demo-jit.sh` builds `samples/Demo` from the packed `Neemle.LinqLite` (restored from the `artifacts` folder, the local feed) twice, with `-p:LinqLiteEnabled=false` and with the generator on, runs both in JIT and compares each output with `samples/Demo/expected.txt`. Locally: `dotnet pack src/Package -c Release -o artifacts`, then `scripts/demo-jit.sh`.
