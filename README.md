# Remessa VIP

Ranking mensal de clientes para o balcão de uma agência de envio de pacotes.

- **Telão** — monitor vertical virado para o cliente: "RANKING DE NOVEMBRO", Top 15 com
  fundo animado e a marca da loja; Top 3 com prêmio, 4º ao 10º com pacotes e etiquetas,
  atualizado ao vivo.
- **Balcão** — monitor do atendente, no mesmo PC: lança "+200 pacotes para a Loja da
  Moda" em poucos segundos, só com o teclado.

## Baixar

**[⬇ Baixar o instalador (RemessaVip-Setup-1.2.0.exe, 42 MB)](https://github.com/VictorSilva-Desenvolvedor/remessa-vip/releases/download/v1.2.0/RemessaVip-Setup-1.2.0.exe)**
— Windows 10/11, sem precisar instalar mais nada. Notas da versão em
[Releases](https://github.com/VictorSilva-Desenvolvedor/remessa-vip/releases/latest).

Se o Windows mostrar "O Windows protegeu o computador", clique em **Mais informações →
Executar assim mesmo** (o instalador não tem assinatura digital paga).

## Sobre o projeto

C# / .NET 10 / WPF. Dados em JSON em `Documentos\RemessaVip\`.

**Situação:** Fases 0–6 entregues (182 testes); versão 1.2.0 publicada.

- **Para usar:** [docs/manual-do-dono.md](docs/manual-do-dono.md).
- **Gerar o instalador para compartilhar:** `instalador/gerar-instalador.ps1` → `instalador/saida/RemessaVip-Setup-<versão>.exe`
  (precisa do Inno Setup 6). Só o programa: `dotnet publish src/RemessaVip.App -c Release -o publicar/`.
Comece por [docs/00-LEIA-PRIMEIRO.md](docs/00-LEIA-PRIMEIRO.md).
