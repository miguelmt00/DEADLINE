# DEADLINE — Plano de desenvolvimento e referência de design

> Documento de trabalho para orientar a evolução do jogo. Valores numéricos são pontos de partida para protótipos e devem ser calibrados em testes no Android. Não representam balanceamento final.

## 1. Identidade e pilares

**Gênero:** survival shooter em terceira pessoa, para Android, com sobrevivência por ondas, exploração de um pequeno município e recursos limitados.

**Identidade do cenário atual:** Santa Helena do Vale — cidade interiorana com praça, igreja matriz, casarões, ladeira, posto, mercadinho, bar, coreto, carros abandonados e mata ao redor. Preservar essa identidade e enriquecer o cenário sem substituir o mapa que já existe.

**Pilares de experiência**
- Tensão: pouca munição, sons que antecipam perigo, visibilidade limitada e inimigos que pressionam de formas diferentes.
- Leitura: silhueta e animação devem indicar rapidamente o tipo e a intenção do inimigo.
- Decisão: escolher quando atirar, recarregar, correr, recuar ou buscar munição.
- Progressão: ondas com composição variada, pausas curtas e chefes com padrões reconhecíveis.
- Mobile primeiro: controles confortáveis, interface legível e desempenho estável em aparelhos modestos.

## 2. Inimigos

### Regras gerais
Cada tipo precisa ter: silhueta própria, paleta/elemento visual identificável, velocidade, vida, dano, alcance, intervalo de ataque, animações, sons, recompensa e função tática. O jogador deve reconhecer o perigo antes de receber o golpe. Ataques devem ter antecipação visual/sonora e janela para esquiva.

| Tipo provisório | Função | Aparência e leitura | Comportamento |
|---|---|---|---|
| Infectado comum | Pressão básica / horda | Humanoide deteriorado, roupa civil rasgada, postura irregular | Caminha até o jogador e desfere golpe corpo a corpo |
| Corredor | Perseguição | Corpo inclinado, braços projetados, movimentos bruscos | Acelera em linha de aproximação; pouca vida; aparece a partir da onda 3 |
| Bruto | Bloqueio de espaço | Grande, ombros largos, roupa pesada, passos lentos | Resiste mais, golpe forte e lento; deve ser fácil de ler e evitar; onda 4+ |
| Infectado cambaleante | Variabilidade e emboscada | Postura torta, arrasta uma perna, movimento assimétrico | Alterna lentidão com avanço curto; pode surgir em grupos mistos |
| Gritador (proposta) | Controle de horda | Pescoço/cabeça destacados, peito expandido antes do grito | Se não for eliminado, chama reforços; pouca resistência; telegráfico |
| Chefe | Encontro de marco | Silhueta muito maior, detalhe visual único e entrada anunciada | Fases/padrões de ataque; surge em marcos de onda, inicialmente a cada 5 |

**Diretriz de escopo:** primeira versão jogável com comum, corredor, bruto e chefe. O cambaleante e o gritador entram depois, quando navegação, hitboxes, animações e desempenho estiverem estáveis.

### Progressão inicial sugerida
- Ondas 1–2: infectados comuns, ensinar mira, recarga e movimentação.
- Onda 3: introduzir corredor em quantidade controlada.
- Onda 4: introduzir bruto, acompanhado de comuns.
- Onda 5: chefe com aviso de áudio/rádio e espaço para aprender o padrão.
- Depois: misturar arquétipos, aumentar composição e variar entradas; não aumentar apenas vida e velocidade.

### Chefes
Um chefe deve mudar a decisão do jogador, não ser apenas um inimigo com HP alto. Protótipo:
1. aproximação lenta e golpe pesado com aviso;
2. investida curta após preparação;
3. recuperação vulnerável depois de errar;
4. segunda fase opcional com padrão novo, não simplesmente velocidade maior.
Recompensa diferenciada e encerramento sonoro claro.

### Animação e IA
Estados mínimos: Idle/Alert, Move, AttackWindup, Attack, Recovery, Hit, Stagger, Death. Usar Animator Controller e clips humanoides quando houver modelos rigados; até lá, animação procedural é placeholder. Separar lógica de IA da apresentação visual. Hitboxes devem acompanhar os ossos/partes corretas, ser ativadas apenas nas janelas de ataque e não causar dano por contato contínuo.

