# Remessa VIP

Ranking mensal de clientes para o balcão de uma agência de envio de pacotes.

- **Telão** — monitor vertical virado para o cliente: "RANKING DE NOVEMBRO", Top 3 com
  prêmio, 4º ao 10º com pacotes e etiquetas, atualizado ao vivo.
- **Balcão** — monitor do atendente, no mesmo PC: lança "+200 pacotes para a Loja da
  Moda" em poucos segundos, só com o teclado.

C# / .NET 10 / WPF. Dados em JSON em `Documentos\RemessaVip\`.

**Situação:** Fases 0–4 com o código pronto (171 testes); falta usar um dia na loja.

- **Para usar:** [docs/manual-do-dono.md](docs/manual-do-dono.md).
- **Gerar o instalador para compartilhar:** `instalador/gerar-instalador.ps1` → `instalador/saida/RemessaVip-Setup-1.0.0.exe`
  (precisa do Inno Setup 6). Só o programa: `dotnet publish src/RemessaVip.App -c Release -o publicar/`.
Comece por [docs/00-LEIA-PRIMEIRO.md](docs/00-LEIA-PRIMEIRO.md).
