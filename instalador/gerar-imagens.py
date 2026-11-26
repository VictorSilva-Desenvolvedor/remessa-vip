"""Gera o ícone do Remessa VIP e as imagens do assistente de instalação.

Identidade da loja Jasmine Dresses: cabide dourado com vestido de pétalas rosa (o mesmo desenho do
Telão, Telao/LogoJasmine.xaml, e do Balcão, Tema.xaml "SimboloJasmine") sobre verde-oliva (ícone) ou
grafite (assistente, como o Balcão).
Uso: python -I instalador/gerar-imagens.py   (da raiz do repositório; precisa de Pillow e das fontes do Windows)
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RAIZ = Path(__file__).resolve().parent.parent
SAIDA_ICONE = RAIZ / "src" / "RemessaVip.App" / "Recursos" / "RemessaVip.ico"
SAIDA_INSTALADOR = RAIZ / "instalador"

GRAFITE = (15, 15, 17)
OLIVA_CLARO = (74, 88, 46)
OLIVA_ESCURO = (37, 45, 22)
OURO = (235, 187, 74)
OURO_ESCURO = (184, 134, 42)
CREME = (255, 243, 214)
TEXTO = (238, 235, 228)
TEXTO_SUAVE = (167, 161, 150)
PETALA_CLARA = (247, 185, 177)
PETALA_ESCURA = (229, 140, 132)

# Símbolo em coordenadas 0..112 x 0..136 (as mesmas de LogoJasmine.xaml).
CINTURA = (56, 76)
PETALA = [((0, 0), (8, 12), (10, 40), (0, 58)), ((0, 58), (-10, 40), (-8, 12), (0, 0))]
ANGULOS_DA_SAIA = [(46, 0.8), (-46, 0.8), (30, 0.9), (-30, 0.9), (15, 1.0), (-15, 1.0), (0, 1.0)]
CORPETE = [
    ([((56, 76), (47, 66), (39, 56), (36, 44)), ((36, 44), (47, 48), (55, 58), (56, 76))], 1.0),
    ([((56, 76), (65, 66), (73, 56), (76, 44)), ((76, 44), (65, 48), (57, 58), (56, 76))], 1.0),
    ([((56, 72), (51, 62), (52, 54), (56, 47)), ((56, 47), (60, 54), (61, 62), (56, 72))], 0.85),
]
CABIDE = [
    [((56, 30), (56, 27), (56, 25), (56, 22)), ((56, 22), (56, 16), (63, 15), (63, 9)),
     ((63, 9), (63, 3), (58, 0), (54, 1)), ((54, 1), (50, 2), (48, 5), (49, 8))],
    [((56, 30), (44, 32), (30, 36), (18, 46)), ((18, 46), (13, 50), (15, 56), (21, 53))],
    [((56, 30), (68, 32), (82, 36), (94, 46)), ((94, 46), (99, 50), (97, 56), (91, 53))],
]


def bezier(curva, passos=24):
    (x0, y0), (x1, y1), (x2, y2), (x3, y3) = curva
    pontos = []
    for i in range(passos + 1):
        t = i / passos
        u = 1 - t
        pontos.append((u**3 * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t**3 * x3,
                       u**3 * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t**3 * y3))
    return pontos


def girar(ponto, graus):
    """Como RotateTransform do WPF (y para baixo: ângulo positivo gira no sentido horário)."""
    r = math.radians(graus)
    x, y = ponto
    return (x * math.cos(r) - y * math.sin(r) + CINTURA[0], x * math.sin(r) + y * math.cos(r) + CINTURA[1])


def degrade_vertical(tamanho, cima, baixo):
    img = Image.new("RGB", tamanho)
    d = ImageDraw.Draw(img)
    for y in range(tamanho[1]):
        t = y / max(tamanho[1] - 1, 1)
        d.line([(0, y), (tamanho[0], y)], fill=tuple(round(cima[i] + (baixo[i] - cima[i]) * t) for i in range(3)))
    return img


def simbolo(img: Image.Image, x: float, y: float, altura: float, traco_minimo: float = 1.0) -> None:
    """Desenha o cabide com o vestido com o canto superior esquerdo em (x, y). Desenha 4× maior e reduz (antisserrilhado)."""
    escala = altura / 136
    sobre = 4
    largura_px, altura_px = int(112 * escala * sobre) + 8, int(136 * escala * sobre) + 8
    camada = Image.new("RGBA", (largura_px, altura_px), (0, 0, 0, 0))
    d = ImageDraw.Draw(camada)

    def p(pt):
        return (pt[0] * escala * sobre + 4, pt[1] * escala * sobre + 4)

    petalas = degrade_vertical((largura_px, altura_px), PETALA_CLARA, PETALA_ESCURA)
    for angulo, opacidade in ANGULOS_DA_SAIA:
        mascara = Image.new("L", camada.size, 0)
        contorno = [p(girar(pt, angulo)) for curva in PETALA for pt in bezier(curva)]
        ImageDraw.Draw(mascara).polygon(contorno, fill=round(255 * opacidade))
        camada.paste(petalas, (0, 0), mascara)
        d.line(contorno + [contorno[0]], fill=OURO_ESCURO + (200,), width=max(1, round(1.2 * escala * sobre)))
    for curvas, opacidade in CORPETE:
        mascara = Image.new("L", camada.size, 0)
        ImageDraw.Draw(mascara).polygon([p(pt) for curva in curvas for pt in bezier(curva)], fill=round(255 * opacidade))
        camada.paste(petalas, (0, 0), mascara)
    grossura = max(traco_minimo * sobre, 3.5 * escala * sobre)
    for curvas in CABIDE:
        linha = [p(pt) for curva in curvas for pt in bezier(curva)]
        d.line(linha, fill=OURO + (255,), width=round(grossura), joint="curve")
        for ponta in (linha[0], linha[-1]):
            r = grossura / 2
            d.ellipse((ponta[0] - r, ponta[1] - r, ponta[0] + r, ponta[1] + r), fill=OURO + (255,))

    reduzida = camada.resize((camada.width // sobre, camada.height // sobre), Image.LANCZOS)
    img.paste(reduzida, (round(x - 1), round(y - 1)), reduzida)


def icone(lado: int) -> Image.Image:
    """Ícone do programa: o símbolo sobre verde-oliva (a cor da fachada), cantos arredondados."""
    fundo = degrade_vertical((lado, lado), OLIVA_CLARO, OLIVA_ESCURO).convert("RGBA")
    mascara = Image.new("L", (lado * 4, lado * 4), 0)
    ImageDraw.Draw(mascara).rounded_rectangle((0, 0, lado * 4 - 1, lado * 4 - 1), radius=lado * 4 * 0.22, fill=255)
    fundo.putalpha(mascara.resize((lado, lado), Image.LANCZOS))
    altura = lado * 0.86
    # Em 16–24 px o traço do cabide precisa de pelo menos ~1,3 px para não sumir.
    simbolo(fundo, (lado - altura * 112 / 136) / 2, lado * 0.07, altura, traco_minimo=1.3 if lado <= 32 else 1.0)
    return fundo


def fonte(nome: str, tamanho: int, variacao: str | None = None) -> ImageFont.FreeTypeFont:
    try:
        f = ImageFont.truetype(nome, tamanho)
        if variacao:
            try:
                f.set_variation_by_name(variacao)
            except (OSError, ValueError):
                pass
        return f
    except OSError:
        return ImageFont.truetype("segoeui.ttf", tamanho)


def centralizado(d: ImageDraw.ImageDraw, largura: int, y: float, texto: str, f, cor) -> None:
    caixa = d.textbbox((0, 0), texto, font=f)
    d.text(((largura - (caixa[2] - caixa[0])) / 2 - caixa[0], y), texto, font=f, fill=cor)


def imagem_lateral(largura: int, altura: int) -> Image.Image:
    """Imagem da esquerda das páginas de boas-vindas e de conclusão: grafite com brilho oliva no alto."""
    img = Image.new("RGB", (largura, altura), GRAFITE)
    d = ImageDraw.Draw(img)
    for i in range(altura):
        t = max(0.0, 0.55 - i / altura) / 0.55
        d.line([(0, i), (largura, i)], fill=tuple(round(GRAFITE[c] + (OLIVA_ESCURO[c] - GRAFITE[c]) * t) for c in range(3)))
    altura_simbolo = altura * 0.27
    simbolo(img, (largura - altura_simbolo * 112 / 136) / 2, altura * 0.11, altura_simbolo)
    gabriola = fonte("Gabriola.ttf", int(largura * 0.2))
    centralizado(d, largura, altura * 0.37, "Jasmine", gabriola, CREME)
    centralizado(d, largura, altura * 0.455, "Dresses", fonte("Gabriola.ttf", int(largura * 0.14)), CREME)
    d.line([(largura * 0.25, altura * 0.58), (largura * 0.75, altura * 0.58)], fill=OURO_ESCURO, width=2)
    centralizado(d, largura, altura * 0.61, "REMESSA VIP", fonte("bahnschrift.ttf", int(largura * 0.1), "SemiBold Condensed"), OURO)
    centralizado(d, largura, altura * 0.68, "Ranking do mês", fonte("bahnschrift.ttf", int(largura * 0.065), "Regular"), TEXTO_SUAVE)
    return img


def imagem_pequena(lado: int) -> Image.Image:
    img = Image.new("RGB", (lado, lado), GRAFITE)
    altura = lado * 0.86
    simbolo(img, (lado - altura * 112 / 136) / 2, lado * 0.07, altura)
    return img


def main() -> None:
    SAIDA_ICONE.parent.mkdir(parents=True, exist_ok=True)
    tamanhos = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    icone(256).save(SAIDA_ICONE, format="ICO", sizes=[(t, t) for t in tamanhos],
                    append_images=[icone(t) for t in tamanhos[:-1]])
    icone(256).save(SAIDA_INSTALADOR / "icone-256.png")

    # Imagens do assistente em 250% (o Inno Setup reduz para a escala da tela).
    imagem_lateral(410, 797).save(SAIDA_INSTALADOR / "assistente-lateral.bmp")
    imagem_pequena(138).save(SAIDA_INSTALADOR / "assistente-pequena.bmp")
    print("ok:", SAIDA_ICONE, SAIDA_INSTALADOR)


if __name__ == "__main__":
    main()
