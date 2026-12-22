# Launcher 1.1.3 e distribuicao Stable — avaliacao 22/12/2026

## Estado verificado

- Git local: `main` em `3304fd8`, alinhado ao `origin/main` na verificacao. O worktree ja continha alteracoes do proprietario em `CityAccent.mat`, `UrbanConcrete.mat`, `Assets/Artigo33/Tests/Authentication.meta` e `Launcher/App/public.pem`; foram preservadas.
- Jogo Production 1.0.34: build existente preservada em `Builds/Production/UnityProduction-1.0.34`; esta tarefa nao recompila o jogo.
- Launcher: o codigo de distribuicao ainda declara `1.1.0` em `Launcher/App/Artigo33.Launcher.csproj`, portanto nao se deve chamar qualquer artefato local de 1.1.2/1.1.3 sem verificar a versao do executavel. O instalador depende de Inno Setup; a versao oficial anterior nao foi localizada aqui.
- `Launcher/App/origin.txt` continua vazio. `Launcher/App/public.pem` e um arquivo local nao rastreado, invalido para o Publisher; nao foi lido no relatorio nem alterado.
- A chave privada Stable anterior nao foi localizada nos caminhos locais pesquisados. Isso nao prova que esteja ausente de cofres ou backups externos.
- Produzir Launcher 1.1.3 exige uma URL de origem permanente e a nova chave privada criptografada criada localmente. O proprietario autorizou a rotacao e informou que usara uma origem HTTPS existente, mas ainda nao forneceu a URL.

## GitHub Releases

O projeto GitHub usado como `origin` nao deve ser tornado publico para esta distribuicao. Uma consulta anonima a pagina do repositorio mostrou apenas a apresentacao de repositorio vazio; isso nao basta para determinar com seguranca a visibilidade/configuracao que o proprietario ve autenticado. A conta autenticada localmente nao foi consultada por uma ferramenta GitHub.

GitHub Releases permite ate 1000 assets por release e exige que cada asset tenha menos de 2 GiB; a documentacao informa que nao ha limite total de tamanho de release nem de banda. O pacote Unity 1.0.34 tem cerca de 42,8 MB em seis arquivos no diretorio atual, abaixo do limite por arquivo. [GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)

O Publisher/Launcher existente nao consome diretamente os assets de um Release: ele espera `stable/game.json`, `stable/launcher.json`, `stable/releases/<channel>/<version>.json` e `stable/blobs/<SHA256>`. Os downloads usam `origin/stable/blobs/<SHA256>`, com retomada por HTTP Range. GitHub Releases fornece URLs com tag e nome de asset, nao essa arvore mutavel. Portanto, Releases isoladamente nao e compativel com o formato atual. Uma integracao exigiria adaptar Publisher/Launcher para URLs imutaveis de assets e um indice Stable mutavel, ou hospedar a arvore do Publisher numa origem estatica HTTPS existente. Downloads privados nao servem para o Launcher anonimo atual.

Foi autorizada a avaliacao de um repositorio de distribuicao dedicado e publico, sem tornar publico o repositorio do codigo. Ainda falta o nome/URL e a autorizacao para criar ou publicar nele. Um repositorio publico disponibilizaria os binarios a qualquer pessoa; isso nao muda a allowlist do backend, mas revela os instaladores e o jogo para download.

## Fluxo seguro de troca da chave

1. Confirmar a URL HTTPS raiz permanente (barra final; sem credenciais, query ou fragmento). O host precisa entregar a arvore `stable/` e suportar Range para blobs.
2. Definir com o proprietario um repositorio de distribuicao publico, se esse for o host autorizado. Nao criar ou publicar repositorio remoto sem sua autorizacao explicita.
3. Gerar RSA 3072 em diretório local protegido fora do Git e do conteudo servido. O Publisher solicita a senha sem eco e grava `private.pem` criptografado e `public.pem`; guardar a senha e a chave em locais de recuperacao separados. Nao copiar a chave privada para o Launcher.
4. Compilar Launcher 1.1.3 incorporando a nova chave publica e a URL, sem mudar tema ou verificacoes RSA-PSS/SHA-256. Como o binario antigo confia em outra chave, instalar 1.1.3 requer bootstrap manual confiavel; nao existe atualizacao autoassinada transparente da raiz de confianca perdida. Authenticode so pode ser usado se houver certificado de assinatura disponivel; sua ausencia nao substitui a assinatura RSA dos catalogos.
5. Empacotar a build Production 1.0.34 existente (sem `DefaultCompany`/dados runtime), validar manifesto, assinatura e hashes, carregar blobs e release imutaveis, e atualizar `stable/game.json` por ultimo.
6. Validar GET anonimo, TLS, Range (206), assinaturas, hashes, instalacao/atualizacao/reparacao e rejeicao de arquivo adulterado. Nao apontar o Launcher 1.1.2 para uma chave nova.

