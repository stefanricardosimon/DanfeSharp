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
    /// Testes do IBS, da CBS e do IS nos valores impressos, em que eles são só informados, e da tributação monofásica (NT 2026.010
    /// v1.10, item 4.4). As variações são feitas sobre o XML fictício v4_IbsCbs.xml, cujos tributos somam 4,90.
    /// </summary>
    [TestClass]
    public class DanfeTributosTests
    {
        private static readonly string XmlBase = Path.Combine("Xml", "NFe", "v4.00", "v4_IbsCbs.xml");

        private static string Trocar(string xml, string de, string para)
        {
            int i = xml.IndexOf(de, StringComparison.Ordinal);
            Assert.IsTrue(i >= 0, $"Trecho não encontrado no XML base: {de}");
            return xml.Remove(i, de.Length).Insert(i, para);
        }

        private static string Emitida(string data, string vNFTot)
        {
            var xml = File.ReadAllText(XmlBase).Replace("2026-08-10T", data + "T");
            return Trocar(xml, "<vNFTot>405.00</vNFTot>", string.IsNullOrEmpty(vNFTot) ? "" : $"<vNFTot>{vNFTot}</vNFTot>");
        }

        private static DanfeViewModel Ler(string xml) => DanfeViewModelCreator.CriarDeStringXml(xml);

        /// <summary>
        /// Item 1 com frete e desconto, e tributos somados ao vNFTot.
        /// </summary>
        private static string ComFreteEDesconto()
        {
            var xml = Emitida("2027-03-10", "424.40");
            xml = Trocar(xml, "<indTot>1</indTot>", "<vFrete>10.00</vFrete><vDesc>5.00</vDesc><indTot>1</indTot>");
            xml = Trocar(xml, "<vCBS>0.90</vCBS>", "<vCBS>10.40</vCBS>");
            xml = Trocar(xml, "<vFrete>0.00</vFrete>", "<vFrete>10.00</vFrete>");
            xml = Trocar(xml, "<vDesc>0.00</vDesc>", "<vDesc>5.00</vDesc>");
            return Trocar(xml, "<vNF>405.00</vNF>", "<vNF>410.00</vNF>");
        }

        /// <summary>
        /// O IBS, a CBS e o IS nunca são somados aos valores impressos, qualquer que seja a data de emissão e mesmo que o vNFTot
        /// os inclua.
        /// </summary>
        [DataTestMethod]
        [DataRow("2026-12-10", "")]
        [DataRow("2026-12-10", "409.90")]
        [DataRow("2027-02-28", "409.90")]
        [DataRow("2027-03-01", "")]
        [DataRow("2027-03-01", "405.00")]
        [DataRow("2027-03-01", "409.90")]
        [DataRow("2028-01-10", "409.90")]
        public void TributosNaoSaoSomados(string data, string vNFTot)
        {
            var m = Ler(Emitida(data, vNFTot));

            using (var danfe = new Danfe(m))
            {
                var linhas = new TabelaProdutosServicos(m, danfe.EstiloPadrao).Tabela.Linhas;

                Assert.AreEqual("50,00", ((CelulaTexto)linhas[0][3]).Texto);
                Assert.AreEqual("100,00", ((CelulaTexto)linhas[0][4]).Texto);
            }

            StringAssert.Contains(m.TextoRecebimento, "R$ 405,00");

            var etiqueta = TextoImpresso(m, FormatoDanfe.SimplificadoEtiqueta, new DanfeOpcoesSimplificado { ExibirItensEtiqueta = true });
            StringAssert.Contains(etiqueta, "TOTAL DA NOTA R$ 405,00");
            StringAssert.Contains(etiqueta, "x 50,00 100,00");

            var tipo2 = TextoImpresso(m, FormatoDanfe.SimplificadoTipo2);
            StringAssert.Contains(tipo2, "x 50,00 100,00");
            StringAssert.Contains(tipo2, "Valor total R$ 400,00 IPI R$ 5,00 Valor a Pagar R$ 405,00 FORMA PAGAMENTO");

            var normal = TextoImpresso(m, FormatoDanfe.Normal);
            StringAssert.Contains(normal, "405,00");

            foreach (var texto in new[] { etiqueta, tipo2, normal })
                Assert.IsFalse(texto.Contains("409,90"));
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
        public void Tipo2_TributosEmLinhasProprias_DepoisDoPagamento()
        {
            var texto = TextoImpresso(Ler(SemMonofasia(ComFreteEDesconto()).Replace("<vCBS>2.16</vCBS>", "<vCBS>11.66</vCBS>")), FormatoDanfe.SimplificadoTipo2);

            // 400 + 10 - 5 + 5 (IPI) = 410,00, sem os tributos.
            StringAssert.Matches(texto, new Regex(
                @"Valor total R\$ 400,00 .*R\$ 10,00 Desconto R\$ 5,00 IPI R\$ 5,00 Valor a Pagar R\$ 410,00 FORMA PAGAMENTO .*\(\+\) CBS R\$ 11,66 \(\+\) IBS R\$ 0,24 \(\+\) IS R\$ 2,50"));
        }

        [TestMethod]
        public void Tipo2_ValorAPagarSoSeDiferirDoTotalDosItens()
        {
            var m = Ler(Emitida("2027-03-10", "409.90"));
            m.CalculoImposto.ValorIpi = 0;
            m.CalculoImposto.ValorTotalNota = 400;

            StringAssert.Contains(TextoImpresso(m, FormatoDanfe.SimplificadoTipo2), "Valor total R$ 400,00 FORMA PAGAMENTO");
        }

        [TestMethod]
        public void Tipo2_SomaMonofasiaNosTributos()
        {
            // CBS 2,16 + 0,60 monofásica; IBS 0,24 + 0,50 monofásico.
            StringAssert.Contains(TextoImpresso(Ler(Emitida("2027-03-10", null)), FormatoDanfe.SimplificadoTipo2), "(+) CBS R$ 2,76 (+) IBS R$ 0,74");
        }

        #endregion

        #region Tributação monofásica

        /// <summary>
        /// Troca o gIBSCBS do item 1 pelo grupo monofásico.
        /// </summary>
        private static string ComMonofasia(string mono)
        {
            var xml = Emitida("2027-03-10", null);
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
            var p = Ler(ComMonofasia(Mono2027)).Produtos[0];

            Assert.AreEqual(3, p.TributacaoMonofasica.Count);
            VerificarMonofasia(p.TributacaoMonofasica[0], "IBS MONO", "UF", 100, false, 0.05, 0.05);
            VerificarMonofasia(p.TributacaoMonofasica[1], "IBS MONO", "MUN", 100, false, 0.05, 0.05);
            VerificarMonofasia(p.TributacaoMonofasica[2], "CBS MONO", null, 2, true, 4.45, 8.90);

            Assert.IsNull(p.AliquotaCbs);
        }

        [TestMethod]
        public void Monofasia_Impressao_AdRemSemPercentualECom4Casas()
        {
            var m = Ler(ComMonofasia(Mono2027.Replace("4.4500", "4.4525")));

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

            var p = Ler(ComMonofasia(mono)).Produtos[0];

            Assert.AreEqual(6, p.TributacaoMonofasica.Count);
            VerificarMonofasia(p.TributacaoMonofasica[0], "IBS MONO", null, 2, true, 0.5, 1);
            VerificarMonofasia(p.TributacaoMonofasica[1], "CBS MONO", null, 2, true, 1, 2);
            VerificarMonofasia(p.TributacaoMonofasica[2], "IBS MONO RETEN", null, 1, true, 0.5, 0.5);
            VerificarMonofasia(p.TributacaoMonofasica[3], "CBS MONO RETEN", null, 1, true, 1, 1);
            VerificarMonofasia(p.TributacaoMonofasica[4], "IBS MONO RET ANT", null, 1, true, 0.5, 0.5);
            VerificarMonofasia(p.TributacaoMonofasica[5], "CBS MONO RET ANT", null, 1, true, 1, 1);
        }

        #endregion
    }
}
