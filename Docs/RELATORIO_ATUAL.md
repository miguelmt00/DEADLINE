# DEADLINE — Relatório atualizado do projeto

**Data da atualização:** 27/12/2026  
**Repositório:** https://github.com/miguelmt00/DEADLINE  
**Branch de trabalho:** `feature/deadline-zombie-overhaul`  
**Engine:** Unity 2022.3.45f1  
**Plataforma-alvo:** Android  
**Pull Request de desenvolvimento:** #3 — aberto, sem merge nesta atualização.

## 1. Resumo executivo

A branch de desenvolvimento já possui uma base funcional de survival shooter: mapa procedural de Santa Helena do Vale, protagonista e zumbis humanoides provisórios, armas, ondas, munição, combate, áudio e HUD.

A última build validada antes desta atualização foi a execução **52127409827**, referente ao commit `208718b4a87d3475819e42c4a3143b04d2766242`. O workflow terminou com sucesso e publicou o artefato `DEADLINE-Android-Verified`, com aproximadamente 18 MB.

Esta atualização prepara a fundação gráfica URP e melhora a validação Android. A build iniciada pelo novo commit precisa ser consultada no GitHub Actions antes de considerar esta nova etapa aprovada.

## 2. Novidades identificadas no repositório

Após o relatório anterior, foram identificados uploads na branch `main` relacionados a gráficos e atmosfera:

- `AtmosferaDeadline.cs`: proposta de fog noturno, luz ambiente e lanterna.
- `GraficosDeadline.cs`: proposta de pós-processamento URP, materiais procedurais, céu e partículas.
- `Ceu.shader`: shader de céu noturno.
- `Cinza.shader`: shader de partículas atmosféricas.
- Também existem arquivos auxiliares e versões de código enviados na raiz do repositório.

Esses arquivos estavam fora da pasta `Assets`, portanto não faziam parte da compilação normal da Unity. O script de atmosfera também concorria com outro controlador de fog/luz e dependia de `Camera.main`, enquanto a câmera do jogo ainda não tinha a tag `MainCamera`.

## 3. O que foi integrado nesta etapa na branch de desenvolvimento

### 3.1. Render Pipeline

O projeto já declara Universal Render Pipeline 14.0.11 no `Packages/manifest.json`, mas o antigo `BuildScript.Android` gerava um material Built-in/Standard. Isso não correspondia aos efeitos URP que estavam sendo preparados.

O BuildScript foi ajustado para:
- Criar um Universal Renderer durante a compilação.
- Criar e ativar um Universal Render Pipeline Asset.
- Gerar o material-base usando `Universal Render Pipeline/Lit`.
- Manter a geração da cena mínima e a compilação IL2CPP ARM64.
- Preservar a opção `-customBuildPath` para workflows diferentes.

### 3.2. Câmera

A câmera criada em `Game.cs` agora recebe a tag `MainCamera`. Isso permite que os sistemas de céu, Volume e efeitos encontrem a câmera correta.

### 3.3. Fundação visual

Foi integrado `Assets/Scripts/GraficosDeadline.cs`, com:
- Fog atmosférico exponencial ao quadrado.
- Luar direcional e ambiente em tons frios.
- Skybox noturno procedural.
- Volume global URP.
- Motion Blur discreto e reduzido em aparelhos móveis.
- Color Adjustments.
- Tonemapping ACES.
- Bloom controlado.
- Vinheta sutil.
- Film Grain discreto.
- Textura procedural de albedo e normal para materiais do cenário.
- Partículas de cinza em uma malha única, com quantidade reduzida para Android.

Os shaders estão agora em locais válidos para carregamento por Resources:
- `Assets/Resources/Ceu.shader`
- `Assets/Resources/Cinza.shader`

O script evita aplicar as texturas genéricas de cenário ao protagonista e aos zumbis.

**Limitação importante:** o fog implementado é atmosférico baseado em distância, não um sistema de volumetria real com ray marching. As cinzas e os efeitos de pós-processamento aumentam a profundidade visual, mas não devem ser anunciados como volumetric fog completo.

### 3.4. Workflow manual de APK

