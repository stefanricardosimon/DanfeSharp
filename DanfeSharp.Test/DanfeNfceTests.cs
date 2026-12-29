using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.documents.contents.objects;
using Path = System.IO.Path;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Testes do DANFE NFC-e (modelo 65). A NFC-e fictícia é derivada do XML v4_IbsCbs.xml, sem destinatário e com desconto
    /// de 5,00; QR Code e URL são fictícios.
    /// </summary>
    [TestClass]
    public class DanfeNfceTests
    {
        private static readonly string XmlBase = Path.Combine("Xml", "NFe", "v4.00", "v4_IbsCbs.xml");
        private const string QrCodeFicticio = "https://exemplo.sefaz.invalid/nfce/qrcode?p=43260811222333000181650010000000011000000015|2|1|1|ABC";
        private const string Suplementares = "<infNFeSupl><qrCode><![CDATA[" + QrCodeFicticio + "]]></qrCode><urlChave>exemplo.sefaz.invalid/nfce/consulta</urlChave></infNFeSupl>";

        private static string Trocar(string xml, string padrao, string valor)
        {
            var r = new Regex(padrao, RegexOptions.Singleline);
            Assert.IsTrue(r.IsMatch(xml), $"Trecho não encontrado no XML base: {padrao}");
            return r.Replace(xml, valor, 1);
        }

        private static string Nfce(int tpImp = 4)
        {
            var xml = File.ReadAllText(XmlBase).Replace("43260811222333000181550010000000011000000015", "43260811222333000181650010000000011000000015");
            xml = Trocar(xml, "<mod>55</mod>", "<mod>65</mod>");
            xml = Trocar(xml, "<tpImp>[^<]*</tpImp>", $"<tpImp>{tpImp}</tpImp>");
            xml = Trocar(xml, "<dest>.*?</dest>", "");
            xml = Trocar(xml, "<gMono>.*?</gMono>", "");
            xml = Trocar(xml, "<IPI>.*?</IPI>", "");
            xml = Trocar(xml, "<vIPI>5.00</vIPI>", "<vIPI>0.00</vIPI>");
            xml = Trocar(xml, "<indTot>1</indTot>", "<vDesc>5.00</vDesc><indTot>1</indTot>");
            xml = Trocar(xml, "<vDesc>0.00</vDesc>", "<vDesc>5.00</vDesc>");
            xml = Trocar(xml, "<vNF>405.00</vNF>", "<vNF>395.00</vNF>");
            xml = Trocar(xml, "<vNFTot>405.00</vNFTot>", "<vNFTot>395.00</vNFTot>");
            xml = Trocar(xml, "<pag>.*?</pag>", "<pag><detPag><tPag>01</tPag><vPag>400.00</vPag></detPag><vTroco>5.00</vTroco></pag>");
            return Trocar(xml, "</infNFe>", "</infNFe>" + Suplementares);
        }

        /// <summary>
        /// Emitida em 2027 (por padrão, em março, já com cobrança), com os tributos (4,90) somados ao vNFTot.
        /// </summary>
        private static string Nfce2027(string mes = "03") => Nfce().Replace("2026-08-10T", $"2027-{mes}-10T").Replace("<vNFTot>395.00</vNFTot>", "<vNFTot>399.90</vNFTot>");

        private static string SemProtocolo(string xml) => Regex.Match(xml, @"<NFe[\s>].*</NFe>", RegexOptions.Singleline).Value;

        private static DanfeViewModel Ler(string xml) => DanfeViewModelCreator.CriarDeStringXml(xml);

        private static List<string> Imprimir(DanfeViewModel m, DanfeOpcoesSimplificado opcoes = null)
        {
            using (var danfe = new Danfe(m, opcoes))
            {
                danfe.Gerar();
                return danfe.File.Document.Pages.Select(p => string.Join(" ", Textos(p.Contents))).ToList();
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

        [DataTestMethod]
        [DataRow(4)]
        [DataRow(5)]
        public void Modelo65_UsaFormatoNfce(int tpImp)
        {
            var m = Ler(Nfce(tpImp));

            Assert.AreEqual(65, m.ModeloDocumento);
            Assert.AreEqual(FormatoDanfe.Nfce, m.Formato);
            Assert.AreEqual(1, Imprimir(m).Count);
        }

        [TestMethod]
        public void Modelo55_ComTpImp4_ContinuaNormal()
        {
            var m = Ler(Trocar(File.ReadAllText(XmlBase), "<tpImp>[^<]*</tpImp>", "<tpImp>4</tpImp>"));

            Assert.AreEqual(55, m.ModeloDocumento);
            Assert.AreEqual(FormatoDanfe.Normal, m.Formato);
        }

        [TestMethod]
        public void FormatoDeOutroModelo_LancaExcecao()
        {
            var nfce = Ler(Nfce());
            nfce.Formato = FormatoDanfe.Normal;
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(nfce));

            var nfe = Ler(File.ReadAllText(XmlBase));
            nfe.QrCode = QrCodeFicticio;
            nfe.Formato = FormatoDanfe.Nfce;
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(nfe));
        }

        [TestMethod]
        public void OutroModelo_NaoSuportado()
        {
            Assert.ThrowsException<NotSupportedException>(() => Ler(Trocar(File.ReadAllText(XmlBase), "<mod>55</mod>", "<mod>57</mod>")));
        }

        [TestMethod]
        public void SemQrCode_LancaExcecao()
        {
            var m = Ler(Trocar(Nfce(), "<infNFeSupl>.*?</infNFeSupl>", ""));
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(m));
        }

        [TestMethod]
        public void Emitida2026_TextosDasDivisoes()
        {
            var texto = Imprimir(Ler(Nfce())).Single();

            StringAssert.Contains(texto, "Documento Auxiliar da Nota Fiscal de Consumidor Eletrônica");
            StringAssert.Contains(texto, "x 50,00 100,00");
            StringAssert.Contains(texto, "Valor total R$ 400,00 Desconto R$ 5,00 Valor a Pagar R$ 395,00 FORMA PAGAMENTO VALOR PAGO R$ Dinheiro 400,00 Troco R$ 5,00 " +
                "TRIBUTOS MERAMENTE INFORMATIVOS (não compõem o valor a pagar) CBS R$ 2,16 IBS R$ 0,24 IS R$ 2,50 " +
                "Valores exibidos apenas para transparência tributária. Não alteram o valor total da NFC-e nem o valor a pagar. Consulte pela Chave de Acesso em exemplo.sefaz.invalid/nfce/consulta");
            StringAssert.Contains(texto, "CONSUMIDOR NÃO IDENTIFICADO NFC-e nº 000.000.001 Série 1");
            StringAssert.Contains(texto, "Protocolo de autorização:");
        }

        [TestMethod]
        public void Emitida2027_PrecoDeGondolaFechaComValorAPagar()
        {
            var m = Ler(Nfce2027());
            var texto = Imprimir(m).Single();

            // Item 1: 100,00 com desconto de 5,00 e 1,00 de tributos: 101,05 - 5,05 = 96,00. 404,95 - 5,05 = 399,90.
            // Preço unitário com 3 casas, porque 2 x 50,53 daria 101,06.
            StringAssert.Contains(texto, "x 50,525 101,05");
            StringAssert.Contains(texto, "TRIBUTOS MERAMENTE INFORMATIVOS (Já incluídos no valor a pagar)");
            StringAssert.Contains(texto, "Valor total R$ 404,95 Desconto R$ 5,05 Valor a Pagar R$ 399,90");
            Assert.IsFalse(texto.Contains("(+)"));
        }

        [TestMethod]
        public void EmitidaAntesDaCobranca_NaoSomaTributos()
        {
            var texto = Imprimir(Ler(Nfce2027("02"))).Single();

            StringAssert.Contains(texto, "Valor total R$ 400,00 Desconto R$ 5,00 Valor a Pagar R$ 395,00");
            StringAssert.Contains(texto, "TRIBUTOS MERAMENTE INFORMATIVOS (não compõem o valor a pagar)");
        }

        [TestMethod]
        public void SemAcrescimoOuDesconto_ImprimeValorAPagar()
        {
            var m = Ler(Nfce());
            m.CalculoImposto.Desconto = 0;
            m.CalculoImposto.ValorTotalNota = 400;
            m.CalculoImposto.ValorTotalNotaComTributos = 400;

            StringAssert.Contains(Imprimir(m).Single(), "Valor total R$ 400,00 Valor a Pagar R$ 400,00");
        }

        [TestMethod]
        public void TributacaoMonofasica_EmLinhasProprias()
        {
            var m = Ler(Nfce());
            m.CalculoImposto.ValorCbsMonofasica = 1.10;
            m.CalculoImposto.ValorIbsMonofasico = 0.20;

            StringAssert.Contains(Imprimir(m).Single(), "IS R$ 2,50 CBS Monof. R$ 1,10 IBS Monof. R$ 0,20 Valores exibidos");
        }

        [TestMethod]
        public void SemTributosNoXml_NaoImprimeBloco()
        {
            var xml = Regex.Replace(Nfce(), "<IBSCBSTot>.*?</IBSCBSTot>|<ISTot>.*?</ISTot>", "", RegexOptions.Singleline);
            Assert.IsFalse(Imprimir(Ler(xml)).Single().Contains("INFORMATIVOS"));
        }

        [TestMethod]
        public void Resumido_SemItens()
        {
            var texto = Imprimir(Ler(Nfce()), new DanfeOpcoesSimplificado { NfceResumido = true }).Single();

            Assert.IsFalse(texto.Contains("PRODUTO EXEMPLO"));
            StringAssert.Contains(texto, "Valor a Pagar R$ 395,00");
        }

        [TestMethod]
        public void ContingenciaOffline_DuasViasSemProtocolo()
        {
            var m = Ler(SemProtocolo(Trocar(Nfce(), "<tpEmis>1</tpEmis>", "<tpEmis>9</tpEmis>")));
            var paginas = Imprimir(m);

            Assert.AreEqual(2, paginas.Count);
            StringAssert.Contains(paginas[0], "Via Consumidor");
            StringAssert.Contains(paginas[1], "Via do Estabelecimento");
            Assert.AreEqual(2, Regex.Matches(paginas[0], "EMITIDA EM CONTINGÊNCIA Pendente de autorização").Count);
            Assert.IsFalse(paginas[0].Contains("Protocolo de autorização"));
        }

        [TestMethod]
        public void Homologacao_ImprimeAviso()
        {
            var texto = Imprimir(Ler(Trocar(Nfce(), "<tpAmb>1</tpAmb>", "<tpAmb>2</tpAmb>"))).Single();
            StringAssert.Contains(texto, "EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO - SEM VALOR FISCAL");
        }

        [TestMethod]
        public void Largura56mm_Gera()
        {
            var m = Ler(Nfce());
            Assert.AreEqual(1, Imprimir(m, new DanfeOpcoesSimplificado { LarguraPapel = 56, MargemLateral = 2 }).Count);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Danfe(m, new DanfeOpcoesSimplificado { LarguraPapel = 55 }));
        }
    }
}
