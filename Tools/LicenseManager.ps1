# ModernTime 2.0 - Licence Manager (developer tool)
# ============================================================
# Issues RSA-2048/SHA-256-signed licence files for the licensing
# system built into ModernTime (HR.BLL/LicenseBLL + LicenseKeys).
# The PRIVATE key must never leave the developer's machine and must
# never be committed to the public repository.
#
# Usage examples (run in PowerShell 5.1+):
#   .\LicenseManager.ps1 generate-keys -OutDir .
#   .\LicenseManager.ps1 new-license -PrivateKeyFile .\license-private.xml `
#       -Licensee "شركة النور" -ExpiresAt 2027-12-31 `
#       -MachineCode "ABCD-1234-ABCD-1234" -OutFile .\license.key
#   .\LicenseManager.ps1 machine-code
#   .\LicenseManager.ps1 make-sample -PrivateKeyFile .\license-private.xml
#
# See Docs/LICENSING.md for the full workflow.

param(
    [Parameter(Position = 0, Mandatory = $true)]
    [ValidateSet("generate-keys", "new-license", "machine-code", "make-sample")]
    [string]$Command,
    [string]$OutDir = ".",
    [string]$PrivateKeyFile = ".\license-private.xml",
    [string]$OutFile = ".\license.key",
    [string]$Licensee = "",
    [string]$LicenseId = "",
    [string]$IssuedAt = "",
    [string]$ExpiresAt = "",
    [string]$MachineCode = "",
    [string]$Notes = ""
)

$ErrorActionPreference = "Stop"
$PayloadHeader = "ModernTime-License-V1"

function Write-Utf8NoBom([string]$Path, [string]$Text) {
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $Text, $utf8)
}

function Get-MachineCode {
    $guid = [Microsoft.Win32.Registry]::GetValue(
        "HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", $null)
    if ($null -eq $guid) { $guid = "" }
    $raw = "$guid|$env:COMPUTERNAME"
    $sha = New-Object System.Security.Cryptography.SHA256Managed
    try {
        $hash = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($raw))
    } finally {
        $sha.Dispose()
    }
    $parts = @()
    for ($i = 0; $i -lt 8; $i += 2) {
        $parts += ("{0:X2}{1:X2}" -f $hash[$i], $hash[$i + 1])
    }
    return ($parts -join "-")
}

function New-PayloadText {
    if ([string]::IsNullOrWhiteSpace($Licensee)) {
        throw "-Licensee is required (the client company name)."
    }
    if ([string]::IsNullOrEmpty($LicenseId)) {
        $LicenseId = "MT-" + (Get-Date -Format "yyyyMMdd-HHmm")
    }
    if ([string]::IsNullOrEmpty($IssuedAt)) {
        $IssuedAt = (Get-Date).ToString("yyyy-MM-dd")
    }
    $lines = @(
        $PayloadHeader,
        "LicenseId: $LicenseId",
        "Licensee: $Licensee",
        "IssuedAt: $IssuedAt",
        "ExpiresAt: $ExpiresAt",
        "MachineCode: $MachineCode",
        "Notes: $Notes"
    )
    return ($lines -join "`r`n")
}

function Sign-Payload([string]$PrivateKeyPath, [string]$PayloadText) {
    $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
    try {
        $rsa.FromXmlString([System.IO.File]::ReadAllText($PrivateKeyPath))
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($PayloadText)
        $sha = New-Object System.Security.Cryptography.SHA256CryptoServiceProvider
        try {
            return $rsa.SignData($bytes, $sha)
        } finally {
            $sha.Dispose()
        }
    } finally {
        $rsa.Dispose()
    }
}