O workflow `.github/workflows/android-manual.yml` tinha divergência: o BuildScript recebia um caminho de saída e o passo de publicação procurava outro nome.

A saída manual foi alinhada para `build/Android/DEADLINE-Manual.apk`, evitando a falha de publicação por nome de arquivo divergente.

### 3.5. Verificação contínua

O workflow `.github/workflows/android-verify.yml` passou a conferir também:
- Script de fundação visual.
- Shader de céu.
- Shader de cinzas.
- Presença do pacote Universal Render Pipeline no manifest.

## 4. Sistemas já presentes antes desta atualização

- Mapa de Santa Helena do Vale gerado proceduralmente.
- Praça, igreja matriz, ruas, casas, vegetação e pontos de interesse básicos.
- Protagonista humanoide procedural.
- Infectado comum, corredor, bruto e chefe com proporções distintas.
- Ataques com antecipação e recuperação.
- Hitboxes por partes do corpo e dano crítico na cabeça.
- Revólver .38, escopeta de cano duplo e Mini Uzi.
- Ondas, munição, pickups e pontos.
- Áudio procedural provisório.
- HUD e controles mobile.
- Workflow de build e validação Android.

## 5. O que ainda não está concluído

- Modelos 3D finais e rigados para protagonista e inimigos.
- Animações profissionais.
- Texturas PBR artísticas e específicas por material.
- Interiores completos e arquitetura detalhada.
- Carros e props de qualidade.
- Vegetação e detritos com assets finais.
- Fog volumétrico verdadeiro e feixes volumétricos de luz.
- Ajuste fino do Motion Blur em aparelhos reais.
- Reações de combate e efeitos de impacto finais.
- Variantes cambaleante e gritador.
- Testes de FPS, memória, aquecimento e compatibilidade em aparelhos Android reais.

## 6. Workflows disponíveis

### Verificação contínua Android

`.github/workflows/android-verify.yml`

Roda em push nas branches configuradas, em Pull Requests para main e manualmente. Valida arquivos, URP, Secrets, compila o APK e publica `DEADLINE-Android-Verified`.

### Build manual Android

`.github/workflows/android-manual.yml`

Roda por `workflow_dispatch`, permite escolher o nome do artefato e publica `build/Android/DEADLINE-Manual.apk`.

### Build Android principal

`.github/workflows/android.yml`

Mantido sem alterações nesta etapa.

## 7. Critério para considerar esta atualização aprovada

A atualização só estará validada quando o Actions terminar com sucesso para o commit que contém estas mudanças e publicar o APK correspondente. Mesmo com build verde, ainda será necessário instalar e testar o APK em aparelho físico para avaliar visual, câmera, pós-processamento, FPS e controles.

## 8. Direção da próxima etapa

1. Confirmar a compilação URP e corrigir qualquer incompatibilidade.
2. Avaliar visualmente o skybox, fog e pós-processamento no APK.
3. Melhorar os materiais e a geometria do mapa.
4. Integrar modelos 3D e animações finais.
5. Criar interiores e pontos de interesse detalhados.
6. Otimizar por perfil gráfico e medir desempenho em Android.

**Resumo:** a branch recebe agora uma base gráfica URP e validação mais rigorosa. O mapa e personagens continuam sendo protótipos procedurais; a próxima evolução deve concentrar-se em assets reais, arquitetura, materiais e testes visuais no dispositivo.


## 9. Diagnóstico da primeira build URP

A primeira build após a integração URP passou na validação de arquivos, Secrets e cache, mas permaneceu por mais de 15 minutos na etapa `Build Unity Android`, sem concluir e sem disponibilizar logs parciais.

Para a nova tentativa:
- Reduzir HDR e cópia de textura opaca no URP.
- Manter Depth Texture habilitada para efeitos de câmera.
- Habilitar SRP Batcher e Dynamic Batching.
- Fixar MSAA em 2x e escala de renderização em 0,9.
- Adicionar mensagens de diagnóstico antes/depois de cada fase do BuildScript.
- Permitir que uma nova execução substitua uma execução travada da mesma branch.
- Reduzir timeout global do job para 30 minutos.

Essa mudança é uma tentativa de otimização e diagnóstico. A aprovação depende da nova execução publicar o APK.
