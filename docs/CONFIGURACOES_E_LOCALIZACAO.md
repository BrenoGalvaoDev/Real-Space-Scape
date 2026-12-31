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

A localização usa o **Unity Localization** com `LocalizedString`. Não há mais um JSON próprio nem digitação manual de chaves.

No Unity 6.7:

1. Abra `Window > Package Manager`.
2. Instale o pacote `com.unity.localization` na versão compatível com o projeto.
3. Abra `Edit > Project Settings > Localization` e crie as configurações, se ainda não existirem.
4. Adicione os idiomas desejados, por exemplo `pt-BR` e `en`.
5. Abra a janela de tabelas de localização e crie uma `String Table Collection`.
6. Adicione as chaves e suas traduções nessa tabela.

O `LocalizedString` oferece no Inspector seletores de:

- tabela;
- chave da tabela;
- prévia do texto traduzido.

Isso evita erros de digitação e permite que várias pessoas trabalhem na mesma tabela.

## 3. Localizando um TextMeshPro

1. Selecione o texto `TextMeshPro - Text`.
2. Adicione o componente `LocalizedTMPText`.
3. No campo `Localized String`, selecione primeiro a tabela.
4. Depois selecione a chave disponível naquela tabela.

O componente:

- pega automaticamente o `TMP_Text`;
- aplica o texto do idioma atual;
- atualiza o texto quando o idioma muda;
- funciona com `TMP_Text`, `TextMeshProUGUI` e textos 3D do TMP.

Para trocar a referência por script:

```csharp
GetComponent<SpaceScape.UI.LocalizedTMPText>()
    .SetReference("UI_Text", "menu.play");
```

Onde:

- `UI_Text` é o nome da tabela;
- `menu.play` é a chave existente nessa tabela.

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

1. Criar a chave em uma String Table Collection.
2. Adicionar `LocalizedTMPText` ao texto.
3. Selecionar a tabela no campo `Localized String`.
4. Selecionar a chave daquela tabela.
5. Nunca alterar o texto TMP diretamente em runtime.

Isso permite trocar o idioma sem recarregar a cena, evita erros de digitação e mantém as traduções organizadas por tabela.