Comando local de geracao (executar no projeto, com pasta protegida fornecida pelo proprietario; a senha sera digitada no console e nao deve ser enviada no chat):

```powershell
dotnet run --project Launcher/Publisher -c Release -- keygen $KeyDirectory
```

O Publisher exige senha com ao menos 16 caracteres e confirmacao. O comando falha se arquivos ja existirem, para evitar sobrescrita.

## Etapa 8.15 — proposta para avaliacao, nao autorizada para implementacao

Titulo registrado: **Auditoria e integracao economica**. O roteiro abaixo e uma proposta tecnica baseada nos sistemas existentes, nao substitui a definicao/aprovacao do proprietario.

### Escopo proposto

1. **Mapa de valores e autoridade:** documentar a fonte canonica do saldo do personagem, diferenciar carteira de saldo bancario onde o schema realmente fizer essa distincao e mapear os endpoints de banco/PIX, compras/vendas, trades, drops e armazenamento. Confirmar que o cliente apenas solicita operacoes e recebe estado confirmado pelo servidor.
2. **Ledger e reconciliacao:** auditar identificadores, sinais debito/credito, precisao monetaria, timestamps, idempotency keys, estados de operacao e relacoes entre ledger, saldo, inventario, estoque e armazenamento. Definir invariantes sem presumir que tabelas distintas usam o mesmo modelo.
3. **Conservacao de itens e moeda:** reconciliar transferencias de loja, trade, drop/recolhimento e deposito/retirada por transacao; revisar concorrencia, locks, estados de item reservado/equipado e comportamento em timeout/desconexao. Especificar verificacoes read-only para detectar duplicidade, saldo negativo e divergencia de quantidade.
4. **QA PostgreSQL:** criar auditorias nao destrutivas com dados isolados ja suportados pelo projeto; testar retries, concorrencia e rollback. Nao usar contas reais de Production para testes destrutivos. Registrar lacunas multiplayer separadamente de resultados locais.
5. **Seguranca e operacao:** rever autorizacao por personagem, limites, abuso/rate limit, logs sem tokens, rastreabilidade de negociacao e compras, e processo de suporte/auditoria sem painel novo nesta etapa.
6. **Integracao futura:** registrar contratos para bancos, salarios, empregos, estoques empresariais, classe Empresario, fornecedores e organizacoes como dependencias futuras; nao implementa-los dentro da 8.15 sem escopo autorizado.
7. **Saida esperada:** relatorio de invariantes e fluxos, matriz de operacoes transacionais, findings priorizados, testes de regressao reproduziveis e recomendacao de migrations apenas se uma lacuna real for demonstrada. Nenhuma migration de producao e presumida.

### Fora de escopo da proposta

Nao adicionar taxas, impostos, salarios, classe Empresario, mercado global ou novas mecanicas. Nao alterar Production, saldos reais ou historicos antes de uma aprovacao e plano de recuperacao especificos.

## Atualizacao de implementacao — 22/12/2026