## 3. Protagonista

**Câmera:** terceira pessoa, sobre o ombro, com personagem visível e arma apontada na direção da mira. A câmera atual é um protótipo; evoluir com suavização, colisão, sensibilidade configurável e distância ajustável.

**Movimento**
- Joystick esquerdo: deslocamento relativo à câmera.
- Arrastar lado direito: girar câmera/mira.
- Botão de disparo, recarga, corrida e pausa.
- Corrida consome fôlego ou tem limite de duração apenas se isso melhorar o equilíbrio; não adicionar sistemas sem necessidade.
- Movimento e mira não devem disputar o mesmo toque.

**Estados de animação:** parado, andar, correr, mirar, disparar, recarregar, receber dano, morte. Troca de arma e interação podem vir numa segunda etapa.

**Feedback:** barra de vida, dano recebido com indicação de direção, estado de recarga, munição no pente/reserva, objetivo atual e progresso da onda. HUD deve respeitar margens de tela, notch e diferentes proporções.

**Visual:** protagonista humano, sobrevivente civil, roupa funcional e silhueta legível à noite. Não definir rosto/história como canon antes de haver referência visual aprovada. Primeiro garantir proporções, rig, mãos e encaixe de armas.

## 4. Arsenal

### Identidade e funções
| Arma | Papel | Sensação desejada | Trade-off |
|---|---|---|---|
| Revólver .38 | Arma inicial confiável | Tiro forte, cadência deliberada, recarga por munição/cilindro | Poucas balas e recarga mais lenta |
| Revólver .42 (variante candidata) | Alternativa de alto impacto | Mais dano e recuo | Menos munição e cadência inferior |
| Escopeta de cano duplo | Curta distância | Dois disparos muito impactantes, som grave | Dois cartuchos e recarga manual |
| Escopeta pump (alternativa) | Curta/média distância | Ciclo de ação marcante entre disparos | Cadência controlada, pente limitado |
| Mini Uzi | Controle de horda | Rajada rápida, recuo e som contínuo | Consome reserva rapidamente |

Não colocar todas as variantes no primeiro build. Primeiro validar revólver .38 + cano duplo; depois escolher se a escopeta pump substitui ou complementa a de cano duplo. Mini Uzi entra após sistema de recarga e balanceamento.

### Dados por arma
Manter dados centralizados em WeaponData/ScriptableObject (ou configuração serializável equivalente): id, nome, ícone, prefab, dano, cadência, pente, reserva máxima, tempo de recarga, dispersão, número de projéteis, alcance, recuo, multiplicador de crítico, sons, animações e custo/desbloqueio. Evitar espalhar valores mágicos pelo Game.cs.

### Sensação de disparo
Cada disparo deve combinar: animação/recuo da arma, recuo de câmera discreto, clarão de boca, traçante/impacto, som com variação, resposta do inimigo e atualização imediata da munição. Escopeta usa vários pellets com dispersão controlada; evitar multiplicar dano sem limite à curta distância.

### Economia de munição
- Munição inicial e reserva devem ser legíveis.
- Caixas e drops precisam mostrar claramente o tipo de munição.
- Evitar que pickup desapareça se o inventário estiver cheio.
- Limitar reserva por arma e testar escassez sem tornar o jogo frustrante.
- Recarga só consome o que falta no pente; interromper/continuar recarga deve ser uma regra explícita.

## 5. Áudio

### Catálogo de sons
**Armas:** disparo individual por arma, cauda/reverberação, mecanismo, ejeção/recarga, dry fire, troca e impacto em superfícies.

**Personagem:** passos por material (pedra, terra, madeira), corrida, respiração/fadiga, dano, morte e interação.

**Inimigos:** gemido ambiente, alerta, corrida, antecipação do ataque, impacto, reação ao dano, morte e som exclusivo por classe. Chefe com assinatura sonora.

**Mundo:** vento, insetos noturnos, folhas, rangidos, alarmes distantes, rádio e sons localizados de casas/ruas.

