[CmdletBinding()]
param()

$root = Join-Path $PSScriptRoot '..'
$files = Get-ChildItem -Path $root -Recurse -Include *.cs | Where-Object { $_.FullName -notmatch '[\\/]\.git[\\/]' }
$violations = $files | Select-String -Pattern 'Admin@123|DefaultAdminPassword|InitializeFirstAdmin'
if ($violations) {
    $violations | ForEach-Object { Write-Error "$($_.Path):$($_.LineNumber): $($_.Line)" }
    exit 1
}

function Assert-Contains {
    param([string]$Path, [string]$Text, [string]$Label)
    $content = [System.IO.File]::ReadAllText($Path)
    if (-not $content.Contains($Text)) {
        throw "$Label is missing: $Text"
    }
}

$userBllPath = Join-Path $root 'HR.BLL\Permissions\UserBLL.cs'
if (-not (Test-Path $userBllPath)) {
    $userBllPath = Join-Path $root 'HR.BLL\UserBLL.cs'
}
Assert-Contains $userBllPath 'CreateFirstAdmin' 'UserBLL'
Assert-Contains $userBllPath 'IsFirstRunRequired' 'UserBLL'
Assert-Contains (Join-Path $root 'HR.UI\Program.cs') 'FrmFirstRunSetup' 'Program'
Assert-Contains (Join-Path $root 'HR.UI\Program.cs') 'IsFirstRunRequired' 'Program'
Assert-Contains (Join-Path $root 'HR.UI\UI\FrmFirstRunSetup.cs') 'CreateFirstAdmin' 'FrmFirstRunSetup'
Assert-Contains (Join-Path $root 'HR.UI\UI\FrmFirstRunSetup.cs') 'PasswordChar' 'FrmFirstRunSetup'
Assert-Contains (Join-Path $root 'HR.UI\UI\FrmFirstRunSetup.cs') 'DialogResult.OK' 'FrmFirstRunSetup'

Write-Host 'First-run setup static checks passed.'
