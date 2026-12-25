[CmdletBinding()]
param(
    [int[]]$IterationCounts = @(50000, 100000, 120000, 200000),
    [int]$Runs = 3
)

$source = Join-Path $PSScriptRoot '..\HR.Helpers\PasswordHasher.cs'
Add-Type -Path $source -ReferencedAssemblies 'System.dll', 'System.Core.dll', 'System.Configuration.dll'
$salt = [HR.Helpers.PasswordHasher]::NewSalt()
$password = 'Benchmark@123'
$null = [HR.Helpers.PasswordHasher]::Hash($password, $salt, 1000)

foreach ($count in $IterationCounts) {
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    for ($run = 0; $run -lt $Runs; $run++) {
        $null = [HR.Helpers.PasswordHasher]::Hash($password, $salt, $count)
    }
    $stopwatch.Stop()
    $average = $stopwatch.Elapsed.TotalMilliseconds / $Runs
    Write-Host "Iterations=$count Runs=$Runs AverageMs=$average"
}
