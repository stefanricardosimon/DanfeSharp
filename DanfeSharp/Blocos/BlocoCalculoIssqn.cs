using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos
{
    internal class BlocoCalculoIssqn : BlocoBase
    {
        public BlocoCalculoIssqn(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            var m = viewModel.CalculoIssqn;

            AdicionarLinhaCampos()
                .ComCampo("INSCRIÇÃO MUNICIPAL", m.InscricaoMunicipal, AlinhamentoHorizontal.Centro)
                .ComCampoNumerico("VALOR TOTAL DOS SERVIÇOS", m.ValorTotalServicos)
                .ComCampoNumerico("BASE DE CÁLCULO DO ISSQN", m.BaseIssqn)
                .ComCampoNumerico("VALOR TOTAL DO ISSQN", m.ValorIssqn)
                .ComLargurasIguais();
        }

        // No leiaute anterior à NT 2026.010 o cálculo do ISSQN fica na base da página.
        public override PosicaoBloco Posicao => ViewModel.IsLayoutAnterior ? PosicaoBloco.Base : PosicaoBloco.Topo;
        public override string Cabecalho => "CÁLCULO DO ISSQN";
    }
}
