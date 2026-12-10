# Required status checks of main

The contexts are the job names as they appear on a green run, matrix legs included: `channels`, `lint`, `style`, `build (10.0.x)`, `build (11.0.x)`, `pack (10.0.x)`, `pack (11.0.x)`, `test (10.0.x)`, `test (11.0.x)`, `demo-jit (10.0.x)`, `demo-jit (11.0.x)`, `demo-aot (10.0.x)`, `demo-aot (11.0.x)`.

The legs come from the `channels` job (`scripts/channels.sh`): the 10 LTS floor and the latest released channel of the dotnet releases index. When a new major SDK is released the matrix picks it up with no edit, and the contexts of the new leg names are added with the command below (the retired ones are removed with the DELETE form of the same endpoint).

`channels` is required too: a failed probe skips every job after it, and a skipped required check does not block a merge. `demo-aot-extra` (the plain PublishAot variant without the size preference, and the arm64 hosted runner) is non-gating and is not listed.

A new job is added to the list once, after its first green run, by the repository owner (or an agent holding the owner's rights) with one command. It is not part of CI and needs no admin token there.

Read the list first:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks
```

Add the contexts (the endpoint appends and keeps every other check and field):

```
gh api -X POST repos/neemle/linq.lite/branches/main/protection/required_status_checks/contexts --input - <<< '["channels","demo-aot (10.0.x)","demo-aot (11.0.x)"]'
```

Remove a retired context (the DELETE form of the same endpoint, same input form):

```
gh api -X DELETE repos/neemle/linq.lite/branches/main/protection/required_status_checks/contexts --input - <<< '["demo-aot (11.0.x)"]'
```

When the latest channel moves, add the contexts of the new leg names first and remove the old ones only after the first green main run on the new legs, because a required leg that never reports blocks every merge.

Read it back and confirm every context above is listed:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks --jq .contexts
```

# The demo

`scripts/demo-jit.sh` builds `samples/Demo` from the packed `Neemle.LinqLite` (restored from the `artifacts` folder, the local feed) twice, with `-p:LinqLiteEnabled=false` and with the generator on, runs both in JIT and compares each output with `samples/Demo/expected.txt`. Locally: `dotnet pack src/Package -c Release -o artifacts`, then `scripts/demo-jit.sh`.

`scripts/demo-aot.sh` takes the channel, the mode (off, on or both), an image name and run arguments. It publishes the same demo with NativeAOT, size-optimised and fully static (musl, `StaticExecutable`, `InvariantGlobalization`) through `docker/demo-aot.Dockerfile`, copies the one binary into a `FROM scratch` image, checks that the image holds one file and that the binary is static, runs it and compares the output with `expected.txt`. The channel picks the SDK image by tag. `OPTIMIZATION` (empty for the plain variant) and `MSBUILD_EXTRA` are environment inputs; run arguments go to the binary and skip the comparison. It needs docker on an x64 or arm64 Linux host: the NativeAOT musl build is not done on an Apple-silicon laptop, CI runs it.
