<#
.SYNOPSIS
    Assistente de Instalação e Preparação do WMS para Windows.
.DESCRIPTION
    Automatiza a instalação local do WMS, cria atalho no Ambiente de Trabalho,
    verifica a compatibilidade RDP do Windows (apenas leitura) e oferece a opção
    de preparar automaticamente um ambiente de máquina virtual (VirtualBox ou Hyper-V)
    para testar ligações RDP.
#>

$ErrorActionPreference = "Stop"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   WMS — Assistente de Instalação Windows    " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host ""

$installDir = Join-Path $env:LOCALAPPDATA "WMS\App"
New-Item -ItemType Directory -Path $installDir -Force | Out-Null

# 1. Instalar executável se estiver na mesma pasta do script
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$localExe = Join-Path $scriptDir "WMS.Desktop.exe"
$parentExe = Join-Path (Split-Path -Parent $scriptDir) "WMS.Desktop.exe"

$sourceExe = $null
if (Test-Path $localExe) { $sourceExe = $localExe }
elseif (Test-Path $parentExe) { $sourceExe = $parentExe }

if ($sourceExe) {
    Write-Host "[1/4] A instalar WMS.Desktop.exe em $installDir..." -ForegroundColor Yellow
    Copy-Item -Path $sourceExe -Destination (Join-Path $installDir "WMS.Desktop.exe") -Force

    # Criar atalho no Ambiente de Trabalho
    $desktopPath = [Environment]::GetFolderPath("Desktop")
    $shortcutPath = Join-Path $desktopPath "WMS.lnk"
    $wsh = New-Object -ComObject WScript.Shell
    $shortcut = $wsh.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = Join-Path $installDir "WMS.Desktop.exe"
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = "WMS — Gestor de Ligações RDP"
    $shortcut.Save()
    Write-Host "      Atalho criado no Ambiente de Trabalho: $shortcutPath" -ForegroundColor Green
} else {
    Write-Host "[1/4] Modo código-fonte detetado (WMS.Desktop.exe não encontrado junto ao script)." -ForegroundColor Gray
}

# 2. Verificação passiva de compatibilidade RDP do Windows
Write-Host ""
Write-Host "[2/4] A verificar compatibilidade RDP do Windows..." -ForegroundColor Yellow
$edition = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion").EditionID
$mstscExists = Test-Path (Join-Path $env:SystemRoot "System32\mstsc.exe")
Write-Host "      Edição Windows: $edition" -ForegroundColor White
Write-Host "      Cliente oficial mstsc.exe disponível: $mstscExists" -ForegroundColor White

if ($edition -match "Core|Home") {
    Write-Host "      Aviso: Windows Home suporta ligar-se a outros PCs (cliente RDP), mas não receber ligações (servidor)." -ForegroundColor DarkYellow
}

# 3. Preparação opcional de ambiente virtual para testes RDP
Write-Host ""
Write-Host "[3/4] Ambiente Virtual de Testes (Opcional)" -ForegroundColor Yellow
$setupVm = Read-Host "Deseja instalar o VirtualBox automaticamente (via winget) para criar uma máquina virtual de teste? (S/N)"

if ($setupVm -match "^[sSyY]$") {
    if (Get-Command winget -ErrorAction SilentlyContinue) {
        Write-Host "      A instalar Oracle VirtualBox via winget..." -ForegroundColor Cyan
        winget install --id Oracle.VirtualBox --accept-package-agreements --accept-source-agreements
        Write-Host "      VirtualBox instalado! Consulte GUIA_DE_UTILIZACAO.md para criar uma VM Ubuntu com xrdp." -ForegroundColor Green
    } else {
        Write-Host "      winget não encontrado. Transfira o VirtualBox em: https://www.virtualbox.org/" -ForegroundColor DarkYellow
    }
} else {
    Write-Host "      Passo de máquina virtual ignorado." -ForegroundColor Gray
}

# 4. Conclusão
Write-Host ""
Write-Host "[4/4] Instalação concluída com sucesso!" -ForegroundColor Green
if (Test-Path (Join-Path $installDir "WMS.Desktop.exe")) {
    $launch = Read-Host "Deseja abrir o WMS agora? (S/N)"
    if ($launch -match "^[sSyY]$") {
        Start-Process (Join-Path $installDir "WMS.Desktop.exe")
    }
}
