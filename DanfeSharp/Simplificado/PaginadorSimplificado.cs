using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DanfeSharp.Graphics;
using org.pdfclown.documents;
using org.pdfclown.documents.contents.composition;

namespace DanfeSharp.Simplificado
{
    /// <summary>
    /// Distribui os itens de um leiaute linear em páginas. Sem altura definida, gera uma única página com a altura do
    /// conteúdo (impressão em bobina); com altura definida, quebra entre itens quando o próximo não couber.
    /// </summary>
    internal static class PaginadorSimplificado
    {
        public static int Gerar(Document documento, IList<ItemLayout> itens, float largura, float? altura, float margemLateral, float margemVertical)
        {
            if (documento == null) throw new ArgumentNullException(nameof(documento));
            if (itens == null || itens.Count == 0) throw new ArgumentException("Não há conteúdo a ser impresso.", nameof(itens));

            float larguraConteudo = largura - 2 * margemLateral;
            var alturas = itens.Select(x => x.MedirAltura(larguraConteudo)).ToList();

            if (!altura.HasValue)
            {
                float h = alturas.Sum() + 2 * margemVertical;
                DesenharPagina(documento, itens, alturas, 0, itens.Count, largura, h, margemLateral, margemVertical);
                return 1;
            }

            float disponivel = altura.Value - 2 * margemVertical;
            int paginas = 0;
            int inicio = 0;

            while (inicio < itens.Count)
            {
                int fim = inicio;
                float usado = 0;

                // Sempre coloca ao menos um item por página, mesmo que ele não caiba.
                while (fim < itens.Count && (fim == inicio || usado + alturas[fim] <= disponivel))
                {
                    usado += alturas[fim];
                    fim++;
                }

                DesenharPagina(documento, itens, alturas, inicio, fim, largura, altura.Value, margemLateral, margemVertical);
                paginas++;
                inicio = fim;
            }

            return paginas;
        }

        private static void DesenharPagina(Document documento, IList<ItemLayout> itens, IList<float> alturas, int inicio, int fim, float largura, float altura, float margemLateral, float margemVertical)
        {
            var pagina = new Page(documento);
            documento.Pages.Add(pagina);
            pagina.Size = new SizeF(largura.ToPoint(), altura.ToPoint());

            var composer = new PrimitiveComposer(pagina);
            var gfx = new Gfx(composer);
            float y = margemVertical;

            for (int i = inicio; i < fim; i++)
            {
                itens[i].Desenhar(gfx, margemLateral, y, largura - 2 * margemLateral);
                y += alturas[i];
            }

            gfx.Flush();
        }
    }
}
