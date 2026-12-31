# Space Scape — Configurações, Áudio e Localização

## 1. Corrigindo o erro do Google.IOSResolver.dll

O erro:

```text
Assembly 'Assets/ExternalDependencyManager/Editor/1.2.182/Google.IOSResolver.dll'
will not be loaded due to errors:
Unable to resolve reference 'UnityEditor.iOS.Extensions.Xcode'.
```

acontece porque o resolver iOS tenta carregar uma extensão do Unity que só existe quando o módulo **iOS Build Support** está instalado.

Como o Space Scape será Android-only nesta fase:

1. Na janela Project do Unity, procure por:
   ```text
   Google.IOSResolver
   ```
2. Apague somente:
   ```text
   Google.IOSResolver.dll
   Google.IOSResolver.dll.meta
   ```
3. Não apague:
   ```text
   Google.JarResolver.dll
   Google.VersionHandler.dll
   ExternalDependencyManager/Android
   ```
4. Depois execute:
   ```text
   Assets > External Dependency Manager > Android Resolver > Force Resolve
   ```

Se algum menu do External Dependency Manager parar de funcionar, restaure o arquivo e instale o módulo **iOS Build Support** pelo Unity Hub. Não é necessário desativar a validação de referências de toda a pasta.

## 2. Estrutura de localização

A localização usa chaves e um único arquivo JSON:

```text
Assets/_Project/Resources/Localization/localization.json
```

Idiomas iniciais:

- `pt-BR`
- `en`

Para adicionar um texto:

1. Abra `localization.json`.
2. Adicione uma entrada em `entries`.
3. Use uma chave única, por exemplo `settings.audio`.
4. Preencha o texto para cada idioma.

Exemplo:

```json
{
  "key": "settings.audio",
  "values": [
    { "language": "pt-BR", "text": "Áudio" },
    { "language": "en", "text": "Audio" }
  ]
}
```

## 3. Localizando um TextMeshPro

1. Selecione o texto `TextMeshPro - Text`.
2. Adicione o componente `LocalizedTMPText`.
3. No campo `Localization Key`, informe a chave, por exemplo:
   ```text
   settings.title
   ```

O componente:

- pega automaticamente o `TMP_Text`;
- aplica o texto do idioma atual;
- atualiza o texto quando o idioma muda;
- funciona com `TMP_Text`, `TextMeshProUGUI` e textos 3D do TMP.

Para trocar a chave por script:

```csharp
GetComponent<SpaceScape.UI.LocalizedTMPText>().SetKey("menu.play");
```

## 4. SettingsService

O `SettingsService` guarda:

- sensibilidade;
- volume geral;
- volume da música;
- volume dos efeitos;
- idioma;
- modo de controle.

Os valores são salvos em `PlayerPrefs` e também no perfil do jogador para sincronização com a nuvem.

Para usar a sensibilidade na movimentação:

```csharp
float sensitivity = SpaceScape.Services.SettingsService.Sensitivity;
```

Para alterar:

```csharp
SpaceScape.Services.SettingsService.SetSensitivity(1.5f);
```

## 5. AudioController

Adicione o `AudioController` ao mesmo GameObject persistente do `AppBootstrap`, na cena `01_Authentication`.

Ele possui:

- fonte de música;
- pool de fontes para efeitos sonoros;
- aplicação automática dos volumes;
- controle de volume geral pelo `AudioListener`.

Exemplo:

```csharp
SpaceScape.Audio.AudioController.Instance.PlayMusic(musicClip);
SpaceScape.Audio.AudioController.Instance.PlaySfx(clickClip);
SpaceScape.Audio.AudioController.Instance.StopMusic();
```

Os volumes são atualizados assim que as configurações mudam.

## 6. SettingsPanelController

O painel de configurações deve ser um prefab único, usado no menu e no pause.

Adicione o componente `SettingsPanelController` ao painel e conecte:

| Campo | Componente |
|---|---|
| `Master Volume Slider` | Slider do volume geral |
| `Music Volume Slider` | Slider da música |
| `Sfx Volume Slider` | Slider dos efeitos |
| `Sensitivity Slider` | Slider de sensibilidade |
| `Language Dropdown` | TMP_Dropdown de idiomas |
| `Close Button` | Botão Voltar/Fechar |
| `Panel Root` | GameObject do painel |

Os rótulos devem ser textos TMP com `LocalizedTMPText`.

Para abrir e fechar:

```csharp
settingsPanelController.Open();
settingsPanelController.Close();
settingsPanelController.Toggle();
```

## 7. Regra para os próximos textos

A partir de agora, nenhum texto visível deve ser escrito diretamente no componente TMP.

Fluxo correto:

1. Criar a chave no JSON.
2. Adicionar `LocalizedTMPText` ao texto.
3. Informar a chave no componente.
4. Nunca alterar o texto TMP diretamente em runtime.

Isso permite trocar o idioma sem recarregar a cena e mantém todas as traduções em um único lugar.
