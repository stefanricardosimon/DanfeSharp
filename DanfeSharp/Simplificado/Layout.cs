using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DanfeSharp.Graphics;
using org.pdfclown.documents.contents.xObjects;
using QRCoder;

namespace DanfeSharp.Simplificado
{
    /// <summary>
    /// Item de um leiaute linear (de cima para baixo) com largura definida pelo papel e altura calculada pelo conteúdo,
    /// usado pelos formatos simplificados, que podem ser impressos em bobina.
    /// </summary>
    internal abstract class ItemLayout
    {
        /// <summary>
        /// Altura ocupada pelo item na largura informada, em mm.
        /// </summary>
        public abstract float MedirAltura(float largura);

        /// <summary>
        /// Desenha o item a partir do canto superior esquerdo informado.
        /// </summary>
        public abstract void Desenhar(Gfx gfx, float x, float y, float largura);
    }

    /// <summary>
    /// Trecho de texto com uma fonte.
    /// </summary>
    internal class Trecho
    {
        public string Texto { get; }
        public Fonte Fonte { get; }

        public Trecho(string texto, Fonte fonte)
        {
            Texto = texto ?? string.Empty;
            Fonte = fonte ?? throw new ArgumentNullException(nameof(fonte));
        }
    }

    /// <summary>
    /// Texto com quebra de linha automática por palavra e trechos em fontes diferentes (ex.: título em negrito seguido do valor).
    /// </summary>
    internal class TextoLayout : ItemLayout
    {
        private class Palavra
        {
            public string Texto;
            public Fonte Fonte;
            public float Largura;
            public bool Espaco;
        }

        private class Linha
        {
            public List<Palavra> Palavras = new List<Palavra>();
            public float Altura;

            public float Largura => Palavras.Sum(x => x.Largura);
        }

        private readonly List<Trecho> _Trechos;
        private float _LarguraCalculada = -1;
        private List<Linha> _Linhas;

        public AlinhamentoHorizontal Alinhamento { get; set; }

        public TextoLayout(AlinhamentoHorizontal alinhamento, params Trecho[] trechos)
        {
            _Trechos = trechos.Where(x => x != null).ToList();
            if (_Trechos.Count == 0) throw new ArgumentException("Informe ao menos um trecho.", nameof(trechos));
            Alinhamento = alinhamento;
        }

        public TextoLayout(string texto, Fonte fonte, AlinhamentoHorizontal alinhamento = AlinhamentoHorizontal.Esquerda)
            : this(alinhamento, new Trecho(texto, fonte))
        {
        }

        /// <summary>
        /// Largura do texto sem quebras automáticas (a maior linha).
        /// </summary>
        public float LarguraNatural
        {
            get
            {
                float max = 0, atual = 0;

                foreach (var t in _Trechos)
                {
                    var partes = t.Texto.Replace("\r\n", "\n").Split('\n');

                    for (int i = 0; i < partes.Length; i++)
                    {
                        if (i > 0)
                        {
                            max = Math.Max(max, atual);
                            atual = 0;
                        }

                        atual += t.Fonte.MedirLarguraTexto(partes[i]);
                    }
                }

                return Math.Max(max, atual);
            }
        }

