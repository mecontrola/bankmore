# Script: Update-AllPackages.ps1
# Descrição: Atualiza TODOS os pacotes NuGet de TODOS os projetos de uma solution para a última versão disponível

# Caminho da solution (pode ser relativo ou absoluto)
$solutionPath = "."  # "." = pasta atual, altere se necessário

# Percorre todos os arquivos .csproj na solution
Get-ChildItem -Path $solutionPath -Recurse -Filter *.csproj | ForEach-Object {
    $projPath = $_.FullName
    Write-Host "`n==============================="
    Write-Host "Atualizando pacotes no projeto: $projPath"
    Write-Host "==============================="

    # Lista pacotes desatualizados
    $outdated = dotnet list "$projPath" package --outdated | Select-String ">" 

    foreach ($line in $outdated) {
        # Linha típica do dotnet list package --outdated:
        # PackageName CurrentVersion WantedVersion LatestVersion
        $parts = ($line -split '\s+') | Where-Object { $_ -ne "" }

        if ($parts.Length -ge 4) {
            $packageName = $parts[0]
            $latestVersion = $parts[3]  # Pega a última versão disponível
            Write-Host "Atualizando $packageName para $latestVersion..."
            
            # Executa atualização forçada
            dotnet add "$projPath" package $packageName --version $latestVersion
        }
    }
}
Write-Host "`nTodos os pacotes foram atualizados com sucesso!"