- O repositorio `thiagoefestoo/artigo33-distribution` ja existia e foi confirmado via API como publico. A credencial GitHub local possui permissao administrativa. Contem somente README no branch main; nao foi alterada a visibilidade do repositorio do codigo.
- GitHub Pages esta configurado em `main:/`; a raiz `https://thiagoefestoo.github.io/artigo33-distribution/` respondeu HTTP 200. Catalogos ainda nao foram enviados.
- Publisher e Launcher foram adaptados: manifesto RSA agora pode conter a base HTTPS dos assets; launcher segue ate cinco redirecionamentos HTTPS, restritos a `github.com` e `*.githubusercontent.com`, preserva Range e valida tamanho/SHA-256 apos download. Campos ausentes permanecem compativeis com manifests anteriores.
- `Launcher/Publish-GitHubRelease.ps1` foi criado para enviar blobs com nome SHA-256 a um Release por produto/versao, autenticar pelo Git Credential Manager sem gravar token e recusar conteudo divergente. O script passou pela verificacao sintatica.
- Compilacoes Release de Publisher e Launcher passaram com 0 erros e 0 avisos. Inno Setup 6.7.3 gratuito foi instalado em escopo de usuario. O projeto do Launcher declara 1.1.3.
- Build staging Production 1.0.34: 180 arquivos, 141.688.172 bytes, excluindo checksum local, dados runtime e pasta Unity de backup. Busca em 11 arquivos textuais nao encontrou padroes de segredos. A licenca MIT MotionMatchingByDreaw foi incluida em `ThirdPartyNotices/MotionMatchingByDreaw-LICENSE.txt`. A build original nao foi alterada.
- Limite Releases: <2 GiB por asset, ate 1000 assets por release, sem limite documentado de banda. Pages: site ate 1 GB, soft bandwidth 100 GB/mes e elegibilidade gratuita em repo publico; a documentacao restringe hospedagem gratuita de negocios/SaaS e transacoes. O catalogo nao recebe credenciais/pagamentos, mas o uso futuro comercial do jogo deve ser reavaliado conforme os termos. [GitHub Pages: elegibilidade e estrutura](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages), [limites/termos](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits), [limites de Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases).

## Bloqueios atuais

- Nao ha arquivos de chave em `%LOCALAPPDATA%\\Artigo33\\Signing\\Stable-Launcher-1.1.3`. A janela interativa de geracao nao permaneceu aberta. O proprietario precisa executar no PowerShell local:

  ```powershell
  dotnet run --project C:\Users\TH\Documents\unity\artigo33\Artigo33\Launcher\Publisher -c Release -- keygen $env:LOCALAPPDATA\Artigo33\Signing\Stable-Launcher-1.1.3
  ```

  Digite e confirme no prompt uma senha de pelo menos 16 caracteres. A senha nao e exibida nem deve ser enviada no chat. O diretório de chave tem ACL restrita ao usuario atual e SYSTEM; guardar backup criptografado e senha em locais separados.
- Sem a chave, nao e possivel assinar catalogos/manifests, criar o Launcher 1.1.3 funcional, validar o jogo, gerar o instalador ou publicar assets. Nenhum pacote Stable foi enviado.
- Pages respondeu HTTP 200 na raiz, mas `/stable/game.json` ainda nao existe. Sem index Stable nao ha instalacao/atualizacao pelo Launcher para validar.
- Build/teste funcional do Launcher, instalacao isolada, integridade adulterada e retomada de Range ainda pendentes da chave e da publicacao.
- Nenhuma alteracao foi feita em Neon, Render, build original 1.0.34, materiais preexistentes ou arquivo nao rastreado `Launcher/App/public.pem`.

## Estado corrente apos autorizacao de distribuicao

Os bloqueios registrados acima foram atualizados assim: a chave agora existe localmente (2665 bytes criptografados/624 bytes publicos, ACL protegida); o Launcher 1.1.3 e o instalador estao compilados. A origem Pages respondeu 200. O par RSA ainda precisa ser confirmado pelo prompt interativo, e os manifests ainda nao foram gerados/publicados.

Para finalizar sem enviar a senha pelo chat, execute num PowerShell visivel:

```powershell
powershell -NoExit -ExecutionPolicy Bypass -File C:\Users\TH\Documents\unity\artigo33\Artigo33\Builds\Create-StableManifests.ps1
```

Digite a mesma senha da chave nos tres prompts protegidos (`key-check`, `pack game`, `pack launcher`). Depois deste passo, o agente pode enviar assets por GitHub Releases e publicar os catalogos no branch Pages. A build do instalador nao foi Authenticode-assinada (nenhum certificado disponivel); manifests assinados RSA-PSS/SHA-256 permanecem obrigatorios.