        private void Calcular(float largura)
        {
            if (_Linhas != null && _LarguraCalculada == largura) return;

            _LarguraCalculada = largura;
            _Linhas = new List<Linha>();
            var linha = new Linha();

            void NovaLinha(Fonte f)
            {
                // Remove os espaços no fim da linha.
                while (linha.Palavras.Count > 0 && linha.Palavras.Last().Espaco) linha.Palavras.RemoveAt(linha.Palavras.Count - 1);
                if (linha.Altura == 0) linha.Altura = f.AlturaLinha;
                _Linhas.Add(linha);
                linha = new Linha();
            }

            void Adicionar(Palavra p)
            {
                if (p.Espaco && linha.Palavras.Count == 0) return;
                linha.Palavras.Add(p);
                linha.Altura = Math.Max(linha.Altura, p.Fonte.AlturaLinha);
            }

            Fonte ultimaFonte = _Trechos[0].Fonte;

            foreach (var t in _Trechos)
            {
                ultimaFonte = t.Fonte;
                var partes = t.Texto.Replace("\r\n", "\n").Split('\n');

                for (int i = 0; i < partes.Length; i++)
                {
                    if (i > 0) NovaLinha(t.Fonte);

                    foreach (var token in Regex.Split(partes[i], @"(\s+)"))
                    {
                        if (token.Length == 0) continue;

                        var p = new Palavra { Texto = token, Fonte = t.Fonte, Largura = t.Fonte.MedirLarguraTexto(token), Espaco = string.IsNullOrWhiteSpace(token) };

                        if (p.Espaco)
                        {
                            p.Texto = " ";
                            p.Largura = t.Fonte.MedirLarguraTexto(" ");
                        }

                        if (linha.Largura + p.Largura <= largura)
                        {
                            Adicionar(p);
                        }
                        else if (p.Espaco)
                        {
                            NovaLinha(t.Fonte);
                        }
                        else if (p.Largura <= largura)
                        {
                            NovaLinha(t.Fonte);
                            Adicionar(p);
                        }
                        else
                        {
                            // Palavra maior que a largura (ex.: URL): quebra por caractere.
                            var sb = new StringBuilder();

                            foreach (char c in token)
                            {
                                var candidata = sb.ToString() + c;

                                if (linha.Largura + t.Fonte.MedirLarguraTexto(candidata) > largura && (sb.Length > 0 || linha.Palavras.Count > 0))
                                {
                                    if (sb.Length > 0)
                                        Adicionar(new Palavra { Texto = sb.ToString(), Fonte = t.Fonte, Largura = t.Fonte.MedirLarguraTexto(sb.ToString()) });

                                    NovaLinha(t.Fonte);
                                    sb.Clear();
                                }

                                sb.Append(c);
                            }

                            if (sb.Length > 0)
                                Adicionar(new Palavra { Texto = sb.ToString(), Fonte = t.Fonte, Largura = t.Fonte.MedirLarguraTexto(sb.ToString()) });
                        }
                    }
                }
            }

            NovaLinha(ultimaFonte);
        }

        public override float MedirAltura(float largura)
        {
            Calcular(largura);
            return _Linhas.Sum(x => x.Altura);
        }

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            Calcular(largura);

