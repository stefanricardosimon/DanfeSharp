using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DanfeSharp.Blocos;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.documents.contents.objects;
using Path = System.IO.Path;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Testes dos valores comerciais, do vNFTot e da tributação monofásica (NT 2026.010 v1.10, itens 4.4 e 4.8 a 4.13). As
    /// variações são feitas sobre o XML fictício v4_IbsCbs.xml, cujos tributos somam 1,00 no item 1, 0,40 no item 2, 3,50
    /// no item 3 e zero no item 4.
    /// </summary>
    [TestClass]
    public class DanfeValoresComerciaisTests
    {
        private static readonly string XmlBase = Path.Combine("Xml", "NFe", "v4.00", "v4_IbsCbs.xml");

        private static string Trocar(string xml, string de, string para)
        {
            int i = xml.IndexOf(de, StringComparison.Ordinal);
            Assert.IsTrue(i >= 0, $"Trecho não encontrado no XML base: {de}");
            return xml.Remove(i, de.Length).Insert(i, para);
        }

        /// <param name="ano">2026 (período de teste) ou 2027 (março, com cobrança).</param>
        private static string Emitida(string ano, string vNFTot) => EmitidaEm(ano + "-03-10", vNFTot);

        private static string EmitidaEm(string data, string vNFTot)
        {
            var xml = File.ReadAllText(XmlBase).Replace("2026-08-10T", data + "T");
            return Trocar(xml, "<vNFTot>405.00</vNFTot>", vNFTot == null ? "" : $"<vNFTot>{vNFTot}</vNFTot>");
        }

        private static DanfeViewModel Ler(string xml) => DanfeViewModelCreator.CriarDeStringXml(xml);

        /// <summary>
        /// Item 1 com frete, desconto e tributos de 10% sobre o valor líquido (105,00).
        /// </summary>
        private static string ComFreteEDesconto()
        {
            var xml = Emitida("2027", "424.40");
            xml = Trocar(xml, "<indTot>1</indTot>", "<vFrete>10.00</vFrete><vDesc>5.00</vDesc><indTot>1</indTot>");
            xml = Trocar(xml, "<vCBS>0.90</vCBS>", "<vCBS>10.40</vCBS>");
            xml = Trocar(xml, "<vFrete>0.00</vFrete>", "<vFrete>10.00</vFrete>");
            xml = Trocar(xml, "<vDesc>0.00</vDesc>", "<vDesc>5.00</vDesc>");
            return Trocar(xml, "<vNF>405.00</vNF>", "<vNF>410.00</vNF>");
        }

        private static void VerificarSemValoresComerciais(DanfeViewModel m)
        {
            Assert.IsTrue(m.Produtos.All(p => p.ValorUnitarioComercial == null && p.ValorTotalComercial == null));
            Assert.IsNull(m.CalculoImposto.ValorTotalProdutosComercial);
            Assert.IsNull(m.CalculoImposto.ValorFreteComercial);
            Assert.IsNull(m.CalculoImposto.DescontoComercial);
        }

        [TestMethod]
        public void Emitida2026_NaoSomaTributos()
        {
            var m = Ler(Emitida("2026", "405.00"));

            VerificarSemValoresComerciais(m);
            Assert.AreEqual(405.00, m.CalculoImposto.ValorFinalNota);
        }

        /// <summary>
        /// A cobrança foi adiada de 01/01/2027 para 01/03/2027. Até lá, nada é somado, nem quando o vNFTot traz os tributos.
        /// </summary>
        [DataTestMethod]
        [DataRow("2027-01-01T00:00:00", null, false)]
        [DataRow("2027-01-01T00:00:00", "405.00", false)]
        [DataRow("2027-01-01T00:00:00", "409.90", false)]
        [DataRow("2027-02-28T23:59:59", null, false)]
        [DataRow("2027-02-28T23:59:59", "409.90", false)]
        [DataRow("2027-03-01T00:00:00", null, true)]
        [DataRow("2027-03-01T00:00:00", "409.90", true)]
        public void InicioDaCobranca_01DeMarcoDe2027(string emissao, string vNFTot, bool soma)
        {
            var xml = Regex.Replace(Emitida("2026", vNFTot), @"<dhEmi>[^<]*?([+-]\d\d:\d\d)</dhEmi>", $"<dhEmi>{emissao}$1</dhEmi>");
            var m = Ler(xml);

            Assert.AreEqual(DateTime.Parse(emissao), m.DataHoraEmissao);
            Assert.AreEqual(soma ? 409.90 : 405.00, m.CalculoImposto.ValorFinalNota, 0.0001);
            Assert.AreEqual(soma, m.CalculoImposto.TributosSomadosAoTotal);
            if (!soma) VerificarSemValoresComerciais(m);

            Assert.AreEqual(soma, TextoImpresso(m, FormatoDanfe.Normal).Contains("409,90"));
            Assert.AreEqual(soma, TextoImpresso(m, FormatoDanfe.SimplificadoEtiqueta).Contains("409,90"));
            StringAssert.Contains(TextoImpresso(m, FormatoDanfe.SimplificadoTipo2), soma ? "Valor a Pagar R$ 409,90" : "Valor a Pagar R$ 405,00");
        }

        [DataTestMethod]
        [DataRow("409.90")]
        [DataRow(null)]
        public void Emitida2027_SomaTributosAoPreco(string vNFTot)
        {
            var m = Ler(Emitida("2027", vNFTot));

            Assert.AreEqual(101.00, m.Produtos[0].ValorTotalComercial);
            Assert.AreEqual(50.50, m.Produtos[0].ValorUnitarioComercial);
            Assert.AreEqual(100.40, m.Produtos[1].ValorTotalComercial);
            Assert.AreEqual(103.50, m.Produtos[2].ValorTotalComercial);
            Assert.IsNull(m.Produtos[3].ValorTotalComercial);

            Assert.AreEqual(404.90, m.CalculoImposto.ValorTotalProdutosComercial);
            Assert.AreEqual(409.90, m.CalculoImposto.ValorTotalNotaComTributos);

            // Os valores fiscais do XML não mudam.
            Assert.AreEqual(100.00, m.Produtos[0].ValorTotal);
            Assert.AreEqual(50.00, m.Produtos[0].ValorUnitario);
            Assert.AreEqual(400.00, m.CalculoImposto.ValorTotalProdutos);
            Assert.AreEqual(405.00, m.CalculoImposto.ValorTotalNota);
        }

        [TestMethod]
        public void Emitida2027_DistribuiTributosNoFreteENoDesconto()
        {
            var m = Ler(ComFreteEDesconto());
            var c = m.CalculoImposto;

            Assert.AreEqual(110.00, m.Produtos[0].ValorTotalComercial);
            Assert.AreEqual(55.00, m.Produtos[0].ValorUnitarioComercial);
            Assert.AreEqual(11.00, c.ValorFreteComercial);
            Assert.AreEqual(5.50, c.DescontoComercial);
            Assert.AreEqual(0.00, c.ValorSeguroComercial);
            Assert.AreEqual(413.90, c.ValorTotalProdutosComercial);

            // Produtos + frete - desconto + IPI fecha com o vNFTot.
            Assert.AreEqual(424.40, c.ValorTotalProdutosComercial.Value + c.ValorFreteComercial.Value - c.DescontoComercial.Value + c.ValorIpi, 0.0001);
            Assert.AreEqual(424.40, c.ValorTotalNotaComTributos);
        }

        [TestMethod]
        public void Emitida2027_TotalQueNaoFecha_MantemValoresDoXml()
        {
            // vNFTot igual ao vNF: o emitente não somou os tributos.
            var m = Ler(Emitida("2027", "405.00"));

            VerificarSemValoresComerciais(m);
            Assert.AreEqual(405.00, m.CalculoImposto.ValorTotalNotaComTributos);
        }

        [TestMethod]
        public void Emitida2027_Importacao_NaoSomaTributos()
        {
            var m = Ler(Regex.Replace(Emitida("2027", null), "<CFOP>.", "<CFOP>3"));

            VerificarSemValoresComerciais(m);
            Assert.IsNull(m.CalculoImposto.ValorTotalNotaComTributos);
        }

        [TestMethod]
        public void Emitida2027_ItemForaDoTotal_NaoEntraNosTotais()
        {
            var xml = Trocar(Emitida("2027", "408.90"), "<indTot>1</indTot>", "<indTot>0</indTot>");
            var m = Ler(xml);

            Assert.AreEqual(101.00, m.Produtos[0].ValorTotalComercial);
            Assert.AreEqual(403.90, m.CalculoImposto.ValorTotalProdutosComercial);
        }

        [TestMethod]
        public void Impressao_UsaValoresComerciais()
        {
            var m = Ler(Emitida("2027", "409.90"));

            using (var danfe = new Danfe(m))
            {
                var linhas = new TabelaProdutosServicos(m, danfe.EstiloPadrao).Tabela.Linhas;

                Assert.AreEqual("50,50", ((CelulaTexto)linhas[0][3]).Texto);
                Assert.AreEqual("101,00", ((CelulaTexto)linhas[0][4]).Texto);
                Assert.AreEqual("100,00", ((CelulaTexto)linhas[3][4]).Texto);
                StringAssert.Contains(m.TextoRecebimento, "R$ 409,90");
            }

            // O preço informado por quem chama tem prioridade.
            m.Produtos[0].ValorUnitarioComercial = 50.49;

            using (var danfe = new Danfe(m))
            {
                var linhas = new TabelaProdutosServicos(m, danfe.EstiloPadrao).Tabela.Linhas;
                Assert.AreEqual("50,49", ((CelulaTexto)linhas[0][3]).Texto);
            }

            m.Layout = LayoutDanfe.Anterior;
            StringAssert.Contains(m.TextoRecebimento, "R$ 405,00");
        }

        #region Formatos simplificados

        /// <summary>
        /// Textos impressos na primeira página, na ordem de impressão.
        /// </summary>
        internal static string TextoImpresso(DanfeViewModel m, FormatoDanfe formato, DanfeOpcoesSimplificado opcoes = null)
        {
            m.Formato = formato;
            m.QrCode = "https://exemplo.sefaz.invalid/nfe/qrcode?p=1";

            using (var danfe = new Danfe(m, opcoes))
            {
                danfe.Gerar();
                return string.Join(" ", Textos(danfe.File.Document.Pages[0].Contents));
            }
        }

        private static IEnumerable<string> Textos(IEnumerable<ContentObject> objetos)
        {
            foreach (var o in objetos)
            {
                if (o is ShowText t) yield return Encoding.GetEncoding(1252).GetString(t.Text);
                else if (o is CompositeObject c)
                    foreach (var s in Textos(c.Objects)) yield return s;
            }
        }

        private static string SemMonofasia(string xml) => Regex.Replace(xml, "<gMono>.*?</gMono>", "", RegexOptions.Singleline);

        [TestMethod]
        public void Tipo2_2027_TributosEmLinhasPropriasETotalComTributos()
        {
            var texto = TextoImpresso(Ler(SemMonofasia(ComFreteEDesconto()).Replace("<vCBS>2.16</vCBS>", "<vCBS>11.66</vCBS>")), FormatoDanfe.SimplificadoTipo2);

            // Item com vUnCom e vProd (NT 2026.003, item 3.1.2); 400 + 10 - 5 + 5 (IPI) + 11,66 + 0,24 + 2,50 = 424,40.
            StringAssert.Matches(texto, new Regex("x 50,00 100,00"));
            StringAssert.Matches(texto, new Regex(
                @"Valor total R\$ 400,00 .*R\$ 10,00 Desconto R\$ 5,00 IPI R\$ 5,00 \(\+\) CBS R\$ 11,66 \(\+\) IBS R\$ 0,24 \(\+\) IS R\$ 2,50 Valor a Pagar R\$ 424,40 FORMA PAGAMENTO"));
        }

        [TestMethod]
        public void Tipo2_2027_SemAcrescimo_ImprimeValorAPagar()
        {
            StringAssert.Contains(TextoImpresso(Ler(Emitida("2027", null)), FormatoDanfe.SimplificadoTipo2), "Valor a Pagar R$ 409,90 FORMA PAGAMENTO");
        }

        [TestMethod]
        public void Tipo2_2026_ValorAPagarSoSeDiferirDoTotalDosItens()
        {
            var m = Ler(Emitida("2026", "405.00"));
            StringAssert.Contains(TextoImpresso(m, FormatoDanfe.SimplificadoTipo2), "Valor total R$ 400,00 IPI R$ 5,00 Valor a Pagar R$ 405,00 FORMA PAGAMENTO");

            m.CalculoImposto.ValorIpi = 0;
            m.CalculoImposto.ValorTotalNota = 400;
            m.CalculoImposto.ValorTotalNotaComTributos = 400;
            StringAssert.Contains(TextoImpresso(m, FormatoDanfe.SimplificadoTipo2), "Valor total R$ 400,00 FORMA PAGAMENTO");
        }

        [TestMethod]
        public void Tipo2_SomaMonofasiaNosTributos()
        {
            // CBS 2,16 + 0,60 monofásica; IBS 0,24 + 0,50 monofásico.
            StringAssert.Contains(TextoImpresso(Ler(Emitida("2027", null)), FormatoDanfe.SimplificadoTipo2), "(+) CBS R$ 2,76 (+) IBS R$ 0,74");
        }

        [TestMethod]
        public void Etiqueta_2027_TotalEItensComTributos()
        {
            var opcoes = new DanfeOpcoesSimplificado { ExibirItensEtiqueta = true };
            var texto = TextoImpresso(Ler(Emitida("2027", null)), FormatoDanfe.SimplificadoEtiqueta, opcoes);

            StringAssert.Contains(texto, "TOTAL DA NOTA R$ 409,90");
            StringAssert.Contains(texto, "x 50,50 101,00");

            texto = TextoImpresso(Ler(Emitida("2026", "405.00")), FormatoDanfe.SimplificadoEtiqueta, opcoes);

            StringAssert.Contains(texto, "TOTAL DA NOTA R$ 405,00");
            StringAssert.Contains(texto, "x 50,00 100,00");
        }

        #endregion

        #region Tributação monofásica

        /// <summary>
        /// Troca o gIBSCBS do item 1 pelo grupo monofásico.
        /// </summary>
        private static string ComMonofasia(string mono, string vNFTot)
        {
            var xml = Emitida("2027", vNFTot);
            var gIbsCbs = Regex.Match(xml, "<gIBSCBS>.*?</gIBSCBS>", RegexOptions.Singleline).Value;
            return Trocar(xml, gIbsCbs, $"<gIBSCBSMono>{mono}</gIBSCBSMono>");
        }

        private static void VerificarMonofasia(TributacaoMonofasicaViewModel t, string tributo, string ente, double? baseMono, bool porUnidade, double? aliquota, double valor)
        {
            Assert.AreEqual(tributo, t.Tributo);
            Assert.AreEqual(ente, t.Ente);
            Assert.AreEqual(baseMono, t.Base);
            Assert.AreEqual(porUnidade, t.PorUnidade);
            Assert.AreEqual(aliquota, t.Aliquota);
            Assert.AreEqual(valor, t.Valor);
        }

        private static string TextoPares(CelulaTabela celula) => string.Concat(((CelulaPares)celula).Linhas.Select(l => $"{l[0]}={l[1]};"));

        /// <summary>
        /// Modalidades vigentes em 2027: IBS ad valorem e CBS ad rem.
        /// </summary>
        private const string Mono2027 =
            "<gIBSMonoAdValorem><gMonoPadrao><vBCMono>100.00</vBCMono><pAliqMonoUF>0.0500</pAliqMonoUF><vIBSMonoUF>0.05</vIBSMonoUF>" +
            "<pAliqMonoMun>0.0500</pAliqMonoMun><vIBSMonoMun>0.05</vIBSMonoMun><vIBSMono>0.10</vIBSMono></gMonoPadrao></gIBSMonoAdValorem>" +
            "<gCBSMonoAdRem><gMonoPadrao><qBCMono>2.0000</qBCMono><adRemCBS>4.4500</adRemCBS><vCBSMono>8.90</vCBSMono></gMonoPadrao></gCBSMonoAdRem>" +
            "<vTotIBSMonoItem>0.10</vTotIBSMonoItem><vTotCBSMonoItem>8.90</vTotCBSMonoItem>";

        [TestMethod]
        public void Monofasia_IbsAdValoremECbsAdRem()
        {
            var p = Ler(ComMonofasia(Mono2027, "417.90")).Produtos[0];

            Assert.AreEqual(3, p.TributacaoMonofasica.Count);
            VerificarMonofasia(p.TributacaoMonofasica[0], "IBS MONO", "UF", 100, false, 0.05, 0.05);
            VerificarMonofasia(p.TributacaoMonofasica[1], "IBS MONO", "MUN", 100, false, 0.05, 0.05);
            VerificarMonofasia(p.TributacaoMonofasica[2], "CBS MONO", null, 2, true, 4.45, 8.90);

            Assert.IsNull(p.AliquotaCbs);
            Assert.AreEqual(109.00, p.ValorTotalComercial);
        }

        [TestMethod]
        public void Monofasia_Impressao_AdRemSemPercentualECom4Casas()
        {
            var m = Ler(ComMonofasia(Mono2027.Replace("4.4500", "4.4525"), "417.90"));

            using (var danfe = new Danfe(m))
            {
                var linha = new TabelaProdutosServicos(m, danfe.EstiloPadrao).Tabela.Linhas[0];

                StringAssert.Contains(TextoPares(linha[5]), "IBS MONO=100,00;QTD CBS MONO=2;");
                StringAssert.Contains(TextoPares(linha[6]), "IBS MONO UF=0,05%;IBS MONO MUN=0,05%;CBS MONO=R$ 4,4525;");
                StringAssert.Contains(TextoPares(linha[7]), "IBS MONO UF=0,05;IBS MONO MUN=0,05;CBS MONO=8,90;");
            }
        }

        [TestMethod]
        public void Monofasia_LeiauteAnterior_ComRetencao()
        {
            const string mono =
                "<gMonoPadrao><qBCMono>2.0000</qBCMono><adRemIBS>0.5000</adRemIBS><adRemCBS>1.0000</adRemCBS><vIBSMono>1.00</vIBSMono><vCBSMono>2.00</vCBSMono></gMonoPadrao>" +
                "<gMonoReten><qBCMonoReten>1.0000</qBCMonoReten><adRemIBSReten>0.5000</adRemIBSReten><vIBSMonoReten>0.50</vIBSMonoReten><adRemCBSReten>1.0000</adRemCBSReten><vCBSMonoReten>1.00</vCBSMonoReten></gMonoReten>" +
                "<gMonoRet><qBCMonoRet>1.0000</qBCMonoRet><adRemIBSRet>0.5000</adRemIBSRet><vIBSMonoRet>0.50</vIBSMonoRet><adRemCBSRet>1.0000</adRemCBSRet><vCBSMonoRet>1.00</vCBSMonoRet></gMonoRet>" +
                "<vTotIBSMonoItem>1.50</vTotIBSMonoItem><vTotCBSMonoItem>3.00</vTotCBSMonoItem>";

            var p = Ler(ComMonofasia(mono, "413.40")).Produtos[0];

            Assert.AreEqual(6, p.TributacaoMonofasica.Count);
            VerificarMonofasia(p.TributacaoMonofasica[0], "IBS MONO", null, 2, true, 0.5, 1);
            VerificarMonofasia(p.TributacaoMonofasica[1], "CBS MONO", null, 2, true, 1, 2);
            VerificarMonofasia(p.TributacaoMonofasica[2], "IBS MONO RETEN", null, 1, true, 0.5, 0.5);
            VerificarMonofasia(p.TributacaoMonofasica[3], "CBS MONO RETEN", null, 1, true, 1, 1);
            VerificarMonofasia(p.TributacaoMonofasica[4], "IBS MONO RET ANT", null, 1, true, 0.5, 0.5);
            VerificarMonofasia(p.TributacaoMonofasica[5], "CBS MONO RET ANT", null, 1, true, 1, 1);

            // O imposto retido anteriormente não compõe o total do item.
            Assert.AreEqual(104.50, p.ValorTotalComercial);
        }

        #endregion
    }
}
