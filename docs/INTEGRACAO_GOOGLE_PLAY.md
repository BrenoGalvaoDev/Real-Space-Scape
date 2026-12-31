# Space Scape — Integração Google Play

Este guia complementa os scripts em `Assets/_Project/Scripts`.

## 1. Estrutura das cenas

O projeto foi planejado para três cenas:

1. `01_Authentication`
2. `02_Menu`
3. `03_Gameplay`

A cena `01_Authentication` deve conter um `GameObject` com o componente `AppBootstrap`.

O `AppBootstrap`:

- cria os serviços de autenticação, perfil, save e leaderboard;
- carrega o save local;
- tenta autenticar automaticamente no Play Games Services;
- usa o modo convidado quando o login não está disponível;
- sincroniza o save com a nuvem quando o jogador está autenticado;
- permanece na memória entre as cenas;
- carrega `02_Menu` ao terminar a inicialização.

No Editor, o jogo funciona automaticamente em modo convidado. As chamadas reais do Play Games Services só são compiladas em build Android.

## 2. Configuração do AppBootstrap

No Inspector do `AppBootstrap`, configure:

| Campo | Valor |
|---|---|
| `Menu Scene Name` | `02_Menu` |
| `Gameplay Scene Name` | `03_Gameplay` |
| `Auto Load Menu` | ativado |
| `Cloud Sync Timeout Seconds` | `15` |
| `Save Cloud On Pause` | ativado |
| `All Time Leaderboard Id` | ID do leaderboard geral |
| `Daily Leaderboard Id` | ID do leaderboard diário |
| `Weekly Leaderboard Id` | ID do leaderboard semanal |

Os IDs podem ficar vazios durante o desenvolvimento. O serviço não tentará enviar pontuação para um leaderboard sem ID.

## 3. Importação do Play Games Services

1. Use o plugin v2 do Play Games Services para Unity.
2. Baixe o repositório oficial e importe o `.unitypackage` de `current-build`.
3. Se a cena de samples falhar, ela não é necessária para o jogo. Os scripts criados aqui não dependem dela.
4. Em `Build Settings`, selecione `Android`.
5. Em `Player Settings > Other Settings`, use `IL2CPP`.
6. Mantenha somente `ARM64` para o primeiro release, salvo necessidade específica.
7. Configure o package name definitivo do jogo.

Repositório oficial:

- https://github.com/playgameservices/play-games-plugin-for-unity

Documentação oficial de configuração:

- https://developer.android.com/games/pgs/unity/unity-start

## 4. Play Console

Depois de criar o jogo no Play Console:

1. Configure o Play Games Services.
2. Vincule o projeto do Google Cloud.
3. Crie os leaderboards geral, diário e semanal.
4. Ative `Saved Games`.
5. Gere os recursos Android em `Get resources`.
6. Use `Window > Google Play Games > Setup > Android Setup` no Unity.
7. Cole a definição de recursos no setup do plugin.
8. Copie os IDs dos leaderboards para o Inspector do `AppBootstrap`.

O código não depende da classe `GPGSIds`; os IDs são informados diretamente no Inspector para facilitar a troca de ambiente.

## 5. Keystore e SHA-1

Para testar o login em dispositivo:

1. Crie um keystore no Unity.
2. Gere o SHA-1 do certificado.
3. Registre o SHA-1 no cliente OAuth Android do projeto vinculado ao Play Console.
4. Se usar Play App Signing, registre também o SHA-1 do certificado de assinatura do Google Play.
5. Publique uma versão de teste interno.
6. Adicione a conta de teste na lista de testers do Play Console.

Não versione o keystore nem suas senhas.

## 6. Cloud Save

O `SaveService` usa o arquivo de nuvem:

```text
space_scape_profile_v1
```

O save local fica em:

```text
Application.persistentDataPath/space_scape_profile.json
```

Fluxo implementado:

1. Carrega o save local.
2. Tenta autenticar.
3. Se autenticado, lê o save da nuvem.
4. Usa o save da nuvem quando não há progresso local ou quando ele é mais recente.
5. Mantém o save local quando ele é mais recente.
6. Detecta conflito quando um convidado com progresso encontra um save existente na nuvem.
7. Não sobrescreve automaticamente o save da nuvem em caso de conflito.

Para resolver o conflito pela UI:

```csharp
AppBootstrap.Instance.ResolveCloudConflict(true);  // usa o save da nuvem
AppBootstrap.Instance.ResolveCloudConflict(false); // mantém o save local
```

O save local é gravado após mudanças relevantes. O save da nuvem é gravado ao fim da partida, ao pausar o aplicativo e ao resolver conflitos.

## 7. Leaderboards

O `LeaderboardService` suporta:

- envio de pontuação para os três leaderboards;
- fila local de uma pontuação pendente quando o jogador está como convidado;
- envio da pontuação pendente após o login;
- abertura da UI nativa de todos os leaderboards;
- abertura da UI nativa de um leaderboard específico;
- leitura dos primeiros colocados com nome e pontuação.

Exemplo de uso:

```csharp
AppBootstrap.Instance.Leaderboards.ShowAllLeaderboardsUI();
AppBootstrap.Instance.Leaderboards.ShowLeaderboardUI(LeaderboardPeriod.Daily);
```

O leaderboard de temporada ainda depende da duração escolhida para a temporada e de regras próprias de reset.

## 8. Pontuação da partida

O `GameSession` acumula pontuação por tempo:

```csharp
10 pontos por segundo
```

E também permite:

```csharp
AppBootstrap.Instance.GameSession.AddNearMissBonus(25);
AppBootstrap.Instance.GameSession.AddCoins(1);
AppBootstrap.Instance.GameSession.ApplyMultiplier(2f, 10f);
```

O multiplicador vale apenas para o tempo em que está ativo e não altera retroativamente a pontuação já acumulada.

## 9. Pausa

Use os métodos do bootstrap:

```csharp
AppBootstrap.Instance.PauseGame();
AppBootstrap.Instance.ResumeGame();
```

O `GameSession` ajusta `Time.timeScale`, interrompe a acumulação de tempo e pontuação e dispara um evento de pausa.

## 10. Próximas etapas

- Implementar o `CatalogService`.
- Integrar o Unity IAP no `PurchaseService`.
- Criar o backend de validação de compras.
- Implementar a UI do prefab de configurações.
- Implementar o inventário e a loja.
- Definir duração e regras da temporada.
- Adicionar o leaderboard de temporada.

## Referências oficiais

- Play Games Services para Unity: https://developer.android.com/games/pgs/unity/unity-start
- Migração para o plugin v2: https://developer.android.com/games/pgs/unity/migrate-to-v2
- Saved Games no Unity: https://developer.android.com/games/pgs/unity/saved-games
- Leaderboards no Unity: https://developer.android.com/games/pgs/unity/leaderboards
- Unity IAP: https://docs.unity3d.com/Manual/UnityIAP.html
- Google Play Billing: https://developer.android.com/google/play/billing
