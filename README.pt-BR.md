# AMS2 Expulsar por Voz

[English](README.md) · Parte de [Ideias de AMS2 para a Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza/blob/main/README.pt-BR.md)

Expulse um piloto do seu servidor dedicado de Automobilista 2 pela voz, sem tirar as mãos do volante. Diga a sua frase e o nome.

> **Só funciona com um servidor dedicado hospedado por você** (*Automobilista 2 - Dedicated Server*, na Steam). Não funciona em lobby criado pelo menu do jogo, nem no servidor de outra pessoa: quem expulsa é um addon que roda dentro do servidor.

## Como começou

No meu servidor, quem organiza também está correndo. Quando alguém estraga a corrida, abrir o menu do lobby e procurar um nome no meio de uma curva é um bom jeito de virar o próximo incidente. Então eu falo.

A primeira preocupação foi não expulsar ninguém sem querer. O programa só conhece os nomes de quem está no lobby, e só age com a frase exata. Nos testes, "vou expulsar o Hugo se ele bater de novo" não fez nada, e ainda bem.

Depois vieram os nicks. Num dos nossos lobbies, 6 dos 15 não eram reconhecidos, porque "xX_Br4b0_Xx" não é palavra em língua nenhuma. Para esses existem os apelidos e o treino com a própria voz.

Quem expulsa é um pequeno addon dentro do servidor. O servidor não deixa um addon abrir conexão de rede, então os dois conversam por arquivos de texto: o programa escreve quem deve sair, o addon confere o número e o nome, expulsa e responde o que aconteceu.

## O que ele faz

| O quê | Por quê |
|---|---|
| **Frase à sua escolha** | "Claude, expulsar" é só como ele vem. Cada grupo escolhe as suas palavras |
| **Comando de voz** reconhecido sem internet | Quem organiza também está correndo e não pode largar o volante para abrir o menu do lobby |
| **Só vale nome de quem está no lobby** | O programa monta o vocabulário com a lista atual de pilotos, então uma conversa qualquer não expulsa ninguém |
| **Como falar cada nick**, ao lado do piloto | "xX_Br4b0" não dá para falar. O programa separa o nick em palavras, lê os números por extenso e aceita apelidos |
| **Gravar a própria voz** para um nick | Para nomes que o modelo de voz não conhece: fale três vezes e o programa aprende |
| **Nomes protegidos** | O organizador não pode ser expulso por engano |
| **Addon Lua** com dois arquivos de texto | O servidor não deixa um addon abrir conexão de rede. O programa grava o pedido, o addon confere número e nome, expulsa e responde |

No autoteste, com voz sintética e 32 nicks inventados, ele decidiu certo em 49 de 51 frases, com e sem ruído de fundo, e nunca expulsou a pessoa errada. Os dois erros foram com o mesmo nick, "trovik", que o modelo de voz não conhece.

## Escolha a sua frase

A frase é uma **palavra que chama o programa** mais um **verbo**, seguidos do nome do piloto. As duas partes ficam no `config.ini`, e cada uma aceita várias opções separadas por vírgula:

```ini
ativacao=direção
verbos=remover, tirar
```

Assim, você diz "Direção, remover Lobo Azul". Rodei o mesmo autoteste com essa frase e o resultado foi igual: 49 de 51.

- Cada parte é uma palavra só, e ela precisa existir no modelo de voz em português. Palavra que ele não conhece é ignorada, e a janela mostra um aviso.
- Escolha palavras que ninguém fala o tempo todo na conversa da corrida.
- Depois de mudar o arquivo, clique em **Recarregar configuração** na janela.

## Nem todo nick funciona de cara

Nomes feitos de palavras comuns ("Lobo Azul", "Carla Nogueira") funcionam desde o começo. Palavras inventadas, números, símbolos e nomes estrangeiros podem não funcionar. Num dos meus lobbies, 6 dos 15 nicks não eram reconhecidos no começo.

A lista de pilotos mostra isso antes da corrida: a coluna **Como falar** traz o que dizer para cada um, e os que precisam de ajuda aparecem em amarelo. Há dois jeitos de resolver:

1. **Treinar com a sua voz**: clique em **Gravar minha voz** e fale o nome três vezes. A partir daí, o programa compara o que você diz com as gravações.
2. **Dar um apelido** no `config.ini`, em `[apelidos]`: `bravo = xX_Br4b0`. Você fala "bravo".

O treino não resolve todos os casos. No autoteste, "trovik" continuou falhando mesmo depois de gravado; para um nome assim, use um apelido. Até agora só testei o treino com voz sintética, não numa corrida. Grave com o mesmo microfone que você usa na corrida.

A tela abaixo é a da versão que fica no [AMS2 Hub](https://github.com/GabrielForchesatto/ams2-hub); este programa separado tem a mesma lista numa janela mais simples. A segunda coluna é o que dizer: "xX_Br4b0_Xx" tem o apelido "bravo". O organizador não pode ser expulso, e **Gravar minha voz** começa o treino.

![Lista de pilotos inventados e como falar cada nome](docs/img/tela-no-hub.png)

## O que a Reiza poderia levar para o jogo base

1. Comandos por voz ou por botão do volante para quem organiza: expulsar, avisar, reiniciar, próxima sessão.
2. Um menu rápido do organizador que funcione pelo direcional do volante, sem sair da visão do cockpit.
3. Banimento temporário na API Lua. Depois do `KickMember` o piloto pode voltar na hora, e só achei banimento com tempo na API HTTP.
4. Um jeito documentado de um addon Lua conversar com um programa de fora, para ninguém precisar trocar arquivos de texto.

## Download

Em [Releases](https://github.com/GabrielForchesatto/ams2-voice-kick/releases/latest):

- `AMS2VozExpulsar-1.0.zip`: pronto para usar, com o modelo de voz e o addon. É o recomendado.
- `AMS2VozExpulsar.exe`: só o programa. Precisa da pasta `modelo` e das DLLs do zip ao lado dele.
- `Source code (zip)`: o projeto inteiro.

Windows 10 ou 11. O .exe não tem assinatura digital, então o SmartScreen pode avisar na primeira vez: **Mais informações › Executar assim mesmo**.

## Primeiro uso

1. Copie `lua\voz_expulsar` para a pasta `lua` do servidor e crie a pasta `lua_output\voz_expulsar`.
2. No `server.cfg`: `enableLuaApi : true` e inclua `"voz_expulsar"` em `luaApiAddons`. Reinicie o servidor.
3. Abra o `AMS2VozExpulsar.exe`. O ícone fica perto do relógio; dois cliques abrem a janela. Na primeira vez ele cria o `config.ini`: confira ali a pasta do servidor.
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
