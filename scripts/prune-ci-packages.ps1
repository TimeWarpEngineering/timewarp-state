# dev ci publishes parentless commits. Read their committer dates across the
# entire remote namespace without downloading the package blobs on GitHub.
param([Parameter(Mandatory)][string] $CurrentTree)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$cutoff = [DateTimeOffset]::UtcNow.AddDays(-30).ToUnixTimeSeconds()
$origin = git remote get-url origin
$snapshot = [System.IO.Directory]::CreateTempSubdirectory("ci-packages-")
try {
  $workTree = $env:GIT_WORK_TREE
  $env:GIT_WORK_TREE = $null
  git --git-dir=$($snapshot.FullName) init --quiet --bare
  git --git-dir=$($snapshot.FullName) -c "remote.origin.url=$origin" fetch --quiet --no-tags --filter=tree:0 origin '+refs/ci-packages/*:refs/ci-packages/*'
  $refs = git --git-dir=$($snapshot.FullName) for-each-ref '--format=%(refname) %(objectname) %(committerdate:unix)' refs/ci-packages/
}
finally {
  $env:GIT_WORK_TREE = $workTree
  Remove-Item -Recurse -Force $snapshot.FullName
}

$leases = @()
$deletes = @()
foreach ($line in $refs) {
  if ($line -cnotmatch '^refs/ci-packages/[0-9a-f]{40} [0-9a-f]{40} [0-9]+$') { continue }
  $ref, $commit, $timestamp = $line.Split(' ')
  if ($ref -ceq "refs/ci-packages/$CurrentTree" -or [long]$timestamp -ge $cutoff) { continue }

  # A concurrent dev ci may have refreshed the same tree since the fetch.
  $leases += "--force-with-lease=${ref}:$commit"
  $deletes += ":$ref"
}
if ($deletes.Count) {
  git push --quiet @leases origin @deletes
  Write-Host "Pruned $($deletes.Count) CI package refs older than 30 days."
}
