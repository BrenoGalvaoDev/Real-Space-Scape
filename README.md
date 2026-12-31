# Space Scape

Jogo 2D mobile de sobrevivência no espaço, desenvolvido em Unity 6.7 LTS com Universal 2D/URP.

O nome de produção será **Space Scape**.

## Scripts base

A estrutura inicial está em `Assets/_Project/Scripts`:

- `Core/AppBootstrap.cs`
- `Core/SceneLoader.cs`
- `Core/GameSession.cs`
- `Services/AuthenticationService.cs`
- `Services/PlayerProfileService.cs`
- `Services/SaveService.cs`
- `Services/LeaderboardService.cs`
- `Services/CatalogService.cs` — planejado, totalmente comentado
- `Services/PurchaseService.cs` — planejado, totalmente comentado
- `Services/SettingsService.cs`
- `Services/LocalizationService.cs`
- `Audio/AudioController.cs`
- `UI/LocalizedTMPText.cs`
- `UI/SettingsPanelController.cs`

O guia de integração com Google Play está em [docs/INTEGRACAO_GOOGLE_PLAY.md](docs/INTEGRACAO_GOOGLE_PLAY.md).

O guia de configurações, áudio e localização está em [docs/CONFIGURACOES_E_LOCALIZACAO.md](docs/CONFIGURACOES_E_LOCALIZACAO.md).

## Cenas planejadas

1. `01_Authentication`
2. `02_Menu`
3. `03_Gameplay`

O `AppBootstrap` deve ser adicionado à cena `01_Authentication`. Ele inicializa os serviços, carrega o perfil e permanece ativo entre as cenas.
