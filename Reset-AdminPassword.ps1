$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "Réinitialisation locale du compte Administrateur de campusconnect.db."
Write-Host "L'application doit être arrêtée. À la saisie masquée, les caractères ne s'affichent pas : tape le mot de passe puis appuie sur Entrée."
Write-Host "Le script sélectionne automatiquement l'unique compte Administrateur de cette base."

Write-Host "Le nouveau mot de passe doit contenir au moins 10 caractères, une majuscule, une minuscule, un chiffre et un symbole."
$password = Read-Host "Nouveau mot de passe (saisie masquée)" -AsSecureString
$confirmation = Read-Host "Confirmer le nouveau mot de passe" -AsSecureString
$passwordPointer = [IntPtr]::Zero
$confirmationPointer = [IntPtr]::Zero

try {
    $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
    $confirmationPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($confirmation)
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
    $plainConfirmation = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($confirmationPointer)

    if ($plainPassword -cne $plainConfirmation) {
        throw "Les mots de passe ne correspondent pas."
    }

    $env:BootstrapAdmin__Password = $plainPassword
    Write-Host "Vérification du compte puis mise à jour du mot de passe..."
    Push-Location $projectRoot
    try {
        & dotnet run --project .\CampusConnect.csproj -- --reset-admin-password
        if ($LASTEXITCODE -ne 0) {
            throw "La réinitialisation a échoué. Vérifiez le message ci-dessus."
        }
    }
    finally {
        Pop-Location
        Remove-Item Env:BootstrapAdmin__Password -ErrorAction SilentlyContinue
    }
}
finally {
    if ($passwordPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
    }
    if ($confirmationPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($confirmationPointer)
    }
    $password.Dispose()
    $confirmation.Dispose()
    $plainPassword = $null
    $plainConfirmation = $null
}
