[CmdletBinding()]
param()

$source = Join-Path $PSScriptRoot '..\HR.Helpers\PasswordHasher.cs'
Add-Type -Path $source -ReferencedAssemblies 'System.dll', 'System.Core.dll', 'System.Configuration.dll'

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw $Message
    }
}

try {
    $saltHex = '000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F'
    $saltBytes = New-Object byte[] 32
    for ($index = 0; $index -lt 32; $index++) {
        $saltBytes[$index] = [Convert]::ToByte($saltHex.Substring($index * 2, 2), 16)
    }
    $passwordBytes = [Text.Encoding]::UTF8.GetBytes('Legacy@123')
    $input = New-Object byte[] ($saltBytes.Length + $passwordBytes.Length)
    [Array]::Copy($saltBytes, 0, $input, 0, $saltBytes.Length)
    [Array]::Copy($passwordBytes, 0, $input, $saltBytes.Length, $passwordBytes.Length)
    $sha = [Security.Cryptography.SHA256]::Create()
    $legacyHash = [BitConverter]::ToString($sha.ComputeHash($input)).Replace('-', '')
    $sha.Dispose()

    Assert-True ([HR.Helpers.PasswordHasher]::Verify('Legacy@123', $saltHex, $legacyHash)) 'Legacy hash verification failed.'
    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Wrong@123', $saltHex, $legacyHash)) 'Legacy wrong password passed.'
    Assert-True ([HR.Helpers.PasswordHasher]::RequiresUpgrade($legacyHash)) 'Legacy hash was not marked for upgrade.'

    $testSalt = [HR.Helpers.PasswordHasher]::NewSalt()
    $testHash = [HR.Helpers.PasswordHasher]::Hash('Test@12345', $testSalt, 1000)
    Assert-True ($testHash.StartsWith('PBKDF2-SHA256$1000$32$')) 'New hash format is invalid.'
    Assert-True ([HR.Helpers.PasswordHasher]::Verify('Test@12345', $testSalt, $testHash)) 'PBKDF2 verification failed.'
    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Wrong@12345', $testSalt, $testHash)) 'PBKDF2 wrong password passed.'
    Assert-True ([HR.Helpers.PasswordHasher]::RequiresUpgrade($testHash)) 'Low-iteration hash was not marked for upgrade.'

    $vectorSaltHex = '3031323334353637383961626364656630313233343536373839616263646566'
    $vectorHash = [HR.Helpers.PasswordHasher]::Hash('password', $vectorSaltHex, 1)
    Assert-True ($vectorHash.EndsWith('8B0C2460B2FF29390EC42BF7012D7388E835872F0F41FF9FF9927F49A7220AC4')) 'PBKDF2 iteration-1 vector mismatch.'
    $vectorHash1000 = [HR.Helpers.PasswordHasher]::Hash('password', $vectorSaltHex, 1000)
    Assert-True ($vectorHash1000.EndsWith('EB1B67E0D548892524204B977968821AF6950944A45DB7BBA3AFCB001687F30F')) 'PBKDF2 iteration-1000 vector mismatch.'
    Assert-True ([HR.Helpers.PasswordHasher]::Verify('password', $vectorSaltHex, $vectorHash1000)) 'PBKDF2 vector verification failed.'

    $currentIterations = [HR.Helpers.PasswordHasher]::GetConfiguredIterations()
    $currentHash = [HR.Helpers.PasswordHasher]::Hash('Current@123', $testSalt, $currentIterations)
    Assert-True (-not [HR.Helpers.PasswordHasher]::RequiresUpgrade($currentHash)) 'Current hash was marked for upgrade.'
    Assert-True ([HR.Helpers.PasswordHasher]::Verify('Current@123', $testSalt, $currentHash)) 'Current hash verification failed.'

    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify($null, $testSalt, $testHash)) 'Null password passed.'
    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Test@12345', 'bad', $testHash)) 'Invalid salt passed.'
    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Test@12345', $testSalt, $null)) 'Null hash passed.'
    Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Test@12345', $testSalt, '')) 'Empty hash passed.'

    $corruptHashes = @(
        'ABC',
        'PBKDF2-SHA256$abc$32$00',
        'PBKDF2-SHA256$0$32$00',
        'PBKDF2-SHA256$1000$0$00',
        'PBKDF2-SHA256$1000001$32$00',
        'UNKNOWN$1000$32$00',
        'PBKDF2-SHA256$1000$32$ZZ'
    )
    foreach ($corrupt in $corruptHashes) {
        Assert-True (-not [HR.Helpers.PasswordHasher]::Verify('Test@12345', $testSalt, $corrupt)) "Corrupt hash passed: $corrupt"
    }

    Write-Host 'PasswordHasher tests passed.'
} catch {
    Write-Error $_
    exit 1
}
