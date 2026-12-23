# Etapa 8.16 — escala visual do personagem — Production 1.0.38

Data: 22/12/2026

- Aplicada escala uniforme `0.9, 0.9, 0.9` na raiz do prefab compartilhado `A33CharacterVisual`. A instância visual é usada pelo personagem local e pelo template instanciado para remotos. Proporções e clips não foram alterados.
- A alteração fica na hierarquia visual; `PlayerController`, `CharacterController`, rede XYZ, origem física, câmera e prefabs de veículos não foram alterados. Não foi necessário mexer em collider ou assentos. MxM não foi reintroduzido.
- Production 1.0.38 compilada pelo projeto original, Windows x64 Release, quatro cenas oficiais, sem Development Build, 141.906.232 bytes. Smoke test: executável abriu, ficou ativo por 12 s e fechou normalmente. Sem autenticação.
- Publicação concluída em GitHub Release `game-1.0.38`; catálogo Stable aponta 1.0.38, Launcher continua 1.1.3. Manifestos e versão validados RSA-PSS/SHA-256; 180 entradas/175 blobs únicos, todos os tamanhos e digests conferidos. Download HTTPS de amostra validou SHA-256; Range retornou 206/65.536 bytes.
- URLs: [catálogo Stable](https://thiagoefestoo.github.io/artigo33-distribution/stable/game.json), [Release 1.0.38](https://github.com/thiagoefestoo/artigo33-distribution/releases/tag/game-1.0.38). Pages commit `bafd663`.
- Homologação visual de altura/pés e movimentos continua a cargo do proprietário pelo Launcher. A publicação não declara esses testes aprovados. Production 1.0.37 permanece publicada para rollback.
- Render permanece no SHA informado `577df79`; nenhum deploy, migration, alteração em Neon ou dado persistente.