**Interface:** confirmação, compra/coleta, missão concluída, nova onda, aviso de chefe e pausa.

### Implementação
Usar AudioSource com spatialBlend 3D para fontes no mundo e áudio 2D para HUD. Configurar distância, rolloff, prioridade, mixer groups e volumes separados (Master, SFX, Ambiente, Música). Variações de pitch/volume devem ser pequenas e controladas para evitar repetição artificial. Limitar vozes simultâneas e priorizar tiros próximos, ataques e alertas sobre gemidos distantes.

Os tons gerados por código atualmente são placeholders de protótipo, não substituem gravações/foley finais. Usar gravações próprias ou bibliotecas com licença compatível; guardar origem e licença dos arquivos em Assets/Audio/README.md. Não incorporar áudio comercial sem autorização.

## 6. Mundo, iluminação e leitura visual

Preservar a cidade atual e melhorar por camadas: materiais menos uniformes, detalhes de fachada, sinalização, entulho, vegetação, manchas, postes e pontos de interesse. Criar zonas de luz e sombra que mantenham o jogador e inimigos visíveis. Névoa não pode esconder ataques a curta distância.

A iluminação noturna deve equilibrar atmosfera e jogabilidade: luz principal, postes locais, contraste suficiente e sombras testadas em Android. Preferir luzes estáticas/baked quando possível; limitar luzes dinâmicas com sombras. Testar qualidade baixa/média e reduzir render scale, sombras e efeitos antes de sacrificar legibilidade.

## 7. Arquitetura técnica proposta

Separar responsabilidades gradualmente, sem reescrever tudo de uma vez:
- GameManager: estado da partida, pausa, vitória/derrota e fluxo de ondas.
- PlayerController: movimento, câmera, vida e entrada mobile.
- WeaponController + WeaponData: disparo, recarga, troca e dados das armas.
- EnemyController + EnemyData: estados, atributos, navegação, ataque e morte.
- WaveDirector: composição, ritmo e escalonamento das ondas.
- PickupSystem: munição, coleta e drops.
- AudioManager: mixer, pools de fontes, sons 2D/3D e volumes.
- HUDController: vida, munição, missão, onda e avisos.
- ObjectPool: reutilização de inimigos, efeitos, projéteis e pickups quando necessário.

A classe Game.cs atual concentra muitas responsabilidades. Refatorar por fatias, preservando comportamento: primeiro extrair dados e áudio, depois inimigos/ondas, depois jogador/armas e HUD. Não fazer uma refatoração total junto com mudanças de gameplay.

## 8. Desempenho e compatibilidade Android

Meta inicial: 30 FPS estáveis em aparelho Android modesto; 60 FPS como opção em aparelhos capazes. Medir, não presumir. Controlar quantidade simultânea de zumbis, colliders, luzes, sombras, partículas, fontes de áudio e draw calls. Usar pooling para objetos recorrentes, evitar Instantiate/Destroy em massa durante combate, reduzir alocações por frame e testar em resolução real.

A máquina-alvo de desenvolvimento/uso é modesta; por isso, priorizar modelos low-poly, materiais compartilhados, texturas compactas, iluminação simples e limites de inimigos configuráveis.

## 9. Plano de execução em etapas

**Etapa 0 — estabilização**
- Corrigir erro atual de compilação: habilitar módulo Unity Audio em Packages/manifest.json.
- Rodar build Android e corrigir cada erro real antes de ampliar escopo.
- Registrar commit, SHA, run e resultado do APK em cada ciclo.

**Etapa 1 — combate básico**
- Validar personagem, câmera, controles, revólver, munição, recarga, hit detection e um inimigo comum.
- Critério: jogar uma onda completa sem travar, sem tiros fantasmas e sem munição negativa.

**Etapa 2 — variedade de inimigos**
- Adicionar corredor e bruto com silhuetas, animações e telegraph de ataque.
- Critério: jogador distingue tipos e consegue reagir; dano e colisões consistentes.

**Etapa 3 — armas e economia**
- Adicionar escopeta, caixas, drops e equilíbrio de reservas.
- Critério: pickups funcionam, recarga respeita limites e armas têm papéis diferentes.