            foreach (var linha in _Linhas)
            {
                float lx = x;
                float lw = linha.Largura;

                if (Alinhamento == AlinhamentoHorizontal.Centro) lx += (largura - lw) / 2F;
                else if (Alinhamento == AlinhamentoHorizontal.Direita) lx += largura - lw;

                lx = Math.Max(lx, x);

                foreach (var p in linha.Palavras)
                {
                    if (!p.Espaco && p.Largura > 0)
                    {
                        // Alinha pela base para que fontes de tamanhos diferentes fiquem na mesma linha de base.
                        gfx.DrawString(p.Texto, new RectangleF(lx, y, p.Largura, linha.Altura), p.Fonte, AlinhamentoHorizontal.Esquerda, AlinhamentoVertical.Base);
                    }

                    lx += p.Largura;
                }

                y += linha.Altura;
            }
        }
    }

    /// <summary>
    /// Espaço em branco vertical.
    /// </summary>
    internal class EspacoLayout : ItemLayout
    {
        private readonly float _Altura;

        public EspacoLayout(float altura) => _Altura = altura;

        public override float MedirAltura(float largura) => _Altura;

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
        }
    }

    /// <summary>
    /// Linha horizontal separadora, contínua ou tracejada.
    /// </summary>
    internal class SeparadorLayout : ItemLayout
    {
        private readonly float _Margem;
        private readonly bool _Tracejada;

        public SeparadorLayout(bool tracejada = true, float margem = 1F)
        {
            _Tracejada = tracejada;
            _Margem = margem;
        }

        public override float MedirAltura(float largura) => 2 * _Margem;

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            var pc = gfx.PrimitiveComposer;
            pc.BeginLocalState();
            pc.SetLineWidth(0.5);

            if (_Tracejada)
                pc.SetLineDash(new org.pdfclown.documents.contents.LineDash(new double[] { 2, 1.5 }));

            pc.DrawLine(new PointF(x, y + _Margem).ToPointMeasure(), new PointF(x + largura, y + _Margem).ToPointMeasure());
            pc.Stroke();
            pc.End();
        }
    }

    /// <summary>
    /// Itens empilhados que não podem ser separados entre páginas.
    /// </summary>
    internal class PilhaLayout : ItemLayout
    {
        public List<ItemLayout> Itens { get; } = new List<ItemLayout>();

        public PilhaLayout(params ItemLayout[] itens)
        {
            Itens.AddRange(itens.Where(x => x != null));
        }

        public PilhaLayout Adicionar(ItemLayout item)
        {
            if (item != null) Itens.Add(item);
            return this;
        }

        public override float MedirAltura(float largura) => Itens.Sum(x => x.MedirAltura(largura));

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            foreach (var item in Itens)
            {
                item.Desenhar(gfx, x, y, largura);
                y += item.MedirAltura(largura);
            }
        }
    }

    /// <summary>
    /// Modo de definição da largura de uma coluna.
    /// </summary>
    internal enum TipoLarguraColuna
    {
        /// <summary>Largura fixa em mm.</summary>
        Fixa,
        /// <summary>Largura do conteúdo sem quebra.</summary>
        Automatica,
        /// <summary>Divide o espaço restante com as demais colunas proporcionais.</summary>
        Proporcional
    }

    internal class Coluna
    {
        public ItemLayout Conteudo { get; }
        public TipoLarguraColuna Tipo { get; }
        public float Valor { get; }

        private Coluna(ItemLayout conteudo, TipoLarguraColuna tipo, float valor)
        {
            Conteudo = conteudo;
            Tipo = tipo;
            Valor = valor;
        }

        public static Coluna Fixa(ItemLayout conteudo, float largura) => new Coluna(conteudo, TipoLarguraColuna.Fixa, largura);
        public static Coluna Automatica(TextoLayout conteudo) => new Coluna(conteudo, TipoLarguraColuna.Automatica, 0);
        public static Coluna Proporcional(ItemLayout conteudo, float peso = 1) => new Coluna(conteudo, TipoLarguraColuna.Proporcional, peso);
    }

    /// <summary>
    /// Colunas lado a lado; a altura é a da coluna mais alta.
    /// </summary>
    internal class ColunasLayout : ItemLayout
    {
        private readonly List<Coluna> _Colunas;
        public float Espacamento { get; set; } = 1.5F;

        public ColunasLayout(params Coluna[] colunas)
        {
            _Colunas = colunas.Where(x => x != null).ToList();
        }

        private float[] CalcularLarguras(float largura)
        {
            var larguras = new float[_Colunas.Count];
            float ocupado = Espacamento * Math.Max(0, _Colunas.Count - 1);
            float pesos = 0;

            for (int i = 0; i < _Colunas.Count; i++)
            {
                var c = _Colunas[i];

                if (c.Tipo == TipoLarguraColuna.Fixa) larguras[i] = c.Valor;
                else if (c.Tipo == TipoLarguraColuna.Automatica) larguras[i] = ((TextoLayout)c.Conteudo).LarguraNatural + 0.01F;
                else pesos += c.Valor;

                ocupado += larguras[i];
            }

            float restante = Math.Max(0, largura - ocupado);

            for (int i = 0; i < _Colunas.Count; i++)
            {
                if (_Colunas[i].Tipo == TipoLarguraColuna.Proporcional)
                    larguras[i] = pesos > 0 ? restante * _Colunas[i].Valor / pesos : 0;
            }

            // Se o conteúdo automático não couber, reduz as colunas automáticas proporcionalmente.
            float total = larguras.Sum() + Espacamento * Math.Max(0, _Colunas.Count - 1);

            if (total > largura)
            {
                float excesso = total - largura;
                float automaticas = 0;

                for (int i = 0; i < _Colunas.Count; i++)
                    if (_Colunas[i].Tipo == TipoLarguraColuna.Automatica) automaticas += larguras[i];

                for (int i = 0; i < _Colunas.Count; i++)
                    if (_Colunas[i].Tipo == TipoLarguraColuna.Automatica && automaticas > 0)
                        larguras[i] = Math.Max(1, larguras[i] - excesso * larguras[i] / automaticas);
            }

            return larguras;
        }

        public override float MedirAltura(float largura)
        {
            var larguras = CalcularLarguras(largura);
            float h = 0;

            for (int i = 0; i < _Colunas.Count; i++)
            {
                if (larguras[i] > 0)
                    h = Math.Max(h, _Colunas[i].Conteudo.MedirAltura(larguras[i]));
            }

            return h;
        }

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            var larguras = CalcularLarguras(largura);

            for (int i = 0; i < _Colunas.Count; i++)
            {
                if (larguras[i] > 0)
                    _Colunas[i].Conteudo.Desenhar(gfx, x, y, larguras[i]);

                x += larguras[i] + Espacamento;
            }
        }
    }

    /// <summary>
    /// Desenha um item horizontalmente centralizado com largura fixa.
    /// </summary>
    internal class CentralizadoLayout : ItemLayout
    {
        private readonly ItemLayout _Item;
        private readonly float _Largura;

        public CentralizadoLayout(ItemLayout item, float largura)
        {
            _Item = item ?? throw new ArgumentNullException(nameof(item));
            _Largura = largura;
        }

        public override float MedirAltura(float largura) => _Item.MedirAltura(Math.Min(_Largura, largura));

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            float w = Math.Min(_Largura, largura);
            _Item.Desenhar(gfx, x + (largura - w) / 2F, y, w);
        }
    }

    /// <summary>
    /// QR Code com nível de correção M e margem segura (quiet zone) de 3 mm até 25 mm e 10% do lado acima disso
    /// (NT 2026.003, itens 3.1.6 e 3.4).
    /// </summary>
    internal class QrCodeLayout : ItemLayout
    {
        private readonly bool[,] _Modulos;
        private readonly int _Quantidade;
        public float Lado { get; }

        public QrCodeLayout(string conteudo, float lado)
        {
            if (string.IsNullOrWhiteSpace(conteudo)) throw new ArgumentException("O conteúdo do QR Code não pode ser vazio.", nameof(conteudo));
            Lado = lado;

            // O conteúdo é codificado em UTF-8, como pede a NT.
            using (var dados = QRCodeGenerator.GenerateQrCode(conteudo, QRCodeGenerator.ECCLevel.M, true))
            {
                var matriz = dados.ModuleMatrix;

                // A matriz do QRCoder inclui a quiet zone de 4 módulos; ela é descartada e substituída pela margem da NT.
                int semMargem = 21 + (dados.Version - 1) * 4;
                int offset = Math.Max(0, (matriz.Count - semMargem) / 2);
                _Quantidade = matriz.Count - 2 * offset;
                _Modulos = new bool[_Quantidade, _Quantidade];

                for (int l = 0; l < _Quantidade; l++)
                    for (int c = 0; c < _Quantidade; c++)
                        _Modulos[l, c] = matriz[l + offset][c + offset];
            }
        }

        public override float MedirAltura(float largura) => Lado;

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            float lado = Math.Min(Lado, largura);
            float margemTotal = lado <= 25F ? 3F : lado * 0.1F;
            float conteudo = lado - margemTotal;
            float modulo = conteudo / _Quantidade;
            float ox = x + (largura - lado) / 2F + margemTotal / 2F;
            float oy = y + margemTotal / 2F;

            for (int l = 0; l < _Quantidade; l++)
            {
                for (int c = 0; c < _Quantidade; c++)
                {
                    if (_Modulos[l, c])
                        gfx.DrawRectangle(new RectangleF(ox + c * modulo, oy + l * modulo, modulo, modulo));
                }
            }

            gfx.Fill();
        }
    }

    /// <summary>
    /// Código de barras Code 128C sem contorno, ocupando toda a largura disponível.
    /// </summary>
    internal class CodigoBarrasLayout : ItemLayout
    {
        private class Barcode128CSemContorno : Barcode128C
        {
            public Barcode128CSemContorno(string code, Estilo estilo) : base(code, estilo, LarguraAutomatica) { }
            public override bool PossuiContono => false;
        }

        private readonly Barcode128CSemContorno _Barcode;
        private readonly float _Altura;

        public CodigoBarrasLayout(string codigo, Estilo estilo, float altura)
        {
            _Barcode = new Barcode128CSemContorno(codigo, estilo);
            _Altura = altura;
        }

        public override float MedirAltura(float largura) => _Altura;

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            _Barcode.SetPosition(x, y);
            _Barcode.Width = largura;
            _Barcode.Height = _Altura;
            _Barcode.Draw(gfx);
        }
    }

    /// <summary>
    /// Imagem (logotipo) com altura máxima, alinhada à esquerda e mantendo a proporção.
    /// </summary>
    internal class ImagemLayout : ItemLayout
    {
        private readonly XObject _Imagem;
        private readonly float _Altura;

        public ImagemLayout(XObject imagem, float altura)
        {
            _Imagem = imagem ?? throw new ArgumentNullException(nameof(imagem));
            _Altura = altura;
        }

        public override float MedirAltura(float largura) => Math.Min(_Altura, AlturaProporcional(largura));

        private float AlturaProporcional(float largura)
        {
            var s = _Imagem.Size;
            return s.Width > 0 ? largura * s.Height / s.Width : _Altura;
        }

        public override void Desenhar(Gfx gfx, float x, float y, float largura)
        {
            var s = _Imagem.Size;
            float h = MedirAltura(largura);
            float w = s.Height > 0 ? Math.Min(largura, h * s.Width / s.Height) : largura;
            gfx.PrimitiveComposer.ShowXObject(_Imagem, new PointF(x, y).ToPointMeasure(), new SizeF(w, h).ToPointMeasure());
        }
    }
}
