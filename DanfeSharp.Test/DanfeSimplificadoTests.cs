using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DanfeSharp.Esquemas.NFe;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Testes do DANFE Simplificado (Etiqueta e Tipo 2) e da escolha do formato pelo tpImp. As variações são feitas
    /// sobre o XML fictício v4_IbsCbs.xml; QR Code e URLs são fictícios.
    /// </summary>
    [TestClass]
    public class DanfeSimplificadoTests
    {
        private static readonly string XmlBase = Path.Combine("Xml", "NFe", "v4.00", "v4_IbsCbs.xml");
        private static readonly string OutputDirectory = Path.Combine("Output", "Simplificado");

        private const string QrCodeFicticio = "https://exemplo.sefaz.invalid/nfe/qrcode?p=43260811222333000181550010000000011000000015|3|1";
        private const string UrlChaveFicticia = "https://exemplo.sefaz.invalid/nfe/consulta";

        public DanfeSimplificadoTests()
        {
            Directory.CreateDirectory(OutputDirectory);
        }

        #region Montagem das variações do XML

        private static string LerXmlBase() => File.ReadAllText(XmlBase);

        private static string ComTag(string xml, string tag, string valor)
        {
            var r = new Regex($"<{tag}>[^<]*</{tag}>");
            Assert.IsTrue(r.IsMatch(xml), $"A tag {tag} não existe no XML base.");
            return r.Replace(xml, $"<{tag}>{valor}</{tag}>", 1);
        }

        private static string ComInfNFeSupl(string xml, string qrCode = QrCodeFicticio)
        {
            return xml.Replace("</infNFe>", $"</infNFe><infNFeSupl><qrCode><![CDATA[{qrCode}]]></qrCode><urlChave>{UrlChaveFicticia}</urlChave></infNFeSupl>");
        }

        /// <summary>
        /// Converte o nfeProc em NF-e sem protocolo (raiz NFe), como na contingência antes da autorização.
        /// </summary>
        private static string SemProtocolo(string xml)
        {
            return Regex.Match(xml, @"<NFe[\s>].*</NFe>", RegexOptions.Singleline).Value;
        }

        private static string ComPagamentos(string xml, string pag)
        {
            return Regex.Replace(xml, "<pag>.*?</pag>", pag, RegexOptions.Singleline);
        }

        private static int Gerar(DanfeViewModel model, string nome, DanfeOpcoesSimplificado opcoes = null)
        {
            using (var danfe = new Danfe(model, opcoes))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, nome + ".pdf"));
                return danfe.File.Document.Pages.Count;
            }
        }

        #endregion

        #region tpImp -> formato

        [DataTestMethod]
        [DataRow(0, FormatoDanfe.SemDanfe, Orientacao.Retrato)]
        [DataRow(1, FormatoDanfe.Normal, Orientacao.Retrato)]
        [DataRow(2, FormatoDanfe.Normal, Orientacao.Paisagem)]
        [DataRow(3, FormatoDanfe.SimplificadoEtiqueta, Orientacao.Retrato)]
        [DataRow(6, FormatoDanfe.SimplificadoTipo2, Orientacao.Retrato)]
        public void TpImp_DefineFormatoEOrientacao(int tpImp, FormatoDanfe formato, Orientacao orientacao)
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", tpImp.ToString()));

            Assert.AreEqual(formato, model.Formato);
            Assert.AreEqual(orientacao, model.Orientacao);
            Assert.AreEqual(tpImp, model.TipoImpressao);
        }

        [TestMethod]
        public void ModeloManual_PadraoNormal()
        {
            Assert.AreEqual(FormatoDanfe.Normal, new DanfeViewModel().Formato);
        }

        [TestMethod]
        public void TpImp0_LancaExcecao()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", "0"));
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(model));
        }

        [TestMethod]
        public void TpImp0_FormatoForcado_Gera()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", "0"));
            model.Formato = FormatoDanfe.SimplificadoEtiqueta;
            Assert.AreEqual(1, Gerar(model, nameof(TpImp0_FormatoForcado_Gera)));
        }

        [TestMethod]
        public void TpImp6_FormatoForcadoNormal_Gera()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            model.Formato = FormatoDanfe.Normal;
            Assert.IsTrue(Gerar(model, nameof(TpImp6_FormatoForcadoNormal_Gera)) >= 1);
        }

        #endregion

        [DataTestMethod]
        [DataRow("1", false)]
        [DataRow("2", true)]
        [DataRow("3", true)]
        [DataRow("4", true)]
        [DataRow("5", false)]
        [DataRow("9", true)]
        public void Tipo2_OperacaoNaoPresencial_ImprimeEnderecoDeEntrega(string indPres, bool imprime)
        {
            var xml = ComInfNFeSupl(ComTag(ComTag(LerXmlBase(), "tpImp", "6"), "indPres", indPres));
            var texto = DanfeValoresComerciaisTests.TextoImpresso(DanfeViewModelCreator.CriarDeStringXml(xml), FormatoDanfe.SimplificadoTipo2);

            Assert.AreEqual(imprime, texto.Contains("Entrega:"));
        }

        [TestMethod]
        public void Tipo2_IpiEIcmsSt_FechamComValorAPagar()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            var c = model.CalculoImposto;
            c.ValorTotalProdutos = 400;
            c.ValorFrete = c.ValorSeguro = c.OutrasDespesas = c.Desconto = 0;
            c.ValorIpi = 5;
            c.ValorIcmsSt = 20;
            c.vFCPST = 2;
            c.ValorTotalNota = 427;
            c.ValorTotalNotaComTributos = null;

            StringAssert.Contains(DanfeValoresComerciaisTests.TextoImpresso(model, FormatoDanfe.SimplificadoTipo2),
                "Valor total R$ 400,00 IPI R$ 5,00 ICMS-ST R$ 22,00 Valor a Pagar R$ 427,00 FORMA PAGAMENTO");
        }

        #region Leitura do XML

        [TestMethod]
        public void Leitura_PagamentosTrocoESuplementares()
        {
            var xml = ComPagamentos(ComInfNFeSupl(LerXmlBase()),
                "<pag><detPag><tPag>01</tPag><vPag>400.00</vPag></detPag><detPag><tPag>99</tPag><xPag>Permuta</xPag><vPag>10.00</vPag></detPag><detPag><tPag>77</tPag><vPag>2.50</vPag></detPag><vTroco>7.50</vTroco></pag>");

            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(3, model.Pagamentos.Count);
            Assert.AreEqual("Dinheiro", model.Pagamentos[0].Descricao);
            Assert.AreEqual(400D, model.Pagamentos[0].Valor);
            Assert.AreEqual("Permuta", model.Pagamentos[1].Descricao);
            Assert.AreEqual("77", model.Pagamentos[2].Descricao);
            Assert.AreEqual(7.5D, model.ValorTroco);
            Assert.AreEqual(QrCodeFicticio, model.QrCode);
            Assert.AreEqual(UrlChaveFicticia, model.UrlConsultaChave);
        }

        [TestMethod]
        public void Leitura_ProtocoloComMensagensSefaz()
        {
            var xml = LerXmlBase().Replace("<xMotivo>Autorizado o uso da NF-e</xMotivo>",
                "<xMotivo>Autorizado o uso da NF-e, com alerta</xMotivo><cMsg>501</cMsg><xMsg>Primeiro alerta</xMsg><xMsg>Alerta sem código</xMsg>");
            xml = ComTag(xml, "cStat", "120");

            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(120, model.CodigoStatusReposta);
            Assert.AreEqual("143260000000001", model.ProtocoloNumero);
            Assert.IsTrue(model.ProtocoloDataHora.HasValue);
            Assert.AreEqual(2, model.MensagensSefaz.Count);
            Assert.AreEqual("501", model.MensagensSefaz[0].Codigo);
            Assert.AreEqual("Primeiro alerta", model.MensagensSefaz[0].Mensagem);
            Assert.IsNull(model.MensagensSefaz[1].Codigo);
            Assert.AreEqual("Alerta sem código", model.MensagensSefaz[1].Mensagem);
        }

        [TestMethod]
        public void Leitura_NFeSemProtocolo()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(SemProtocolo(LerXmlBase()));

            Assert.IsFalse(model.PossuiProtocoloAutorizacao);
            Assert.IsNull(model.ProtocoloAutorizacao);
            Assert.AreEqual("43260811222333000181550010000000011000000015", model.ChaveAcesso);
        }

        [TestMethod]
        public void TabelaMeiosPagamento_Descricoes()
        {
            Assert.AreEqual("Dinheiro", TabelaMeiosPagamento.ObterDescricao("01"));
            Assert.AreEqual("Dinheiro", TabelaMeiosPagamento.ObterDescricao("1"));
            Assert.AreEqual("Pagamento Instantâneo (PIX) - Dinâmico", TabelaMeiosPagamento.ObterDescricao("17"));
            Assert.AreEqual("Outros", TabelaMeiosPagamento.ObterDescricao("99"));
            Assert.AreEqual("Vale Cultura", TabelaMeiosPagamento.ObterDescricao("99", "Vale Cultura"));
            Assert.AreEqual("98", TabelaMeiosPagamento.ObterDescricao("98"));
        }

        #endregion

        #region DANFE Simplificado Tipo 2

        [TestMethod]
        public void Tipo2_SemQrCode_LancaExcecao()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", "6"));
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(model));
        }

        [TestMethod]
        public void Tipo2_Bobina80mm()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            Assert.AreEqual(1, Gerar(model, nameof(Tipo2_Bobina80mm)));
        }

        [TestMethod]
        public void Tipo2_Bobina56mm_QrCodeCentralizado()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            Assert.AreEqual(1, Gerar(model, nameof(Tipo2_Bobina56mm_QrCodeCentralizado), new DanfeOpcoesSimplificado { LarguraPapel = 56, MargemLateral = 2 }));
        }

        [TestMethod]
        public void Tipo2_LarguraMenorQue56mm_LancaExcecao()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Danfe(model, new DanfeOpcoesSimplificado { LarguraPapel = 55 }));
        }

        [TestMethod]
        public void Tipo2_A4_MuitosItens_QuebraPaginas()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComInfNFeSupl(ComTag(LerXmlBase(), "tpImp", "6")));
            var produto = model.Produtos.First();
            for (int i = 0; i < 150; i++) model.Produtos.Add(produto);

            var paginas = Gerar(model, nameof(Tipo2_A4_MuitosItens_QuebraPaginas), new DanfeOpcoesSimplificado { LarguraPapel = 210, AlturaPapel = 297, MargemLateral = 10, MargemVertical = 10 });
            Assert.IsTrue(paginas > 1);
        }

        [TestMethod]
        public void Tipo2_HomologacaoNaoPresencialComAcrescimos()
        {
            var xml = ComInfNFeSupl(ComTag(ComTag(ComTag(LerXmlBase(), "tpImp", "6"), "tpAmb", "2"), "indPres", "4"));
            var model = DanfeViewModelCreator.CriarDeStringXml(xml);
            model.CalculoImposto.ValorFrete = 9.9;
            model.CalculoImposto.Desconto = 5;

            Assert.AreEqual(4, model.IndicadorPresenca);
            Assert.AreEqual(1, Gerar(model, nameof(Tipo2_HomologacaoNaoPresencialComAcrescimos)));
        }

        [TestMethod]
        public void Tipo2_ContingenciaOffline_DuasVias()
        {
            var xml = ComInfNFeSupl(SemProtocolo(ComTag(ComTag(LerXmlBase(), "tpImp", "6"), "tpEmis", "9")));
            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(FormaEmissao.ContingenciaOffLineNFCe, model.TipoEmissao);
            Assert.IsTrue(model.IsContingenciaOfflinePendente);
            Assert.AreEqual(2, Gerar(model, nameof(Tipo2_ContingenciaOffline_DuasVias)));
        }

        [TestMethod]
        public void Tipo2_ContingenciaOfflineJaAutorizada_UmaVia()
        {
            var xml = ComInfNFeSupl(ComTag(ComTag(LerXmlBase(), "tpImp", "6"), "tpEmis", "9"));
            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.IsFalse(model.IsContingenciaOfflinePendente);
            Assert.AreEqual(1, Gerar(model, nameof(Tipo2_ContingenciaOfflineJaAutorizada_UmaVia)));
        }

        [TestMethod]
        public void ContingenciaOfflineSemProtocolo_Normal_LancaExcecao()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(SemProtocolo(ComTag(LerXmlBase(), "tpEmis", "9")));
            Assert.ThrowsException<InvalidOperationException>(() => new Danfe(model));
        }

        [TestMethod]
        public void Tipo2_ModeloManual()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Formato = FormatoDanfe.SimplificadoTipo2;
            model.QrCode = QrCodeFicticio;
            model.UrlConsultaChave = UrlChaveFicticia;
            model.Pagamentos.Add(new PagamentoViewModel { Codigo = "03", Valor = 10 });

            Assert.AreEqual(1, Gerar(model, nameof(Tipo2_ModeloManual)));
        }

        #endregion

        #region DANFE Simplificado - Etiqueta

        [TestMethod]
        public void Etiqueta_Padrao()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", "3"));
            Assert.AreEqual(1, Gerar(model, nameof(Etiqueta_Padrao)));
        }

        [TestMethod]
        public void Etiqueta_55mm_ComItens_100x150()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComTag(LerXmlBase(), "tpImp", "3"));
            var opcoes = new DanfeOpcoesSimplificado { LarguraPapel = 55, AlturaPapel = 150, MargemLateral = 2, ExibirItensEtiqueta = true };
            Assert.AreEqual(1, Gerar(model, nameof(Etiqueta_55mm_ComItens_100x150), opcoes));
        }

        [TestMethod]
        public void Etiqueta_ContingenciaEpec()
        {
            var xml = SemProtocolo(ComTag(ComTag(LerXmlBase(), "tpImp", "3"), "tpEmis", "4"));
            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(FormaEmissao.ContingenciaDPEC, model.TipoEmissao);
            Assert.AreEqual(1, Gerar(model, nameof(Etiqueta_ContingenciaEpec), new DanfeOpcoesSimplificado { ProtocoloEpec = "891260000000001" }));
        }

        #endregion
    }
}
