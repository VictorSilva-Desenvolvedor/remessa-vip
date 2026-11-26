"""Gera o ícone do Remessa VIP e as imagens do assistente de instalação.

Mesma identidade do Balcão/Telão: grafite, coroa e texto dourados (Tema.xaml, TemaTelao.xaml).
Uso: python -I instalador/gerar-imagens.py   (da raiz do repositório; precisa de Pillow)
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RAIZ = Path(__file__).resolve().parent.parent
SAIDA_ICONE = RAIZ / "src" / "RemessaVip.App" / "Recursos" / "RemessaVip.ico"
SAIDA_INSTALADOR = RAIZ / "instalador"

GRAFITE = (15, 15, 17)
GRAFITE_CLARO = (31, 31, 35)
OURO_CLARO = (255, 230, 166)
OURO = (232, 184, 76)
OURO_ESCURO = (184, 134, 42)
TEXTO = (238, 235, 228)
TEXTO_SUAVE = (167, 161, 150)

# Coroa do Tema (Geometry "Coroa"), em coordenadas 0..120 x 0..82.
COROA = [(0, 62), (8, 12), (34, 38), (60, 0), (86, 38), (112, 12), (120, 62)]
BASE = (4, 70, 116, 82)


def degrade_ouro(largura: int, altura: int) -> Image.Image:
    """Degradê vertical dourado (claro → ouro → escuro), como OuroGradiente."""
    img = Image.new("RGB", (largura, altura))
    pixels = img.load()
    for y in range(altura):
        t = y / max(altura - 1, 1)
        if t < 0.6:
            a, b, f = OURO_CLARO, OURO, t / 0.6
        else:
            a, b, f = OURO, OURO_ESCURO, (t - 0.6) / 0.4
        cor = tuple(round(a[i] + (b[i] - a[i]) * f) for i in range(3))
        for x in range(largura):
            pixels[x, y] = cor
    return img


def coroa(img: Image.Image, x: float, y: float, largura: float) -> None:
    """Desenha a coroa dourada com o canto superior esquerdo em (x, y)."""
    escala = largura / 120
    altura = int(82 * escala) + 2
    mascara = Image.new("L", img.size, 0)
    desenho = ImageDraw.Draw(mascara)
    desenho.polygon([(x + px * escala, y + py * escala) for px, py in COROA], fill=255)
    bx0, by0, bx1, by1 = BASE
    desenho.rounded_rectangle(
        (x + bx0 * escala, y + by0 * escala, x + bx1 * escala, y + by1 * escala),
        radius=max(1, 2 * escala), fill=255)
    ouro = degrade_ouro(img.width, img.height)
    faixa = Image.new("RGB", img.size)
    faixa.paste(ouro.crop((0, 0, img.width, img.height)))
    # O degradê acompanha a altura da coroa, não a da imagem.
    ouro_coroa = degrade_ouro(img.width, altura).resize((img.width, altura))
    faixa.paste(ouro_coroa, (0, int(y)))
    img.paste(faixa, (0, 0), mascara)


def icone(lado: int) -> Image.Image:
    img = Image.new("RGBA", (lado, lado), (0, 0, 0, 0))
    fundo = ImageDraw.Draw(img)
    raio = lado * 0.22
    fundo.rounded_rectangle((0, 0, lado - 1, lado - 1), radius=raio, fill=GRAFITE + (255,),
                            outline=OURO_ESCURO + (255,), width=max(1, lado // 32))
    rgb = img.convert("RGB")
    largura = lado * 0.66
    coroa(rgb, (lado - largura) / 2, lado * 0.27, largura)
    rgb.putalpha(img.getchannel("A"))
    return rgb


def fonte(tamanho: int, negrito: bool = True) -> ImageFont.FreeTypeFont:
    for nome in (["bahnschrift.ttf"] if not negrito else ["bahnschrift.ttf"]) + ["segoeuib.ttf", "arialbd.ttf"]:
        try:
            f = ImageFont.truetype(nome, tamanho)
            if nome == "bahnschrift.ttf":
                # Bahnschrift é variável: escolhe a instância nomeada mais próxima.
                try:
                    f.set_variation_by_name("SemiBold Condensed" if negrito else "Regular")
                except (OSError, ValueError):
                    pass
            return f
        except OSError:
            continue
    return ImageFont.load_default()


def imagem_lateral(largura: int, altura: int) -> Image.Image:
    """Imagem da esquerda das páginas de boas-vindas e de conclusão."""
    img = Image.new("RGB", (largura, altura), GRAFITE)
    d = ImageDraw.Draw(img)
    for i in range(altura):  # brilho dourado discreto no alto, como o fundo do Telão
        t = i / altura
        cor = tuple(round(GRAFITE[c] + (42 - GRAFITE[c]) * max(0.0, 0.5 - t) * 0.9) for c in range(3))
        d.line([(0, i), (largura, i)], fill=cor)
    largura_coroa = largura * 0.42
    coroa(img, (largura - largura_coroa) / 2, altura * 0.2, largura_coroa)
    f_marca = fonte(int(largura * 0.15))
    f_sub = fonte(int(largura * 0.07), negrito=False)
    for texto, f, cor, y in (("REMESSA", f_marca, TEXTO, 0.38), ("VIP", f_marca, OURO, 0.47),
                             ("Ranking do mês", f_sub, TEXTO_SUAVE, 0.585)):
        caixa = d.textbbox((0, 0), texto, font=f)
        d.text(((largura - (caixa[2] - caixa[0])) / 2, altura * y), texto, font=f, fill=cor)
    d.line([(largura * 0.25, altura * 0.65), (largura * 0.75, altura * 0.65)], fill=OURO_ESCURO, width=2)
    return img


def imagem_pequena(lado: int) -> Image.Image:
    img = Image.new("RGB", (lado, lado), GRAFITE)
    largura = lado * 0.74
    coroa(img, (lado - largura) / 2, lado * 0.25, largura)
    return img


def main() -> None:
    SAIDA_ICONE.parent.mkdir(parents=True, exist_ok=True)
    tamanhos = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    grande = icone(256)
    grande.save(SAIDA_ICONE, format="ICO", sizes=[(t, t) for t in tamanhos],
                append_images=[icone(t) for t in tamanhos[:-1]])
    icone(256).save(SAIDA_INSTALADOR / "icone-256.png")

    # Imagens do assistente em 250% (o Inno Setup reduz para a escala da tela).
    imagem_lateral(410, 797).save(SAIDA_INSTALADOR / "assistente-lateral.bmp")
    imagem_pequena(138).save(SAIDA_INSTALADOR / "assistente-pequena.bmp")
    print("ok:", SAIDA_ICONE, SAIDA_INSTALADOR)


if __name__ == "__main__":
    main()
