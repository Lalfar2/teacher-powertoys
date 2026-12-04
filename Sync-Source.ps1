param([switch]$Once)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

function Sync-Source {
    if ((git branch --show-current) -ne 'main') { return }
    $upstream = git remote get-url origin
    if ($LASTEXITCODE -or $upstream -notmatch '^https://github\.com/Lalfar2/teacher-powertoys(?:\.git)?/?$') { return }
    foreach ($marker in 'MERGE_HEAD','CHERRY_PICK_HEAD','rebase-merge','rebase-apply','index.lock') {
        if (Test-Path (git rev-parse --git-path $marker)) { return }
    }
    $paths = @('src','installer','Build.ps1','Build-Installer.ps1','Sync-Source.ps1','.gitignore','.github/workflows/release.yml','README.md','LICENSE')
    git diff --cached --quiet
    if ($LASTEXITCODE -ne 0) { return }
    $changes = git status --porcelain -- $paths
    if ($LASTEXITCODE) { throw 'Git status failed' }
    if ($changes) {
        git add -A -- $paths
        if ($LASTEXITCODE) { throw 'Git add failed' }
        git commit -m "Обновление программы"
        if ($LASTEXITCODE) { throw 'Git commit failed' }
    }
    if ((git rev-parse HEAD) -ne (git rev-parse --verify --quiet refs/remotes/origin/main)) {
        git push origin main
        if ($LASTEXITCODE) { throw 'Git push failed' }
    }
}

do {
    try { Sync-Source } catch {
        if ($Once) { throw }
        Write-Warning $_
    }
    if (!$Once) { Start-Sleep -Seconds 30 }
} until ($Once)
