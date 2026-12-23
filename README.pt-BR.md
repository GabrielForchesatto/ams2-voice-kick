# AMS2 Expulsar por Voz

[English](README.md) · Parte de [Ideias de AMS2 para a Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza/blob/main/README.pt-BR.md)

Expulsa um piloto do servidor dedicado de Automobilista 2 por comando de voz: a frase escolhida e o nome do piloto.

> **Só funciona com um servidor dedicado hospedado por você** (*Automobilista 2 - Dedicated Server*, na Steam). Não funciona em lobby criado pelo menu do jogo, nem no servidor de outra pessoa: quem expulsa é um addon que roda dentro do servidor.

## O que resolve

Expulsar um piloto durante a corrida exige abrir o menu do lobby. Com este programa, o organizador faz isso por voz, sem soltar o volante.

## Recursos

| Recurso | Descrição |
|---|---|
| **Comando de voz** | Reconhecido no próprio PC, sem internet |
| **Frase configurável** | "Claude, expulsar" é o padrão e pode ser trocada |
| **Só nomes do lobby** | O vocabulário é montado com a lista atual de pilotos, e só a frase completa aciona a expulsão |
| **Como falar cada nick** | O programa separa o nick em palavras, lê os números por extenso e aceita apelidos |
| **Gravação da própria voz** | Para nicks que o modelo de voz não conhece, com três gravações por nome |
| **Nomes protegidos** | Quem está em `protegidos`, no `config.ini`, não pode ser expulso. A lista vem vazia |
| **Addon Lua** | Recebe o pedido por um arquivo de texto, confere número e nome, expulsa e responde |

No autoteste, com voz sintética e 32 nicks inventados, ele decidiu certo em 49 de 51 frases, com e sem ruído de fundo, e nunca expulsou a pessoa errada. Os dois erros foram com o mesmo nick, "trovik", que o modelo de voz não conhece.

## Escolha a sua frase

A frase é uma **palavra que chama o programa** mais um **verbo**, seguidos do nome do piloto. As duas partes ficam no `config.ini`, e cada uma aceita várias opções separadas por vírgula:

```ini
ativacao=direção
verbos=remover, tirar
```

Assim, a frase passa a ser "Direção, remover Lobo Azul". O autoteste com essa frase deu o mesmo resultado: 49 de 51.

- Cada parte é uma palavra só, e ela precisa existir no modelo de voz em português. Palavra que ele não conhece é ignorada, e a janela mostra um aviso.
- Escolha palavras que ninguém fala o tempo todo na conversa da corrida.
- Depois de mudar o arquivo, clique em **Recarregar configuração** na janela.

## Nem todo nick funciona de cara

Nomes feitos de palavras comuns ("Lobo Azul", "Carla Nogueira") funcionam desde o começo. Palavras inventadas, números, símbolos e nomes estrangeiros podem não funcionar. Num lobby real, 6 dos 15 nicks não eram reconhecidos sem ajuste.

A lista de pilotos mostra isso antes da corrida: a coluna **Como falar** traz o que dizer para cada um, e os que precisam de ajuda aparecem em amarelo. Há dois jeitos de resolver:

1. **Treinar com a sua voz**: clique em **Gravar minha voz** e fale o nome três vezes. A partir daí, o programa compara o que você diz com as gravações.
2. **Dar um apelido** no `config.ini`, em `[apelidos]`: `bravo = xX_Br4b0`. Você fala "bravo".

O treino não resolve todos os casos. No autoteste, "trovik" continuou falhando mesmo depois de gravado; para um nome assim, use um apelido. O treino só foi testado com voz sintética, não numa corrida. Grave com o mesmo microfone usado na corrida.

