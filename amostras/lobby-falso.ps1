# Faz o papel do addon voz_expulsar com pilotos inventados: mantém a lista do lobby e responde aos pedidos de expulsão.
# Serve para experimentar o programa sem o servidor do AMS2. No config.ini, use pasta_servidor=<esta pasta>\servidor
#   lobby-falso.ps1               roda até Ctrl+C
#   lobby-falso.ps1 -Segundos 30  para sozinho
param([int]$Segundos = 0, [string]$Pasta = "$PSScriptRoot\servidor\lua_output\voz_expulsar", [string[]]$Protegidos = @('Organizador'))
$u = New-Object Text.UTF8Encoding($false); $fim = (Get-Date).AddSeconds($Segundos); $visto = ''; $grava = Get-Date
$membros = @([IO.File]::ReadAllLines("$Pasta\membros.txt", $u) | Where-Object { $_ -and $_ -ne '#fim' })
"Lobby de exemplo com $($membros.Count) pilotos. Ctrl+C para parar."
while ($Segundos -eq 0 -or (Get-Date) -lt $fim) {
    if (Test-Path "$Pasta\pedido.txt") {
        $id, $ref, $nome = [IO.File]::ReadAllText("$Pasta\pedido.txt", $u).Trim() -split "`t"
        if ($id -and $id -ne $visto) {
            $visto = $id; $achou = $membros | Where-Object { $_.StartsWith("$ref`t$nome`t") }
            if (-not $achou) { $r = 'nao_encontrado' }
            elseif ($Protegidos | Where-Object { $nome -like "*$_*" }) { $r = 'protegido' }
            else { $r = 'ok'; $membros = @($membros | Where-Object { $_ -ne $achou }); $grava = Get-Date }
            [IO.File]::WriteAllText("$Pasta\resposta.txt", "$id`t$r`t$nome`n#fim`n", $u)
            "$(Get-Date -Format HH:mm:ss)  pedido para expulsar ${nome}: $r"
        }
    }
    if ((Get-Date) -ge $grava) { [IO.File]::WriteAllText("$Pasta\membros.txt", (($membros + '#fim') -join "`n") + "`n", $u); $grava = (Get-Date).AddSeconds(10) }
    Start-Sleep -Milliseconds 500
}