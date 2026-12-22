# Etapa 8.16 — candidata Production 1.0.36 com MxM 2.3.2

## Runtime QA concluído

Em 22/12/2026 foram executados dois clientes QA Windows 1.0.36, ambos no backend local isolado e WorldScene, com contas descartáveis locais. O bridge registrou `MxM active` para avatares locais e remotos. O MxM atuou no Animator visual; `PlayerController`, `CharacterController`, gravidade e snapshots v2 continuaram responsáveis pela posição física e rede; root motion permaneceu desligado.

O percurso QA automatizado pelo controlador real cobriu idle/parada, caminhada, corrida, mudança de direção e giros, subida/descida de rampa/plataforma temporária, queda e aterrissagem. Ambos os clientes transmitiram movimento e receberam o outro avatar. Telemetria de Y local/remoto variou aproximadamente 0,08–2,56–0,08 m nos dois lados. O erro máximo observado entre raiz remota e estado interpolado foi 0,345 m em A e 0,115 m em B durante o movimento; em repouso ambos terminaram em Y=0,08 m. A captura `Evidence/mxm-world-runtime-final.png` mostra o estado final no terreno plano. Isso é evidência de QA, não homologação Production.

Não foi executado neste ciclo um teste MxM específico entrando/conduzindo/saindo de veículo. Veículos mantêm o controlador existente; não alegar esse caso como runtime aprovado. Persistência de economia/PIX não foi modificada nem retestada nesta rodada.

## Build

- Projeto Unity original, Unity `6000.6.1f1`, Windows x64, Release (`BuildOptions.CompressWithLz4HC`, sem `Development`), resultado `Succeeded`.
- Saída local ignorada pelo Git: `Builds/Production/UnityProduction-1.0.36/Artigo33.exe`; build total reportado: 206.985.375 bytes.
- O build filter incluiu somente Login, Character Selection, Character Creation e WorldScene. Rampa/harness é opt-in e compilado apenas com `DEVELOPMENT_BUILD`/Editor; não está nas cenas oficiais.
- A verificação binária procurou localhost, endpoints e nomes QA/teste conhecidos e não encontrou correspondências. O builder validou o perfil Production `https://artigo33.onrender.com`, removeu temporariamente o recurso de endpoint Development e o restaurou depois.
- SHA-256 do executável e da árvore publicada deve ser calculado no empacotamento imutável; não foi publicado pacote nem catálogo Stable.

## Dependências/licença

MxM 2.3.2 e seus dados de demonstração foram importados localmente pelo proprietário. O dataset contém 195 clipes/65.897 poses; foi usado por retarget Humanoid em runtime, sem regeneração específica para o Avatar ARTIGO33. O pacote de terceiros e seus dados não foram adicionados ao Git. O binário Unity incorpora os dados usados pelo jogo; não se deve enviar o pacote ou fontes MxM como assets separados. A distribuição permanece condicionada à licença aplicável e à licença do usuário que publicou o jogo. [Asset Store MxM](https://assetstore.unity.com/packages/tools/animation/motion-matching-for-unity-145624), [Unity Asset Store EULA](https://unity.com/legal/as-terms).

## Publicação — bloqueada até Render confirmar v2

O backend `/world` exige protocolo v2; cliente Production 1.0.34/v1 não é compatível. `render.yaml` tem `autoDeployTrigger: off`. Removi do manifesto o `preDeployCommand` Prisma, porque a etapa proíbe migrations e nenhuma migration nova é necessária; assim este deploy não invoca `prisma migrate deploy`. O health público retorna apenas `{"status":"ok"}` e não revela SHA Live. Não assumir que o backend v2 está implantado. O deploy precisa ser realizado/confirmado no Render antes de atualizar Stable. Nenhuma migration foi iniciada e nenhum dado Production foi alterado.

Após o commit local, o proprietário deve usar Render Dashboard → serviço `artigo33-api` → **Manual Deploy** → **Deploy latest commit** (main) e informar quando o deploy estiver **Live**. Nenhuma migration será chamada neste deploy. Depois de Live, validar health e SHA, então empacotar/publicar 1.0.36 e atualizar Pages Stable assinado. A 1.0.34 permanece como artefato de rollback, mas não deve ser conectada ao backend v2-only.

Launcher 1.1.3, chave RSA e catálogos públicos não foram alterados. Retomada de download e atualização incremental ainda não foram comprovadas; não declarar distribuição aprovada.

## Atualização — correção dos braços e recompilação final

O teste QA posterior isolou a pose inadequada: a máscara MxM escrevia braços/cabeça e os parâmetros locomotores do Animator ARTIGO33 eram congelados quando MxM estava ativo. Foi aplicada `A33MxMLocomotion.mask` sem braços/cabeça e `BodyAnimation` continua atualizando `MoveX/MoveY/Speed/Sector`. `VehicleDriver` suspende o graph MxM durante entrada/uso/saída do veículo; o teste confirmou o retorno MxM ao sair. Detalhes e logs filtrados em `MxM-Arms-Vehicle-QA.md` e `Evidence/mxm-arms-qa-client-*-telemetry.txt`.

Build Release recompilada depois da correção: `Builds/Production/UnityProduction-1.0.36/Artigo33.exe`, quatro cenas oficiais, 207.001.194 bytes; SHA-256 do exe `07534CC5839D2C89C4FE45EC272C91B046FF3D64F14AB3F0A32221121E0FFFF2`. O builder usa `BuildOptions.CompressWithLz4HC` e falha se `BuildOptions.Development` estiver ativo. A busca encontrou apenas strings genéricas `localhost` dentro de `UnityPlayer.dll`/`mscorlib.dll`, não configurações/endpoint do cliente; `ApiConfig` validou o endpoint Production. Sem build QA, ramp scaffold, accounts ou nomes de QA na cena Release.

Resultado runtime de braços/veículos está documentado; não houve mudança ou teste de backend nesta correção. `origin/main` permanece no commit publicado `12efaf45b6402b28b531f648a3a29dbac74e69cc`, cujo Render deploy ainda deve ser confirmado. Não publicar Stable antes da confirmação v2 Live. Nenhuma migration ou alteração de dados Production.