A tela abaixo é a da versão que fica no [AMS2 Hub](https://github.com/GabrielForchesatto/ams2-hub); este programa separado tem a mesma lista numa janela mais simples. A segunda coluna é o que dizer: "xX_Br4b0_Xx" tem o apelido "bravo". O organizador não pode ser expulso, e **Gravar minha voz** começa o treino.

![Lista de pilotos inventados e como falar cada nome](docs/img/tela-no-hub.png)

## Sugestões para o jogo base

1. Comandos por voz ou por botão do volante para quem organiza: expulsar, avisar, reiniciar, próxima sessão.
2. Um menu rápido do organizador que funcione pelo direcional do volante, sem sair da visão do cockpit.
3. Banimento temporário na API Lua. Depois do `KickMember` o piloto pode voltar na hora, e o banimento com tempo só foi encontrado na API HTTP.
4. Um jeito documentado de um addon Lua conversar com um programa de fora, para ninguém precisar trocar arquivos de texto.

## Antes de começar: o servidor dedicado

O servidor dedicado é um aplicativo separado do jogo. Quem tem só o Automobilista 2 instalado não tem as pastas usadas aqui.

1. Na Steam, abra a **Biblioteca**, troque **Jogos** por **Ferramentas** no filtro da lista, procure **Automobilista 2 - Dedicated Server** e instale. São cerca de 16 MB.
2. Para abrir a pasta dele, clique com o botão direito no nome e escolha **Gerenciar › Explorar arquivos locais**. O padrão é `C:\Program Files (x86)\Steam\steamapps\common\Automobilista 2 - Dedicated Server`.
3. Ele vem sem o arquivo de configuração. Copie `config_sample\server_game_controlled.cfg` para a pasta principal e mude o nome para `server.cfg`. Nesse modelo, a pista é escolhida no lobby; em `server_rotate_events.cfg`, é o servidor que escolhe.

## Download

Em [Releases](https://github.com/GabrielForchesatto/ams2-voice-kick/releases/latest):

- `AMS2VozExpulsar-1.0.1.zip`: pronto para usar, com o modelo de voz e o addon. É o recomendado.
- `AMS2VozExpulsar.exe`: só o programa. Precisa da pasta `modelo` e das DLLs do zip ao lado dele.
- `Source code (zip)`: o projeto inteiro.

Windows 10 ou 11. O .exe não tem assinatura digital, então o SmartScreen pode avisar na primeira vez: **Mais informações › Executar assim mesmo**.

## Primeiro uso

1. Copie `lua\voz_expulsar` para a pasta `lua` do servidor e crie a pasta `lua_output\voz_expulsar`.
2. No `server.cfg`: `enableLuaApi : true` e inclua `"voz_expulsar"` em `luaApiAddons`. Reinicie o servidor.
3. Abra o `AMS2VozExpulsar.exe`. O ícone fica perto do relógio; dois cliques abrem a janela. Na primeira vez ele cria o `config.ini`: confira ali a pasta do servidor e inclua o seu nome em `protegidos`, para não ser expulso por engano.
4. Digite "claude expulsar" e um nome em **Simular frase** para testar. Isso não expulsa ninguém.

## Amostras

- [`amostras/lobby-falso.ps1`](amostras/lobby-falso.ps1): faz o papel do servidor com pilotos inventados e responde aos pedidos. No `config.ini`, aponte `pasta_servidor` para `amostras\servidor`.
- [`amostras/config.exemplo.ini`](amostras/config.exemplo.ini): configuração com apelidos e um nome protegido.

## Compilar e testar

```powershell
.\tools\compilar.ps1
.\AMS2VozExpulsar.exe --teste
```

Usa o compilador de C# que já vem no Windows. O teste precisa da pasta `modelo` e das DLLs ao lado do .exe, e da voz Microsoft Maria. Pegue no zip da Release ou direto no [Vosk](https://github.com/alphacep/vosk-api/releases/tag/v0.3.45) e nos [modelos](https://alphacephei.com/vosk/models) dele.

## Bom saber

- Usado em corrida de verdade: a primeira expulsão por voz funcionou em 20/12/2026.
- Não há confirmação: o piloto sai assim que o nome é reconhecido.
- Nada do que você fala sai do PC. As suas gravações ficam na pasta `vozes`.

## Licença

[MIT](LICENSE). Projeto da comunidade, sem ligação com a Reiza Studios. Automobilista 2 e as suas marcas pertencem aos seus donos. O Vosk e o modelo dele têm licenças próprias: veja [AVISOS-DE-TERCEIROS.txt](AVISOS-DE-TERCEIROS.txt).
