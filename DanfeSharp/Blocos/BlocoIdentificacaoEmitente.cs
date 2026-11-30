using System.Drawing;
using System.Text.RegularExpressions;
using org.pdfclown.documents.contents.xObjects;
using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos
{
    internal class BlocoIdentificacaoEmitente : BlocoBase
    {
        public const float LarguraCampoChaveNFe = 93F;
        public const float AlturaLinha1 = 30;

        NumeroNfSerie2 ifdNfe;
        IdentificacaoEmitente idEmitente;

        public BlocoIdentificacaoEmitente(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {

            var textoConsulta = new TextoSimples(Estilo, Strings.TextoConsulta)
            {
                Height = 8,
                AlinhamentoHorizontal = AlinhamentoHorizontal.Centro,
                AlinhamentoVertical = AlinhamentoVertical.Centro,
                TamanhoFonte = 9
            };

            var campoChaveAcesso = new Campo("Chave de Acesso", Formatador.FormatarChaveAcesso(ViewModel.ChaveAcesso), estilo, AlinhamentoHorizontal.Centro) { Height = Constantes.CampoAltura };

            Barcode128Base codigoBarras = Regex.IsMatch(viewModel.ChaveAcesso, @"^\d+$") ? (Barcode128Base)new Barcode128C(viewModel.ChaveAcesso, Estilo) : new Barcode128A(viewModel.ChaveAcesso, Estilo);

            codigoBarras.Height = AlturaLinha1 - textoConsulta.Height - campoChaveAcesso.Height;

            var coluna3 = new VerticalStack();
            coluna3.Add(codigoBarras, campoChaveAcesso, textoConsulta);

            ifdNfe = new NumeroNfSerie2(estilo, ViewModel);
            idEmitente = new IdentificacaoEmitente(Estilo, ViewModel);

            FlexibleLine fl = new FlexibleLine() { Height = coluna3.Height }
            .ComElemento(idEmitente)
            .ComElemento(ifdNfe)
            .ComElemento(coluna3)
            .ComLarguras(0, 15, 46.5F);

            MainVerticalStack.Add(fl);

            AdicionarLinhaCampos()
                .ComCampo("Natureza da operação", ViewModel.NaturezaOperacao)
                .ComCampo("Protocolo de autorização", ViewModel.ProtocoloAutorizacao, AlinhamentoHorizontal.Centro)
                .ComLarguras(0, 46.5F);

            AdicionarLinhaCampos()
                .ComCampo("Inscrição Estadual", ViewModel.Emitente.Ie, AlinhamentoHorizontal.Centro)
                .ComCampo("Inscrição Estadual do Subst. Tributário", ViewModel.Emitente.IeSt, AlinhamentoHorizontal.Centro)
                .ComCampo("Cnpj", Formatador.FormatarCnpj(ViewModel.Emitente.CnpjCpf), AlinhamentoHorizontal.Centro)
                .ComLargurasIguais();

            // NT 2026.010, item 4.2. O tipo de regime de apuração do IBS e da CBS ainda não possui tag no leiaute
            // da NF-e, portanto a área é reservada e nenhum conteúdo é impresso. Não existe no leiaute anterior.
            if (!ViewModel.IsLayoutAnterior)
            {
                AdicionarLinhaCampos()
                    .ComCampo("Código do Regime Tributário", ViewModel.Emitente.CRTDescricao)
                    .ComCampo("Tipo de Regime de Apuração do IBS e da CBS", null)
                    .ComLarguras(0, 46.5F);
            }

        }

        public XObject Logo
        {
            get => idEmitente.Logo;
            set => idEmitente.Logo = value;
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override bool VisivelSomentePrimeiraPagina => false;

        public RectangleF RetanguloNumeroFolhas => ifdNfe.RetanguloNumeroFolhas;
    }
}
