# 05 — Dados

## Onde ficam

```
Documentos\RemessaVip\
├── config.json              configurações (monitor, prêmios, frase…)
├── clientes.json            cadastro de clientes (vale para todos os meses)
├── meses\
│   ├── 2026-11.json         lançamentos da competência
│   └── 2026-12.json
├── exportacoes\             CSVs de resultado final (RN-33)
└── backup\
    └── 2026-11-26\          cópia de tudo, 1x por dia na primeira gravação do dia
```

Pasta em **Documentos** (não em AppData) de propósito: o dono acha, copia para um
pendrive e abre no Bloco de Notas se precisar. O caminho real é resolvido com
`Environment.GetFolderPath(SpecialFolder.MyDocuments)`.

## Regras de arquivo

- UTF-8, indentado, nomes de propriedade em camelCase pt-BR sem acento.
- Gravação atômica: escreve `arquivo.tmp` e troca com `File.Move(..., overwrite: true)` (`INV-06`).
- Todo arquivo tem `"versao": 1` para permitir migração futura.
- **Editar à mão só com o app fechado.** Ao abrir, o app valida tudo; se algo estiver
  inválido, diz o arquivo e o problema em português e oferece restaurar o backup.
- Backup diário mantém 60 dias; os mais antigos são apagados.
- Datas em ISO 8601 com fuso: `2026-11-25T19:47:00-03:00`.

## Formatos

Exemplos completos em [exemplos/](exemplos/).

### `clientes.json`

```json
{
  "versao": 1,
  "clientes": [
    { "id": "3f1c…", "nomeExibicao": "Loja da Moda", "ativo": true, "observacao": "" }
  ]
}
```

### `meses/2026-11.json`

```json
{
  "versao": 1,
  "competencia": "2026-11",
  "encerrada": false,
  "lancamentos": [
    { "id": "a1…", "clienteId": "3f1c…", "pacotes": 200,
      "dataHora": "2026-11-25T19:47:00-03:00", "cancelado": false, "canceladoEm": null }
  ],
  "resultadoFinal": null
}
```

Enquanto o mês está aberto, o total de cada cliente **não** é gravado: é calculado
(`INV-01`) e `resultadoFinal` é `null`.

Ao encerrar (RN-02, RN-33), o app grava `"encerrada": true` e congela o resultado com
a configuração daquele momento (`INV-08`). Só `entregueEm` pode mudar depois (RN-34):

```json
  "encerrada": true,
  "resultadoFinal": {
    "encerradoEm": "2026-12-01T00:00:12-03:00",
    "regraEtiquetas": { "top3": "centena", "demais": "centena" },
    "premiados": [
      { "posicao": 1, "clienteId": "3f1c…", "nomeExibicao": "Loja da Moda",
        "pacotes": 5178, "etiquetas": 5100, "sacos": 1000, "entregueEm": null }
    ]
  }
```

O `nomeExibicao` é copiado no congelamento para a tela "Campeões" (RN-26) e o CSV não
dependerem do cadastro; renomear o cliente depois não muda o resultado histórico.

### `config.json`

```json
{
  "versao": 1,
  "telao": { "monitor": "\\\\.\\DISPLAY2", "abrirAoIniciar": true },
  "premios": {
    "etiquetas": { "top3": "centena", "demais": "centena" },
    "sacosPorPosicao": [1000, 700, 500]
  },
  "fraseRodape": "Seu resultado constrói nossa parceria. Continue evoluindo!",
  "mostrarLinhaDeCorte": true,
  "diasCampeoesMesAnterior": 3,
  "iniciarComWindows": true
}
```

Modos de etiquetas: `"centena"` (arredonda para baixo na centena) ou `"exato"` (RN-30).

`sacosPorPosicao` (aqui) e `sacos` (no resultado congelado do mês) são os **envelopes de
segurança** (RN-31). O prêmio se chamava "sacos de segurança" até 11/2026; as chaves ficaram
com o nome antigo para os arquivos já gravados continuarem abrindo sem conversão.

### Exportação CSV (RN-33, RN-34)

`exportacoes/resultado-2026-11.csv`, separador `;` e UTF-8 com BOM (abre direto no
Excel em pt-BR):

```
Posicao;Cliente;Pacotes;Etiquetas;Envelopes;EntregueEm
1;Loja da Moda;5178;5100;1000;02/12/2026
```

## Volume esperado

~50 clientes, ~20 lançamentos/dia, ~600/mês → arquivo de mês com < 150 KB. Ler e
gravar o arquivo inteiro a cada lançamento é aceitável; não otimizar.
