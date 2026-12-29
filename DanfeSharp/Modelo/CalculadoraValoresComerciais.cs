using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DanfeSharp.Esquemas.NFe;

namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Calcula os valores comerciais, com IBS, CBS e IS, exigidos pela NT 2026.010 v1.10 (itens 4.8 a 4.13) enquanto o
    /// leiaute da NF-e não tem campos próprios para eles.
    /// <para>Os tributos de cada item são distribuídos na proporção do produto, frete, seguro, outras despesas e desconto,
    /// de modo que o total continue fechando com o vNFTot. A diferença de arredondamento fica no produto.</para>
    /// </summary>
    internal static class CalculadoraValoresComerciais
    {
        /// <summary>
        /// Data de emissão a partir da qual o IBS, a CBS e o IS são cobrados e, portanto, somados ao total da nota. As notas
        /// técnicas previam 01/01/2027, mas a implantação foi prorrogada para 01/03/2027 (acordo homologado pelo STF em 21/12/2026).
        /// Até 28/02/2027 os valores destacados são só de teste e não devem compor o valor a pagar (NT 2025.002 v1.62,
        /// observação 2 do cronograma).
        /// </summary>
        public static readonly DateTime DataInicioCobranca = new DateTime(2027, 3, 1);

        private class Parcelas
        {
            public decimal Produto, Frete, Seguro, Outras, Desconto;

            public decimal Liquido => Produto + Frete + Seguro + Outras - Desconto;
        }

        public static void Preencher(DanfeViewModel model, InfNFe infNfe)
        {
            var c = model.CalculoImposto;
            var total = infNfe.total;

            // Antes da cobrança, o valor da nota é o vNF, mesmo que o emitente tenha somado os tributos de teste ao vNFTot: a regra
            // VB01-10 da NT 2025.002 v1.62 só os exclui do total do item em 2025 e 2026.
            if (!model.DataHoraEmissao.HasValue || model.DataHoraEmissao.Value < DataInicioCobranca) return;

            c.ValorTotalNotaComTributos = total.vNFTot;

            // A regra que soma os tributos ao total do item não se aplica à importação (VB01-10, exceção 2).
            if (infNfe.det.Any(d => d.prod.CFOP / 1000 == 3)) return;

            // Itens com indTot = 0 não compõem o total da nota.
            var compoemTotal = infNfe.det.Select(d => d.prod.indTot?.Trim() != "0").ToList();
            var tributos = infNfe.det.Select(d => TributosDoItem(d.imposto)).ToList();
            decimal somaTributos = tributos.Where((t, i) => compoemTotal[i]).Sum();

            if (tributos.All(t => t == 0)) return;

            decimal totalComTributos = Dec(total.ICMSTot.vNF) + somaTributos;

            if (total.vNFTot.HasValue)
            {
                // Se o vNFTot não é o vNF mais os tributos, o emitente não os somou ao preço da forma prevista. Calcular
                // levaria a itens que não fecham com o total da nota; são mantidos os valores do XML.
                decimal tolerancia = 0.01M * Math.Max(1, infNfe.det.Count);
                if (Math.Abs(totalComTributos - Dec(total.vNFTot.Value)) > tolerancia) return;
            }
            else
            {
                c.ValorTotalNotaComTributos = (double)totalComTributos;
            }

            var diferenca = new Parcelas();

            for (int i = 0; i < infNfe.det.Count; i++)
            {
                if (tributos[i] == 0) continue;

                var xml = LerParcelas(infNfe.det[i].prod);
                var comercial = Distribuir(xml, tributos[i]);
                var produto = model.Produtos[i];

                produto.ValorTotalComercial = (double)comercial.Produto;
                if (produto.Quantidade != 0) produto.ValorUnitarioComercial = PrecoUnitario(comercial.Produto, Dec(produto.Quantidade), Dec(produto.ValorUnitario));

                if (!compoemTotal[i]) continue;

                diferenca.Produto += comercial.Produto - xml.Produto;
                diferenca.Frete += comercial.Frete - xml.Frete;
                diferenca.Seguro += comercial.Seguro - xml.Seguro;
                diferenca.Outras += comercial.Outras - xml.Outras;
                diferenca.Desconto += comercial.Desconto - xml.Desconto;
            }

            c.ValorTotalProdutosComercial = Somar(c.ValorTotalProdutos ?? 0, diferenca.Produto);
            c.ValorFreteComercial = Somar(c.ValorFrete, diferenca.Frete);
            c.ValorSeguroComercial = Somar(c.ValorSeguro, diferenca.Seguro);
            c.OutrasDespesasComercial = Somar(c.OutrasDespesas, diferenca.Outras);
            c.DescontoComercial = Somar(c.Desconto, diferenca.Desconto);
        }

        /// <summary>
        /// Preço unitário com 2 casas ou, quando o vUnCom tem mais do que isso (ex.: combustíveis), com 4. Outras casas são
        /// acrescentadas só enquanto quantidade x preço não fechar com o total do item, como exige o Manual do DANFE NFC-e
        /// (versão 6.1, item 3.1.2).
        /// </summary>
        private static double PrecoUnitario(decimal total, decimal quantidade, decimal vUnCom)
        {
            int casas = Arredondar(vUnCom) == vUnCom ? 2 : 4;
            decimal exato = total / quantidade;
            decimal preco = Math.Round(exato, casas, MidpointRounding.AwayFromZero);

            while (casas < 10 && Arredondar(preco * quantidade) != total)
                preco = Math.Round(exato, ++casas, MidpointRounding.AwayFromZero);

            return (double)preco;
        }

        /// <summary>
        /// Tributos somados ao valor do item (NT 2026.008, regra VB01-10).
        /// </summary>
        private static decimal TributosDoItem(ProdutoImposto imposto)
        {
            if (imposto == null) return 0;

            var g = imposto.IBSCBS?.gIBSCBS;
            var mono = imposto.IBSCBS?.gIBSCBSMono;

            decimal ibs = Dec(g?.vIBS ?? (g?.gIBSUF?.vIBSUF ?? 0) + (g?.gIBSMun?.vIBSMun ?? 0));

            return ibs + Dec(g?.gCBS?.vCBS) + Dec(imposto.IS?.Valores.vIS) + Dec(mono?.vTotIBSMonoItem) + Dec(mono?.vTotCBSMonoItem);
        }

        private static Parcelas Distribuir(Parcelas p, decimal tributos)
        {
            var r = new Parcelas();

            // Sem valor líquido não há proporção possível: os tributos ficam no produto.
            if (p.Liquido > 0)
            {
                decimal fator = 1 + tributos / p.Liquido;
                r.Frete = Arredondar(p.Frete * fator);
                r.Seguro = Arredondar(p.Seguro * fator);
                r.Outras = Arredondar(p.Outras * fator);
                r.Desconto = Arredondar(p.Desconto * fator);
            }
            else
            {
                r.Frete = p.Frete;
                r.Seguro = p.Seguro;
                r.Outras = p.Outras;
                r.Desconto = p.Desconto;
            }

            r.Produto = p.Liquido + tributos - r.Frete - r.Seguro - r.Outras + r.Desconto;
            return r;
        }

        private static Parcelas LerParcelas(Produto p) => new Parcelas
        {
            Produto = Dec(p.vProd),
            Frete = Dec(p.vFrete),
            Seguro = Dec(p.vSeg),
            Outras = Dec(p.vOutro),
            Desconto = Dec(p.vDesc)
        };

        private static double Somar(double valor, decimal diferenca) => (double)(Dec(valor) + diferenca);

        private static decimal Arredondar(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

        private static decimal Dec(double? valor) => valor.HasValue ? (decimal)valor.Value : 0;

        private static decimal Dec(string valor) =>
            decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }
}
