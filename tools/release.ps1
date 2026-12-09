# SPDX-License-Identifier: GPL-3.0-or-later
<#
.SYNOPSIS
  One command from local change to GitHub: every installed copy then offers the update.

  1. raises VERSION (patch by default, or -Version X.Y.Z)
  2. builds dist\SwarlexBattery.exe + .sha256 here first (a build or a test that fails stops everything)
  3. commits every change on a branch vX.Y.Z, opens a pull request and merges it into main
     (main's history then shows one "Merge pull request #N" per release)
  4. pushes the tag vX.Y.Z on that merge: GitHub Actions (.github/workflows/build.yml) builds it again and
     publishes the release with its own files, so every download comes from GitHub's build of the tag
     (GitHub CLI "gh", signed in)

  Release channel: small fixes go out with -Beta as a pre-release (offered only to copies with
  "Get beta versions" on); a stable release (no -Beta) collects them and reaches everyone.

.EXAMPLE
  .\tools\release.ps1 -Beta -Notes "Fix headset charging detection"    # 1.9.0 -> 1.9.1, pre-release
  .\tools\release.ps1 -Version 1.10.0 -Notes "Logitech support"        # stable
#>
param(
    [string]$Version,
    [Parameter(Mandatory)] [string]$Notes,
    [string]$Repo = 'swarlex/SwarlexBattery',
    [switch]$Beta,             # publish as a pre-release (beta channel only)
    [switch]$ByClaude          # adds the Co-Authored-By trailer to the commit
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
if (-not $gh -and (Test-Path "$env:ProgramFiles\GitHub CLI\gh.exe")) { $gh = "$env:ProgramFiles\GitHub CLI\gh.exe" }
if (-not $gh) { throw 'GitHub CLI (gh) not found. Install it with: winget install GitHub.cli, then: gh auth login' }
& $gh auth status *> $null
if ($LASTEXITCODE -ne 0) { throw 'GitHub CLI is not signed in: gh auth login --web' }

# nothing to publish?
$changes = git status --porcelain
if (-not $changes -and -not $Version) { Write-Host 'No changes; nothing to publish.'; return }

# 1. version
$vf = Join-Path $root 'VERSION'
$cur = [version](Get-Content -LiteralPath $vf -Raw).Trim()
if (-not $Version) { $Version = "$($cur.Major).$($cur.Minor).$($cur.Build + 1)" }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must be X.Y.Z: $Version" }
if ([version]$Version -le $cur) { throw "The new version ($Version) must be greater than the current one ($cur)" }
Set-Content -LiteralPath $vf -Value $Version -Encoding ASCII

# the release text is this version's section of docs/CHANGELOG.md: "## Unreleased" becomes "## X.Y.Z" here, and
# without either nothing goes out (GitHub Actions would stop at the tag, with the code already merged)
$log = Join-Path $root 'docs\CHANGELOG.md'
$text = [IO.File]::ReadAllText($log)
if ($text -notmatch "(?m)^## $([regex]::Escape($Version))\s*$") {
    if ($text -match '(?m)^## Unreleased\s*$') { [IO.File]::WriteAllText($log, ([regex]'(?m)^## Unreleased(?=\s*$)').Replace($text, "## $Version", 1), (New-Object Text.UTF8Encoding $false)) }
    else { Set-Content -LiteralPath $vf -Value "$cur" -Encoding ASCII; throw "docs/CHANGELOG.md has no '## Unreleased' or '## $Version' section: nothing was published" }
}

# 2. build (a failed build stops here: nothing is pushed or published)
try { & (Join-Path $root 'build.ps1') }
catch { Set-Content -LiteralPath $vf -Value "$cur" -Encoding ASCII; [IO.File]::WriteAllText($log, $text, (New-Object Text.UTF8Encoding $false)); throw "Build failed, nothing was published: $_" }

# 3. commit on a release branch, pull request, merge into main
$msg = "v$Version`: $Notes"
if ($ByClaude) { $msg += "`n`nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" }
# git writes harmless notes (e.g. line-ending warnings) to stderr; only exit codes count from here on
$ErrorActionPreference = 'Continue'
$branch = "v$Version"
git checkout -q -B $branch
git add -A
git commit -q -m $msg
if ($LASTEXITCODE -ne 0) { git checkout -q main; throw 'git commit failed' }
git push -q -u origin $branch
if ($LASTEXITCODE -ne 0) { git checkout -q main; throw 'git push failed' }
$kind = if ($Beta) { 'Pre-release' } else { 'Release' }
& $gh pr create --repo $Repo --base main --head $branch --title "$kind v$Version" --body $Notes
if ($LASTEXITCODE -ne 0) { git checkout -q main; throw 'gh pr create failed' }
& $gh pr merge $branch --repo $Repo --merge --delete-branch
if ($LASTEXITCODE -ne 0) { git checkout -q main; throw 'gh pr merge failed (the pull request is open; merge it on GitHub)' }
git checkout -q main
git pull -q --ff-only origin main
git branch -q -D $branch 2>$null

# 4. the tag, on the merge just pulled. GitHub Actions builds it and publishes the release: its text is this
#    version's section of docs/CHANGELOG.md, which must be there (the workflow stops without it). A tag message
#    with "beta" makes it a pre-release.
$tagMsg = if ($Beta) { "SwarlexBattery $Version beta" } else { "SwarlexBattery $Version" }
# on GitHub's main as it is now (the merge), and only when its VERSION is this one
git fetch -q origin main
if ($LASTEXITCODE -ne 0) { throw 'git fetch failed (the code was merged, no release was started)' }
$remoteVersion = (git show origin/main:VERSION | Out-String).Trim()
if ($remoteVersion -ne $Version) { throw "origin/main has VERSION $remoteVersion, not $($Version): no tag was made" }
git tag -a "v$Version" -m $tagMsg origin/main
if ($LASTEXITCODE -ne 0) { throw 'git tag failed (the code was merged, no release was started)' }
git push -q origin "v$Version"
if ($LASTEXITCODE -ne 0) { throw 'git push of the tag failed (the code was merged, no release was started)' }
Write-Host "Tag v$Version pushed: GitHub Actions builds and publishes it in a few minutes."
Write-Host "  https://github.com/$Repo/actions  ->  https://github.com/$Repo/releases/tag/v$Version"
Write-Host 'Installed copies see the update within 6 hours (or right away with right-click > Check for updates).'