switch ($Command) {

    "generate-keys" {
        $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider 2048
        try {
            $privPath = Join-Path $OutDir "license-private.xml"
            $pubPath  = Join-Path $OutDir "license-public.xml"
            Write-Utf8NoBom $privPath ($rsa.ToXmlString($true))
            Write-Utf8NoBom $pubPath  ($rsa.ToXmlString($false))
            Write-Host ""
            Write-Host "PRIVATE key written to: $privPath  (KEEP SECRET - never commit, never share)"
            Write-Host "PUBLIC  key written to: $pubPath"
            Write-Host ""
            Write-Host "To rotate the app key, paste these two values into HR.BLL/LicenseKeys.cs:"
            $pubXml = $rsa.ToXmlString($false)
            $modulus = $pubXml -replace ".*<Modulus>", "" -replace "</Modulus>.*", ""
            $exponent = $pubXml -replace ".*<Exponent>", "" -replace "</Exponent>.*", ""
            Write-Host ""
            Write-Host "ModulusBase64 = `"$modulus`""
            Write-Host "ExponentBase64 = `"$exponent`""
            Write-Host ""
            Write-Host "Then run: .\LicenseManager.ps1 make-sample -PrivateKeyFile `"$privPath`""
            Write-Host "and paste the printed constants over SamplePayloadBase64/SampleSignatureBase64"
            Write-Host "in HR.Tests/LicenseTests.cs so LC1 keeps pinning the real key pair."
        } finally {
            $rsa.Dispose()
        }
    }

    "new-license" {
        if (-not (Test-Path $PrivateKeyFile)) {
            throw "Private key not found: $PrivateKeyFile"
        }
        if ($ExpiresAt -and $ExpiresAt -notmatch "^\d{4}-\d{2}-\d{2}$") {
            throw "ExpiresAt must be yyyy-MM-dd (or empty for unlimited)."
        }
        if ($MachineCode -and $MachineCode -notmatch "^[0-9A-Fa-f]{4}(-[0-9A-Fa-f]{4}){3}$") {
            throw "MachineCode must look like XXXX-XXXX-XXXX-XXXX (see 'machine-code')."
        }
        $payload = New-PayloadText
        $signature = Sign-Payload $PrivateKeyFile $payload
        $payloadB64 = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($payload))
        $signatureB64 = [Convert]::ToBase64String($signature)
        $fileText = @(
            "-----BEGIN MODERNTIME LICENSE-----",
            $payloadB64,
            "-----BEGIN SIGNATURE-----",
            $signatureB64,
            "-----END MODERNTIME LICENSE-----",
            ""
        ) -join "`r`n"
        Write-Utf8NoBom $OutFile $fileText
        Write-Host ""
        Write-Host "Licence written to: $OutFile"
        Write-Host "  Licensee:    $Licensee"
        Write-Host "  ExpiresAt:   $(if ($ExpiresAt) { $ExpiresAt } else { 'unlimited' })"
        Write-Host "  MachineCode: $(if ($MachineCode) { $MachineCode } else { 'any machine' })"
        Write-Host ""
        Write-Host "Delivery: copy the file next to ModernTime.exe as license.key, or hand it"
        Write-Host "to the client for import through System > Licence & Activation."
    }

    "machine-code" {
        Write-Host ""
        Write-Host "Machine code for THIS machine: $(Get-MachineCode)"
        Write-Host "Bind a licence to it with: -MachineCode <code>   (omit for any machine)"
    }

    "make-sample" {
        if (-not (Test-Path $PrivateKeyFile)) {
            throw "Private key not found: $PrivateKeyFile"
        }
        $payload = New-PayloadText
        $signature = Sign-Payload $PrivateKeyFile $payload
        $payloadB64 = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($payload))
        $signatureB64 = [Convert]::ToBase64String($signature)
        Write-Host ""
        Write-Host "Paste over SamplePayloadBase64 / SampleSignatureBase64 in HR.Tests/LicenseTests.cs:"
        Write-Host ""
        Write-Host "        private const string SamplePayloadBase64 ="
        Write-Host "            `"$payloadB64`";"
        Write-Host ""
        Write-Host "        private const string SampleSignatureBase64 ="
        Write-Host "            `"$signatureB64`";"
        Write-Host ""
        Write-Host "(Update the LC1 assertions to match this payload's fields.)"
    }
}