**Etapa 4 — chefe e ondas**
- Adicionar chefe, avisos, padrões, recompensas e curva de dificuldade.
- Critério: encontro tem leitura, contra-jogo e não depende só de HP alto.

**Etapa 5 — áudio**
- Substituir placeholders por assets licenciados/originais, mixer e áudio espacial.
- Critério: sons distinguíveis, sem saturação ou cortes durante hordas.

**Etapa 6 — apresentação e otimização**
- Polir cenário, iluminação, efeitos, HUD e desempenho.
- Critério: FPS, memória, legibilidade e temperatura avaliados no dispositivo.

## 10. Protocolo de builds e correções

Para cada alteração:
1. trabalhar somente na branch de desenvolvimento/feature, nunca diretamente em main;
2. fazer uma mudança coerente por commit;
3. iniciar workflow Android;
4. se falhar, identificar primeiro o erro raiz no log, corrigir e rodar novamente;
5. se passar, confirmar que o artefato pertence ao SHA mais recente e validar que o APK existe;
6. registrar o que foi compilado e o que ainda precisa de teste em aparelho.

Uma build verde confirma compilação e empacotamento, não comprova que o jogo foi testado visualmente ou que todos os controles funcionam no dispositivo. Testes de gameplay precisam de APK instalado/emulador/aparelho.

## 11. Referências de pesquisa

- Unity 2022.3 — visão geral do sistema de animação e personagens humanoides: https://docs.unity.cn/2022.3/Documentation/Manual/AnimationOverview.html
- Unity 2022.3 — Animator Controller e estados/transições: https://docs.unity.cn/Documentation/Manual/class-AnimatorController.html
- Unity — otimização de performance no URP: https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/understand-performance/understand-performance
- Unity — otimização de renderização mobile: https://docs.unity.com/en-us/engine/6000.7/manual/analysis/mobile-performance-optimization/mobile-optimize-rendering
- Unity — áudio e performance mobile: https://unity.com/blog/games/optimize-your-mobile-game-performance-get-expert-tips-on-physics-ui-and-audio-settings
- Fatshark — prototipagem e funções distintas de inimigos/hordas: https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452
- Level Design Book — silhueta, leitura e telegraph de inimigos: https://book.leveldesignbook.com/process/combat/enemy
- Epic Games — variedade de infectados e composição de hordas em Back 4 Blood/World War Z: https://store.epicgames.com/news/the-delicious-brains-behind-back-4-blood-and-world-war-z-s-zombies?lang=pt

## 12. Decisões ainda abertas

- Visual final do protagonista e se a câmera terá mira livre ou assistência de mira.
- Escolha final entre escopeta de cano duplo e pump (ou ambas em fases diferentes).
- Quantidade máxima simultânea de inimigos e duração média de uma partida.
- Se haverá loja entre ondas, exploração livre entre ondas ou apenas pickups.
- Se o gritador entra no primeiro pacote de inimigos especiais.
- Direção musical: sem trilha constante, trilha ambiente discreta ou música dinâmica por onda.

**Regra de ouro:** priorizar jogo funcional e responsivo; adicionar complexidade visual e mecânica somente quando a build e o desempenho sustentarem.

## 13. Revisão de qualidade — mapa, personagens e combate

A apresentação procedural ainda é um protótipo, não o polimento final.

- **Mapa:** dar leitura às ruas, calçadas, praça, fachadas, árvores e pontos de referência sem apagar a identidade de Santa Helena do Vale.
- **Protagonista:** substituir a cápsula por um sobrevivente humano visível em terceira pessoa.
- **Inimigos:** o comum recebe variações de roupa e aparência; corredor, bruto e chefe precisam ter silhuetas, proporções e posturas distintas. Modelos finais exigirão malhas rigadas, texturas e animações dedicadas.
- **Combate:** ataques corpo a corpo devem ter antecipação e janela para escapar; dano não deve ocorrer por proximidade contínua. Usar breve invulnerabilidade contra dano simultâneo em cascata.
- **Tiros:** respeitar o retículo, remover assistência de mira agressiva e aplicar multiplicadores por região atingida.
- **Validação:** a build confirma compilação; alcance, dano, legibilidade, controles e desempenho ainda precisam de teste no Android.
