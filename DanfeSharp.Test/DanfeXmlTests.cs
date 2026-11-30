using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace DanfeSharp.Test
{
    [TestClass]
    public class DanfeXmlTests
    {
        public readonly string OutputDirectory = Path.Combine("Output", "DeXml");
        public readonly string InputXmlDirectoryPrefix = Path.Combine("Xml", "NFe");

        public DanfeXmlTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        public void TestXml(string xmlPath, LayoutDanfe layout = LayoutDanfe.Automatico, string sufixo = null)
        {
            var outPdfFilePath = Path.Combine(OutputDirectory, Path.GetFileNameWithoutExtension(xmlPath) + sufixo + ".pdf");
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, xmlPath));
            model.Layout = layout;
            using (Danfe danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(outPdfFilePath);
            }
        }

        [TestMethod]
        public void v1() => TestXml("v1.00/v1.xml");

        [TestMethod]
        public void v2_Retrato() => TestXml("v2.00/v2_Retrato.xml");

        [TestMethod]
        public void v3_10_Retrato() => TestXml("v3.10/v3.10_Retrato.xml");

        [TestMethod]
        public void v4_ComLocalEntrega() => TestXml("v4.00/v4_ComLocalEntrega.xml");

        [TestMethod]
        public void v4_ComLocalRetirada() => TestXml("v4.00/v4_ComLocalRetirada.xml");

        [TestMethod]
        public void v4_QuebraLinha() => TestXml("v4.00/v4_QuebraLinha.xml");

        // Os XMLs de IBS/CBS são emitidos antes da data de início do novo leiaute, por isso o leiaute é forçado.
        [TestMethod]
        public void v4_IbsCbs() => TestXml("v4.00/v4_IbsCbs.xml", LayoutDanfe.ReformaTributaria);

        [TestMethod]
        public void v4_IbsCbs_Paisagem() => TestXml("v4.00/v4_IbsCbs_Paisagem.xml", LayoutDanfe.ReformaTributaria);

        [TestMethod]
        public void v4_IbsCbs_LayoutAnterior() => TestXml("v4.00/v4_IbsCbs.xml", LayoutDanfe.Anterior, "_LayoutAnterior");

        [TestMethod]
        public void v4_IbsCbs_Paisagem_LayoutAnterior() => TestXml("v4.00/v4_IbsCbs_Paisagem.xml", LayoutDanfe.Anterior, "_LayoutAnterior");

        [TestMethod]
        public void v4_ComLocalEntrega_LayoutReformaTributaria() => TestXml("v4.00/v4_ComLocalEntrega.xml", LayoutDanfe.ReformaTributaria, "_LayoutReformaTributaria");

        [TestMethod]
        public void v5_Dados() => TestXml("v4.00/v4_Dados.xml");
    }
}
