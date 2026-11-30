# GameList

App Android pessoal para registrar os jogos que joguei **e os que vi alguém jogar**.

Feito com **.NET MAUI Blazor Hybrid**: as telas são componentes Razor rodando dentro de um app
Android nativo. Não tem servidor: os dados ficam num arquivo JSON no próprio celular, e o app
consulta o IGDB e a Steam diretamente.

## Funcionalidades

- **Busca com capa** pelo [IGDB](https://www.igdb.com/), mostrando só jogos principais (remakes,
  remasters e ports incluídos); DLCs e expansões aparecem marcando uma opção. Também dá pra
  adicionar só com o nome.
- **Status pessoal:** Quero jogar, Jogando, Online, Pausado, Zerado (com a opção
  100%/platinado), Jogado (jogos sem fim, como Subway Surfers), Dropado. O filtro "Zerado"
  inclui os 100%.
- **Como conheço o jogo:** Joguei, Assisti, Joguei e assisti ou Ainda não. Para os assistidos,
  guarda quem jogou/onde assisti e se vi até o fim.
- **Nota** de 0 a 10.
- **Jogatinas:** cada vez que joguei, com plataforma (texto livre com sugestões: Steam, Epic
  Games, GOG, consoles...), tempo em horas e minutos, datas (DD/MM/AAAA) e se zerei.
- **Horas totais:** soma das jogatinas com as horas da Steam. Jogatinas com plataforma
  "Steam"/"Steam Deck" não entram na soma, porque já estão no tempo da Steam.
- **Conquistas da Steam:** vincula o jogo à biblioteca Steam e sincroniza as conquistas
  (com ícones e datas) e as horas jogadas. Jogos da Família Steam ou removidos da loja podem
  ser vinculados pela busca da loja ou pelo AppID. Jogos de fora da Steam: contagem manual.
- **Atualizar tudo da Steam** (em Configurações): atualiza horas e conquistas de todos os jogos
  vinculados de uma vez.
- **Filtros** por status, joguei/assisti e plataforma; ordenação por recentes, nome, horas ou nota.
  Os filtros e a rolagem se mantêm ao abrir um jogo e voltar.
- **Backup:** exporta tudo para um `.json` (pelo "Compartilhar" do Android, ex.: Google Drive)
  e importa de volta.

## Estrutura

```
MeusJogos.Core/        Razor Class Library: telas, modelo, integrações e armazenamento
  Models/Game.cs             Game, Playthrough (jogatina), Achievement, enums de status
  Data/GameStore.cs          Leitura/gravação do jogos.json + exportar/importar
  Services/                  IgdbService, SteamService, interfaces de plataforma
  Components/Pages/          Home, Adicionar, Jogo, Config
  Components/Ui/             Picker, SuggestInput, DateInput, DurationInput
  wwwroot/app.css            Tema escuro, layout mobile
  wwwroot/app.js             Lembra a rolagem da tela inicial
MeusJogos.Mobile/      App MAUI (Android): hospeda as telas num BlazorWebView
  MauiProgram.cs             Registro dos serviços
  Services/                  SecureStorage (chaves) e compartilhar/escolher arquivo
  Platforms/Android/         Activity, Application, Manifest
```

## Requisitos

- **Visual Studio 2026** (Community serve) com o workload
  **Desenvolvimento de interface do usuário de aplicativo multiplataforma do .NET**
  (*.NET Multi-platform App UI development*). Ele traz o .NET 10, o MAUI e o Android SDK.
- Ou, só pela linha de comando: .NET 10 SDK + `dotnet workload install maui-android`.
- Celular Android 7.0 ou superior.

## Rodar no celular

1. No celular, ative **Opções do desenvolvedor → Depuração USB** e conecte no cabo.
2. Abra `MeusJogos.sln`, escolha o celular como destino e aperte **F5**.

Pela linha de comando:

```
cd MeusJogos.Mobile
dotnet build -t:Run -f net10.0-android
```

## Gerar o APK

```
cd MeusJogos.Mobile
dotnet publish -f net10.0-android -c Release
```

O APK fica em `bin/Release/net10.0-android/publish/com.joao.meusjogos-Signed.apk`. Copie para o
celular e instale (o Android pede para permitir "instalar apps desconhecidos" na primeira vez).
Sem keystore configurado, ele é assinado com a chave de debug, o que basta para uso pessoal.

Para atualizar, instale o APK novo por cima: os dados continuam. **Desinstalar apaga os dados**,
então exporte um backup antes.

## Configuração (dentro do app)

Abra **⚙ Configurações** e preencha as chaves. Elas ficam no SecureStorage do Android
(criptografadas), não vão no código, no APK nem no backup.

**IGDB (busca e capas)**
1. Crie um app em <https://dev.twitch.tv/console> (OAuth Redirect URL `http://localhost`,
   tipo de cliente *Confidential*).
2. Copie o **Client ID** e gere um **Client Secret**.

**Steam (conquistas)**
1. Gere uma API key em <https://steamcommunity.com/dev/apikey>.
2. Use o seu **SteamID64** (17 dígitos, começa com `7656119...`).
3. No perfil da Steam → Privacidade, deixe **Detalhes do jogo** como *Público*.

## Backup

- **Exportar:** gera `meusjogos-backup-AAAA-MM-DD.json` e abre o "Compartilhar" do Android.
- **Importar:** escolhe um backup e **substitui** todos os jogos, com confirmação. Antes de
  substituir, o app guarda os dados atuais em `jogos.antes-da-importacao.json`, na pasta
  interna do app.
