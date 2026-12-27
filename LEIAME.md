# DEADLINE

Projeto de survival zombie / wave shooter ambientado em uma cidade fictícia do interior de Minas Gerais.

## Projeto Unity

- Versão: Unity 2022.3.45f1
- Renderização: Universal Render Pipeline (URP) 14.0.11
- Plataforma de teste: Android (ARM64)

Estrutura principal:

- `Assets/Scripts/Game.cs`: lógica do jogo.
- `Assets/Editor/BuildScript.cs`: configuração e compilação do APK.
- `Packages/manifest.json`: dependências Unity.
- `ProjectSettings/ProjectVersion.txt`: versão do Editor.

## Gerar APK Android

Consulte [BUILD_ANDROID.md](BUILD_ANDROID.md) para configurar os Secrets de licença da Unity e executar o workflow **DEADLINE - Android APK** em GitHub Actions.

O APK de teste é publicado como artefato `DEADLINE-Android-APK` ao final de uma compilação bem-sucedida.

## Observações

- Não coloque credenciais ou arquivos de licença no repositório.
- Os ícones de armas são carregados de `Resources/Icons`; se não estiverem disponíveis, o jogo continua usando os nomes das armas.
- O APK precisa ser instalado e testado em um aparelho Android real antes de ser considerado validado.
