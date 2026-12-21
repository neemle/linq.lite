# Pins: what the build restores and pulls, and how a pin moves

The versions the repository builds with are committed, and the build fails when one of them moves without a commit. This
page names each pin, the command that moves it and the inputs that cannot be pinned, with the reason and the place where
the evidence of a run is found. It quotes no digest, version or count: the pins live in the files below, and tests never
assert them.

## NuGet packages: lock files

`Directory.Build.props` turns `RestorePackagesWithLockFile` and `RestoreLockedMode` on for every project unless a caller
sets them, so every restore (local, pre-commit hook, CI, container) is locked: it fails with `NU1004` naming the project
when a package version moved without the lock file, and `NU1403` when a package content hash differs from the lock.
`Directory.Build.targets` names the lock file per target framework, `packages.<TFM>.lock.json` next to the project,
because a lock is keyed by target framework and one tree serves two SDK majors: the projects whose framework follows the
SDK (`tests/Integration`, `tests/Allocation`, `tests/Oracle/Gen`, `tools/Neemle.LinqLite.Tools`) have a file for each
channel, the projects with a fixed framework (`src/*`) one file. It also fails a locked restore whose lock file is
missing and names the file, because NuGet would otherwise write the missing file and pass.

Lock files are generated and never edited by hand. After a package version, a package reference or a project reference
changed, regenerate them once per channel SDK, the local SDK for its channel and the pinned image of the other channel
with the checkout mounted:

```
dotnet restore LinqLite.slnx --force-evaluate -p:RestoreLockedMode=false
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp -e NUGET_PACKAGES=/tmp/nuget -v "$PWD":/src -w /src \
  <image reference of the stage in docker/demo-aot.Dockerfile> \
  dotnet restore LinqLite.slnx --force-evaluate -p:RestoreLockedMode=false
```

Commit the changed lock files with the change that caused them. A change of a package version and a change of an image
are separate commits. A branch that has not merged main when a package version moves in main fails its next restore on
the lock file, which is the intended signal: merge main, then regenerate.

A lock that is stale is found by every restore, not by the weekly check.

## Container image

`docker/demo-aot.Dockerfile` has one literal `FROM` line per channel, `sdk-<channel>`, on the `-aot` SDK image of the
Alpine release in use, with the exact tag and the manifest-list digest side by side. The digest decides what is built;
the tag is there to read. A moved tag changes nothing until a refresh commit moves the line. The stages
`sdk-<channel>.x` are aliases for the names the CI matrix passes, and `toolchain` adds the Alpine packages the `-aot`
variant lacks. The build copies `global.json`, so a container cannot accept an SDK below the committed floor.

A channel that the releases index offers (the channels `scripts/channels.sh` puts in the matrix) needs its stage, its
aliases and its lock files in one change; until then the check is red and the legs of that channel fail on the missing
stage.

The probe step of `demo-aot` and `demo-aot-extra` builds the `toolchain` stage with plain progress before the script
does, so the job log shows the pinned `FROM` line and the Alpine package versions that were installed.

## The pins command

`dotnet run --project tools/Neemle.LinqLite.Tools -c Release -- pins <check|refresh>` reads the registry anonymously and
needs no credentials.

- `refresh` resolves the floating tag of each stage (channel, Alpine and variant, without the patch), finds among the
  newest exact tags the one with the same digest and rewrites the stage line with that tag and digest, printing the old
  and the new line. It never changes the Alpine release, the variant or the channel by itself: when the floating tag has
  moved to another Alpine release it says so and leaves the line alone, because that is a change of identity the owner
  decides.
- `check` changes nothing. It exits 1 when a stage has no digest, when the tag of a stage has another digest than the
  line, when the floating tag has moved past the stage, when the committed `global.json` floor is above the SDK of a
  stage, or when the CI matrix has a channel without a stage. It exits 2 when the registry or the releases index cannot
  be read or a file cannot be parsed: an unreachable registry is never a green check.

A refresh is an ordinary change: a branch, `pins refresh`, the diff of the Dockerfile, full CI on both channels, review
and merge. A refresh inside the same lineage (same image name, variant, channel and Alpine release) needs no separate
sign-off. If the floor in `global.json` is raised above the SDK of an image, the floor and the image move in one change.

## The weekly check

`.github/workflows/pins.yml` runs `pins check` every week and on demand. It is a workflow of its own: it is not a job of
`ci.yml`, not a required context and not part of the job order of CI. A red run means a pin is stale or missing. It
reads the registry and the releases index only; it does not cover the `valgrind` version (which comes from the apt
archive of the runner image), the runner label, the Alpine packages or a stale lock file. A red run is read in the
Actions tab by whoever owns the weekly check (the orchestrator): GitHub mails a failed scheduled run only to the person
who last edited the cron line, and it switches scheduled workflows off after 60 days without repository activity, so a
quiet repository may find the workflow switched off and must re-enable it in the Actions tab.

## Other pins

- `valgrind` carries an exact version in the install command of the `instr-leg` job. If the archive of the runner image
  supersedes that version the install fails with an apt error and the version is moved in the same change as the next
  refresh.
- The runner label is `ubuntu-26.04`, which is what `ubuntu-latest` meant when it was pinned; the label is moved by hand
  when the runner series moves. The arm64 variant keeps its exact label.
- The actions are pinned by commit SHA in `ci.yml`, `pins.yml` and `codeql.yml`.

## Recorded exceptions (rule 804.1)

Each names what cannot be pinned, why, and where the evidence of a run is found.

- E1, the consumer projects `samples/Demo` and `tests/Oracle/Run`: no lock file (`RestorePackagesWithLockFile` is false
  in the project). Their only package is `Neemle.LinqLite`, packed in the same run, and two packs of the same sources
  differ in content hash, so a committed hash would fail on the next pack. The NativeAOT runtime, host and `nativeaot`
  packs are `PackageDownload` items, which no lock holds; their versions follow the SDK, and in the container the SDK is
  fixed by the image digest. Evidence: the `info` line of the AOT build names the SDK version.
- E2, the Alpine packages `zlib-static`, `openssl-libs-static` and `openssl-dev`: no exact version. Alpine keeps one
  revision of a package per release, so an exact pin stops installing the day a fix is published and blocks every pull
  request until a refresh. The Alpine release is fixed by the image digest. Evidence: the probe step log lists the
  installed versions.
- E3, the version of the hosted runner image: it cannot be chosen. Evidence: the `Image` and `Version` lines of the
  setup step of every job log.
- E4, the SDK that `setup-dotnet` installs on the runners and the `global.json` that `scripts/use-sdk.sh` rewrites per
  channel: unchanged until the scripts move to the C# tools project. The lock files do not depend on the SDK patch of
  the runner. The floor in `global.json` with `rollForward` `latestMajor` and `allowPrerelease` still admits a newer SDK
  major; that stays until the same move.
