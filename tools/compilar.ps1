# Compila o AMS2 Voz Expulsar com o csc do .NET Framework 4 (já vem no Windows).
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$gac = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$fontes = Get-ChildItem "$raiz\src\*.cs" | ForEach-Object { $_.FullName }
$saida = if ($args.Count -gt 0) { $args[0] } else { "$raiz\AMS2VozExpulsar.exe" }
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$saida" `
    "/r:$gac\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll" "/r:$fw\System.Web.Extensions.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll `
    $fontes
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação" }
Write-Host "OK: $saida"
