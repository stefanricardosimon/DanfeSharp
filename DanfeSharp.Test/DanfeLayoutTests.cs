using DanfeSharp.Blocos;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Testes da escolha entre o leiaute anterior e o leiaute da NT 2026.010 pela data de emissão.
    /// </summary>
    [TestClass]
    public class DanfeLayoutTests
    {
        private static readonly string PastaXml = Path.Combine("Xml", "NFe", "v4.00");

        private static DanfeViewModel ComEmissao(DateTime? dataHoraEmissao) => new DanfeViewModel { DataHoraEmissao = dataHoraEmissao };

        [TestMethod]
        public void Padrao_DataInicioEm01Dez2026()
        {
            var m = new DanfeViewModel();

            Assert.AreEqual(LayoutDanfe.Automatico, m.Layout);
            Assert.AreEqual(new DateTime(2026, 12, 1), m.DataInicioLayoutReformaTributaria);
        }

        [TestMethod]
        public void Automatico_EmitidaAte30Nov2026_UsaLayoutAnterior()
        {
            Assert.AreEqual(LayoutDanfe.Anterior, ComEmissao(new DateTime(2026, 11, 30, 23, 59, 59)).LayoutEfetivo);
            Assert.AreEqual(LayoutDanfe.Anterior, ComEmissao(new DateTime(2018, 9, 11)).LayoutEfetivo);
        }

        [TestMethod]
        public void Automatico_EmitidaAPartirDe01Dez2026_UsaLayoutReformaTributaria()
        {
            Assert.AreEqual(LayoutDanfe.ReformaTributaria, ComEmissao(new DateTime(2026, 12, 1, 0, 0, 0)).LayoutEfetivo);
            Assert.AreEqual(LayoutDanfe.ReformaTributaria, ComEmissao(new DateTime(2027, 3, 15)).LayoutEfetivo);
        }

        [TestMethod]
        public void Automatico_SemDataDeEmissao_UsaLayoutReformaTributaria()
        {
            Assert.AreEqual(LayoutDanfe.ReformaTributaria, ComEmissao(null).LayoutEfetivo);
        }

        [TestMethod]
        public void Automatico_DataInicioConfiguravel()
        {
            var m = ComEmissao(new DateTime(2026, 12, 10));
            m.DataInicioLayoutReformaTributaria = new DateTime(2027, 1, 1);

            Assert.AreEqual(LayoutDanfe.Anterior, m.LayoutEfetivo);
        }

        [TestMethod]
        public void LayoutForcado_IgnoraDataDeEmissao()
        {
            var nova = ComEmissao(new DateTime(2027, 1, 1));
            nova.Layout = LayoutDanfe.Anterior;
            Assert.AreEqual(LayoutDanfe.Anterior, nova.LayoutEfetivo);

            var antiga = ComEmissao(new DateTime(2020, 1, 1));
            antiga.Layout = LayoutDanfe.ReformaTributaria;
            Assert.AreEqual(LayoutDanfe.ReformaTributaria, antiga.LayoutEfetivo);
        }

        [TestMethod]
        public void Xml_UsaDataDeEmissaoNoFusoDoEmitente()
        {
            // dhEmi = 2026-08-10T10:00:00-03:00
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(PastaXml, "v4_IbsCbs.xml"));

            Assert.AreEqual(new DateTime(2026, 8, 10, 10, 0, 0), m.DataHoraEmissao);
            Assert.AreEqual(LayoutDanfe.Anterior, m.LayoutEfetivo);
        }

        [TestMethod]
        public void LayoutAnterior_UsaBlocoCalculoImpostoEIssqnNaBase()
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(PastaXml, "v4_IbsCbs.xml"));
            m.Layout = LayoutDanfe.Anterior;
            m.CalculoIssqn.Mostrar = true;

            using (var danfe = new Danfe(m))
            {
                var tipos = danfe._Blocos.Select(b => b.GetType()).ToList();

                CollectionAssert.Contains(tipos, typeof(BlocoCalculoImposto));
                CollectionAssert.DoesNotContain(tipos, typeof(BlocoTotalProdutosNota));
                CollectionAssert.DoesNotContain(tipos, typeof(BlocoTotalIcmsIpi));
                CollectionAssert.DoesNotContain(tipos, typeof(BlocoTotalIbsCbsIs));
                Assert.AreEqual(PosicaoBloco.Base, danfe._Blocos.OfType<BlocoCalculoIssqn>().Single().Posicao);
            }
        }

        [TestMethod]
        public void LayoutReformaTributaria_UsaBlocosDeTotaisEIssqnNoTopo()
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(PastaXml, "v4_IbsCbs.xml"));
            m.Layout = LayoutDanfe.ReformaTributaria;
            m.CalculoIssqn.Mostrar = true;

            using (var danfe = new Danfe(m))
            {
                var tipos = danfe._Blocos.Select(b => b.GetType()).ToList();

                CollectionAssert.DoesNotContain(tipos, typeof(BlocoCalculoImposto));
                CollectionAssert.Contains(tipos, typeof(BlocoTotalProdutosNota));
                CollectionAssert.Contains(tipos, typeof(BlocoTotalIcmsIpi));
                CollectionAssert.Contains(tipos, typeof(BlocoTotalIbsCbsIs));
                Assert.AreEqual(PosicaoBloco.Topo, danfe._Blocos.OfType<BlocoCalculoIssqn>().Single().Posicao);
            }
        }

        [TestMethod]
        public void LayoutAnterior_TabelaDeProdutosComColunasAntigas()
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(PastaXml, "v4_IbsCbs.xml"));
            m.Layout = LayoutDanfe.Anterior;

            using (var danfe = new Danfe(m))
            {
                var tabela = new TabelaProdutosServicos(m, danfe.EstiloPadrao);

                Assert.AreEqual(14, tabela.Tabela.Colunas.Count);
                Assert.AreEqual(m.Produtos.Count, tabela.Tabela.Linhas.Count);
            }
        }

        [TestMethod]
        public void LayoutAnterior_IcmsAusenteImpressoComoZero()
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(PastaXml, "v4_IbsCbs.xml"));
            m.Layout = LayoutDanfe.Anterior;
            m.Produtos[0].BaseIcms = null;
            m.Produtos[0].ValorIcms = null;
            m.Produtos[0].AliquotaIcms = null;

            using (var danfe = new Danfe(m))
            {
                var tabela = new TabelaProdutosServicos(m, danfe.EstiloPadrao);
                var linha = tabela.Tabela.Linhas[0].Cast<CelulaTexto>().Select(c => c.Texto).ToList();

                Assert.AreEqual(0D.Formatar(), linha[9]);
                Assert.AreEqual(0D.Formatar(), linha[10]);
                Assert.AreEqual(0D.Formatar(), linha[12]);
            }
        }
    }
}
