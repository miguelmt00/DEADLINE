# Gerar APK Android do DEADLINE

O workflow `.github/workflows/android.yml` compila o projeto Unity 2022.3.45f1 para Android usando GameCI.

Antes de importar e compilar o projeto, o workflow libera espaço no runner sem remover o SDK Android necessário ao processo.

## Secrets obrigatórios

No GitHub, abra **Settings > Secrets and variables > Actions** e cadastre:

- `UNITY_LICENSE`: conteúdo completo do arquivo de licença Unity Personal (.ulf).
- `UNITY_EMAIL`: e-mail da conta Unity usada para ativar a licença.
- `UNITY_PASSWORD`: senha dessa conta Unity.

Nunca coloque esses dados diretamente nos arquivos do repositório ou em mensagens. O GameCI precisa dos três valores para ativar/revalidar a licença durante o build.

## Gerar o APK

O workflow é executado em Pull Requests para `main`, em pushes na `main` que alterem o projeto ou o próprio workflow, e manualmente em **Actions > DEADLINE - Android APK > Run workflow**.

Ao concluir com sucesso, baixe o artefato **DEADLINE-Android-APK** na execução do workflow. O arquivo contém `DEADLINE.apk`.

## Estrutura esperada

- `Assets/Scripts/Game.cs`
- `Assets/Editor/BuildScript.cs`
- `Packages/manifest.json`
- `ProjectSettings/ProjectVersion.txt`

O APK é destinado a testes e ainda precisa ser validado em um aparelho Android real.
